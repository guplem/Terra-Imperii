using System.Collections.Concurrent;
using Godot;
using Terra.Game.Land;
using Terra.Play.Maps;
using Terra.Sim.Terrain;
using Xunit;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Tests;

/// <summary>What stands in the water and beside it.</summary>
public sealed class RiverBankTests
{
    private const float Cell = Relief.Cell;
    private const float Wading = 0.45f;
    private static readonly ConcurrentDictionary<string, Lazy<Relief>> Reliefs = new();

    public static TheoryData<string> Lands => [.. NewGame.Maps, "1", "2", "3", "5", "12"];

    private static Relief ReliefOf(string land) => Reliefs.GetOrAdd(land, name => new(() =>
        new(NewGame.Create(ulong.TryParse(name, out var seed) ? GameChoices.Land(seed) : GameChoices.At(name), []).All<SimLand>()[0].Component))).Value;

    [Theory]
    [MemberData(nameof(Lands))]
    public void Each_stone_in_the_river_rests_on_the_bed_and_comes_out_of_the_water(string name)
    {
        var land = ReliefOf(name);
        Assert.InRange(land.Stones.Count, 1, 2000);
        Assert.All(land.Stones, stone =>
        {
            Assert.InRange(land.DepthAt(stone.Place.X, stone.Place.Z), 0.05f, 0.5f);
            Assert.Equal(land.HeightAt(stone.Place.X, stone.Place.Z), stone.Place.Y);
            Assert.True(stone.Size * RiverStones.Top > land.DepthAt(stone.Place.X, stone.Place.Z));
        });
    }

    // People walk there, and the rules know nothing of the stones and the reeds.
    [Theory]
    [MemberData(nameof(Lands))]
    public void The_ways_through_the_river_are_free(string name)
    {
        var land = ReliefOf(name);
        var ways = Crossings(land.Land);
        Assert.True(ways.Count > 10, $"{ways.Count} places of a way through the river");
        string[] onWay =
        [
            .. land.Stones.Where(stone => IsOn(ways, stone.Place, stone.Size)).Select(stone => $"Stone at {stone.Place}"),
            .. Plants(land).Where(item => IsReed(item.Kind) && IsOn(ways, item.Copy.Place, 1)).Select(item => $"{item.Kind} at {item.Copy.Place}"),
        ];
        Assert.Empty(onWay);
    }

    [Fact]
    public void Reeds_stand_in_groups_with_empty_bank_between_them()
    {
        var reeds = Plants(ReliefOf("12")).Where(item => IsReed(item.Kind)).Select(item => new Vector2(item.Copy.Place.X, item.Copy.Place.Z)).ToList();
        var alone = reeds.Count(reed => !reeds.Any(other => other != reed && other.DistanceTo(reed) < 4));
        Assert.True(reeds.Count > 200, $"{reeds.Count} reeds");
        Assert.True(alone * 10 < reeds.Count, $"{alone} of {reeds.Count} reeds are alone.");
    }

    // The number is the count of the reeds before some of them became thick. A land that came later has its first count. The low
    // quality must not cost more than that.
    // On a real map most reeds grow at the coast, where nobody crosses the water, so a ford takes only a few away.
    [Theory]
    [InlineData("alexandria", 824)]
    [InlineData("athens", 721)]
    [InlineData("barcelona", 1026)]
    [InlineData("carthage", 638)]
    [InlineData("latium", 705)]
    [InlineData("naples", 356)]
    [InlineData("1", 441)]
    [InlineData("2", 376)]
    [InlineData("3", 404)]
    [InlineData("5", 325)]
    [InlineData("12", 405)]
    public void The_low_quality_keeps_its_reeds_and_gets_no_more(string name, int before)
    {
        var plants = Plants(ReliefOf(name)).Where(item => !Undergrowth.IsRich(item.Kind)).ToList();
        Assert.InRange(plants.Count(item => IsReed(item.Kind)), before * 4 / 5, before);
        Assert.DoesNotContain(plants, item => item.Kind == PlantKind.RiverStone);
    }

    [Fact]
    public void A_pile_of_a_bridge_makes_less_foam_than_a_stone_and_only_beside_it()
    {
        var land = ReliefOf("12");
        var (cleared, flow) = (Enumerable.Repeat(1f, land.Size * land.Size).ToArray(), new Vector2[land.Size * land.Size]);
        var foam = GroundCover.Foam(land, cleared, flow, [new(300, 300)]);
        Assert.InRange(land.Sample(foam, 300, 300), 0.3f, 0.7f);
        Assert.InRange(land.Sample(foam, 304, 300), 0, 0.05f);
        Assert.Equal(0, GroundCover.Foam(land, cleared, flow, []).Max());
    }

    [Fact]
    public void The_foam_goes_away_together_with_its_stone()
    {
        var land = ReliefOf("12");
        var (cleared, flow) = (new float[land.Size * land.Size], new Vector2[land.Size * land.Size]);
        float FoamAt(float[] foam, RiverStone stone) => land.Sample(foam, stone.Place.X, stone.Place.Z);
        var before = GroundCover.Foam(land, cleared, flow, []);
        Assert.All(land.Stones, stone => Assert.True(FoamAt(before, stone) > 0.2f));

        // A building takes the first stone and all the others of its group.
        var (x, z) = (land.Stones[0].Place.X, land.Stones[0].Place.Z);
        GroundCover.Fill(land, cleared, [new(x - 25, z - 25), new(x + 25, z - 25), new(x + 25, z + 25), new(x - 25, z + 25)]);
        var after = GroundCover.Foam(land, cleared, flow, []);
        var (kinds, side) = (new GroundKinds(land, LandCharacter.New), Undergrowth.Tiles(land));
        var drawn = Enumerable.Range(0, side * side).SelectMany(tile => Undergrowth.Find(land, kinds, cleared, cleared, tile % side, tile / side))
            .Where(item => item.Kind == PlantKind.RiverStone).Select(item => item.Copy.Place).ToHashSet();
        var alone = land.Stones.Where(stone => !drawn.Any(place => place.DistanceTo(stone.Place) < 12)).ToList();
        Assert.Contains(land.Stones[0], alone);
        Assert.All(alone, stone => Assert.Equal(0, FoamAt(after, stone)));
        Assert.True(drawn.Count >= land.Stones.Count / 2, $"{drawn.Count} of {land.Stones.Count} stones are left.");
        Assert.All(land.Stones.Where(stone => drawn.Contains(stone.Place)), stone => Assert.True(FoamAt(after, stone) > 0.2f));
    }

    private static bool IsReed(PlantKind kind) => kind is PlantKind.Reeds or PlantKind.ThickReeds;

    private static List<(PlantKind Kind, Copy Copy)> Plants(Relief land)
    {
        var (none, kinds, side) = (new float[land.Size * land.Size], new GroundKinds(land, LandCharacter.New), Undergrowth.Tiles(land));
        return [.. Enumerable.Range(0, side * side).AsParallel().SelectMany(tile => Undergrowth.Find(land, kinds, none, none, tile % side, tile / side))];
    }

    private static bool IsOn(HashSet<(int, int)> ways, Vector3 place, float reach)
    {
        for (var row = Mathf.FloorToInt((place.Z - reach) / Cell); row <= Mathf.CeilToInt((place.Z + reach) / Cell); row++)
        {
            for (var column = Mathf.FloorToInt((place.X - reach) / Cell); column <= Mathf.CeilToInt((place.X + reach) / Cell); column++)
            {
                if (ways.Contains((column, row)) && new Vector2(column * Cell, row * Cell).DistanceTo(new(place.X, place.Z)) < reach)
                {
                    return true;
                }
            }
        }
        return false;
    }

    // A way is a straight line through low water from dry ground to dry ground. In its middle, the river is deep on both
    // sides of it. So a line that only cuts the edge of one bank is no way. It reads only the heights of the rules.
    private static HashSet<(int Column, int Row)> Crossings(SimLand land)
    {
        const int longest = 14;
        float Depth(int column, int row) => column < 0 || row < 0 || column > land.Columns || row > land.Rows ? 99
            : land.CornerWater(column, row) == SimLand.NoWater ? -1
            : (land.CornerWater(column, row) - land.CornerHeight(column, row)) / 1000f;
        bool IsRiver(int column, int row) => land.GroundAt(column * SimLand.CellSize, row * SimLand.CellSize) == Ground.River;
        bool IsDeep(int column, int row, (int C, int R) way) => Enumerable.Range(1, 8).Any(i => Depth(column + (way.C * i), row + (way.R * i)) is > 1 and < 90);
        var found = new HashSet<(int, int)>();
        for (var row = 0; row <= land.Rows; row++)
        {
            for (var column = 0; column <= land.Columns; column++)
            {
                if (Depth(column, row) > 0)
                {
                    continue;
                }
                foreach (var (c, r) in ((int, int)[])[(1, 0), (0, 1), (1, 1), (1, -1)])
                {
                    var length = 1;
                    while (length < longest && Depth(column + (c * length), row + (r * length)) is > 0 and <= Wading && IsRiver(column + (c * length), row + (r * length)))
                    {
                        length++;
                    }
                    var middle = (Column: column + (c * length / 2), Row: row + (r * length / 2));
                    if (length > 2 && Depth(column + (c * length), row + (r * length)) <= 0
                        && IsDeep(middle.Column, middle.Row, (-r, c)) && IsDeep(middle.Column, middle.Row, (r, -c)))
                    {
                        found.UnionWith(Enumerable.Range(0, length + 1).Select(i => (column + (c * i), row + (r * i))));
                    }
                }
            }
        }
        return found;
    }
}
