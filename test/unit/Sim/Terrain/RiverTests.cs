using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Terrain;

public sealed class RiverTests
{
    public static TheoryData<ulong> Seeds => [.. Enumerable.Range(1, 20).Select(seed => (ulong)seed)];

    // Two seeds of 2000 where the level rose by a few millimetres at the east edge.
    public static TheoryData<ulong> SeedsAndRises => [.. Enumerable.Range(1, 20).Select(seed => (ulong)seed), 54, 84];

    [Theory]
    [MemberData(nameof(SeedsAndRises))]
    public void The_river_comes_from_the_east_edge_and_never_rises_on_its_way_to_the_sea(ulong seed)
    {
        var land = Lands.Of(seed);
        var river = NeverRises(land);
        Assert.Contains(river, at => at.C == land.Columns);
    }

    /// <summary>Each corner of the river has a way down to the sea. It gives these corners.</summary>
    internal static (int C, int R)[] NeverRises(Land land)
    {
        var reached = new bool[land.Columns + 1, land.Rows + 1];
        var open = new Stack<(int C, int R)>(Lands.Corners(land).Where(at => Lands.IsSea(land, at.C, at.R)));
        // Walk upstream from the sea: the water level can only stay or rise.
        while (open.TryPop(out var at))
        {
            foreach (var (c, r) in Lands.Around(land, at.C, at.R))
            {
                if (!reached[c, r] && Lands.IsRiver(land, c, r) && land.CornerWater(c, r) >= land.CornerWater(at.C, at.R))
                {
                    reached[c, r] = true;
                    open.Push((c, r));
                }
            }
        }
        var river = Lands.Corners(land).Where(at => Lands.IsRiver(land, at.C, at.R)).ToArray();
        Assert.DoesNotContain(river, at => !reached[at.C, at.R]);
        return river;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void The_banks_of_the_river_are_not_below_the_water(ulong seed) =>
        BanksHold(Lands.Of(seed));

    internal static void BanksHold(Land land)
    {
        var low =
            from at in Lands.Corners(land)
            where Lands.IsRiver(land, at.C, at.R)
            from next in Lands.Around(land, at.C, at.R)
            where !Lands.IsRiver(land, next.C, next.R) && !Lands.IsSea(land, next.C, next.R)
            where land.CornerHeight(next.C, next.R) < land.CornerWater(at.C, at.R)
            select next;
        Assert.Empty(low);
    }

    [Theory, Trait("Time", "Long")]
    [MemberData(nameof(Seeds))]
    public void The_water_has_no_step_from_one_corner_to_the_next(ulong seed) =>
        WaterHasNoStep(Lands.Of(seed));

    internal static void WaterHasNoStep(Land land)
    {
        var steps =
            from at in Lands.Corners(land)
            where land.CornerWater(at.C, at.R) != Land.NoWater
            from next in Lands.Around(land, at.C, at.R)
            where land.CornerWater(next.C, next.R) != Land.NoWater
            where land.CornerWater(next.C, next.R) - land.CornerWater(at.C, at.R) > 100
            select (at, next);
        Assert.Empty(steps);
    }

    // The river cuts the map in a north and a south side. Each of its two fords joins them on its own.
    [Theory]
    [MemberData(nameof(Seeds))]
    public void Each_of_the_two_fords_has_its_own_crossing_for_a_walker(ulong seed)
    {
        var land = Lands.Of(seed);
        bool Has(int c, int r, Ground ground) =>
            Enumerable.Range(0, 4).Any(i => land.GroundAt((c + (i % 2)) * Land.CellSize, (r + (i / 2)) * Land.CellSize) == ground);
        var river = new bool[land.Columns, land.Rows];
        var sea = new bool[land.Columns, land.Rows];
        for (var r = 0; r < land.Rows; r++)
        {
            for (var c = 0; c < land.Columns; c++)
            {
                (river[c, r], sea[c, r]) = (Has(c, r, Ground.River), Has(c, r, Ground.Sea));
            }
        }
        var sides = Regions(land, (c, r) => !river[c, r] && !sea[c, r]).OrderByDescending(cells => cells.Count).Take(2).ToArray();
        var north = sides[0].ToHashSet();
        var south = sides[1].ToHashSet();
        var crossings = Regions(land, (c, r) => river[c, r] && !sea[c, r] && land.StepCost(c, r) > 0)
            .Count(cells => cells.Any(at => Beside(at).Any(north.Contains)) && cells.Any(at => Beside(at).Any(south.Contains)));
        Assert.Equal(2, crossings);
    }

    private static (int C, int R)[] Beside((int C, int R) at) =>
        [(at.C + 1, at.R), (at.C - 1, at.R), (at.C, at.R + 1), (at.C, at.R - 1)];

    // Groups of cells that touch on a side.
    private static List<List<(int C, int R)>> Regions(Land land, Func<int, int, bool> belongs)
    {
        var seen = new bool[land.Columns, land.Rows];
        List<List<(int C, int R)>> regions = [];
        for (var r = 0; r < land.Rows; r++)
        {
            for (var c = 0; c < land.Columns; c++)
            {
                if (seen[c, r] || !belongs(c, r))
                {
                    continue;
                }
                List<(int C, int R)> cells = [(c, r)];
                seen[c, r] = true;
                for (var i = 0; i < cells.Count; i++)
                {
                    foreach (var (column, row) in Beside(cells[i]))
                    {
                        if (column >= 0 && row >= 0 && column < land.Columns && row < land.Rows && !seen[column, row] && belongs(column, row))
                        {
                            seen[column, row] = true;
                            cells.Add((column, row));
                        }
                    }
                }
                regions.Add(cells);
            }
        }
        return regions;
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Water_is_given_for_each_corner_next_to_water(ulong seed) =>
        WaterIsGiven(Lands.Of(seed));

    internal static void WaterIsGiven(Land land)
    {
        var missing =
            from at in Lands.Corners(land)
            where Lands.IsRiver(land, at.C, at.R) || Lands.IsSea(land, at.C, at.R)
            from next in Lands.Around(land, at.C, at.R)
            where land.CornerWater(next.C, next.R) == Land.NoWater
            select next;
        Assert.Empty(missing);
    }
}
