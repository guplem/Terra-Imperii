using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;
using Terra.Sim.Water;

namespace Terra.Sim.Cities;

/// <summary>
/// Finds the places of the other cities: flat grass near fresh water, not too near and not too far from the cities that
/// are there already. The first place is the best one for one neighbor, and each other place does not change it. So a
/// player who adds a city keeps the others where they are.
/// </summary>
internal static class NeighborSite
{
    private const int Spacing = 4;
    private const int Margin = 28;
    private const int Side = 9;
    private const int TreeWeight = 20;

    /// <summary>The same scale as the price: 2 metres of slope.</summary>
    private const int StoneWorth = 2_000;
    private const int StoneFar = 40;

    /// <summary>For each point of fertility. A city on poor soil starved.</summary>
    private const int SoilWorth = 60;

    /// <summary>With less, a city can lose all its people in some years. The first neighbor always had the best place.</summary>
    private const int LeastMeanSoil = 30;

    /// <summary>
    /// The sum of the fertility of the free cells around the village. The poorest neighbor of 1,500 lands has 59,000 and
    /// grows to a small town. With much less, its fields have no room between the buildings. It does not count the rain, so
    /// a new dry map needs a look at the place of its neighbor.
    /// </summary>
    private const int LeastSoil = 50_000;
    private const int FarField = 44;

    /// <summary>The city finds near water for its first well in this distance, in millimetres.</summary>
    private const int FarWell = 56_000;

    // The walk between two cities, in cells of the straight line. A quarter of a day there and back.
    private const int Nearest = 85;
    private const int Wished = 120;
    private const int WideWish = 180;

    /// <summary>
    /// The first plan is the usual one: a cell farther away is worth 5 centimetres of slope. On a land with little room, the
    /// others put the cities closer together, so that more of them find a place.
    /// </summary>
    private static readonly Plan[] Plans = [new(Nearest, Wished, 50), new(Nearest, Nearest, 100), new(Nearest, Nearest, 300), new(80, 80, 1_000)];

    /// <summary>
    /// A larger land has room for a quiet country between two cities. With much more, a load needs longer than a day, and
    /// the trade dies. The last plans are for a land with few good places.
    /// </summary>
    private static readonly Plan[] WidePlans = [new(130, WideWish, 50), new(130, 130, 100), .. Plans[1..]];

    /// <summary>How far another city usually lives, in cells. The people who search for it know that much.</summary>
    public static int WishOf(LandScale scale) => scale == LandScale.Small ? Wished : WideWish;

    /// <summary>The names of the cities, one for each people. No two cities of a land have the same one.</summary>
    public static IReadOnlyList<string> Names(IReadOnlyList<Civilization> peoples, ulong seed)
    {
        List<string> names = [];
        foreach (var people in peoples)
        {
            var towns = PeopleKinds.Of(people).Towns;
            var first = (int)(seed % (ulong)towns.Count);
            names.Add(Enumerable.Range(first, towns.Count).Select(at => towns[at % towns.Count]).FirstOrDefault(name => !names.Contains(name), towns[first]));
        }
        return names;
    }

    /// <summary>At most so many places. A land with little room has fewer.</summary>
    public static IReadOnlyList<Position> Find(World world, int count, LandScale scale = LandScale.Small)
    {
        if (count == 0)
        {
            return [];
        }
        var plans = scale == LandScale.Small ? Plans : WidePlans;
        var land = Placement.TheLand(world);
        var start = Cell.Of(land.Start);
        var reach = new Terrain.Generation.Reach(land);
        var trees = new TreeCount(world, land);
        var places = Candidates(land, reach, trees);

        // To count the soil takes long, so only a place that would win needs it, and only one time.
        Dictionary<Cell, bool> soils = [];
        var water = GroundWater.Of(world);
        bool Feeds(Cell cell) => soils.TryGetValue(cell, out var known) ? known
            : soils[cell] = HasSoil(land, reach, trees, cell.C, cell.R) && water?.HasPlace(cell.Center, FarWell) != false;
        if (Best(places, Feeds, [start], plans[0]) is not { } first)
        {
            return [];
        }
        if (count == 1)
        {
            // The most common game does not wait for the plan of the others.
            return [first.Center];
        }
        (Cell, int Soil, int)[] good = [.. places.Where(place => place.Soil >= LeastMeanSoil)];

        // Always the plan for the most cities, and then the first ones of it. So a player who adds a city on the page of a
        // new game sees the others stay.
        List<Cell> most = [];
        foreach (var plan in plans)
        {
            List<Cell> cities = [start, first];
            while (cities.Count <= GameChoices.MostNeighbors && Best(good, Feeds, cities, plan) is { } next)
            {
                cities.Add(next);
            }
            most = cities.Count > most.Count ? cities : most;
        }
        return [.. most.Skip(1).Take(count).Select(cell => cell.Center)];
    }

    /// <param name="Nearest">In cells of the straight line between two cities. No place is nearer.</param>
    /// <param name="Wished">The best distance to the nearest city.</param>
    /// <param name="Pull">The price of each cell farther or nearer, in millimetres of slope.</param>
    private sealed record Plan(int Nearest, int Wished, int Pull);

    private static Cell? Best(IReadOnlyList<(Cell Cell, int Soil, int Price)> places, Func<Cell, bool> feeds, IReadOnlyList<Cell> cities, Plan plan)
    {
        Cell? best = null;
        var least = long.MaxValue;
        foreach (var (cell, _, ground) in places)
        {
            var apart = cities.Min(city => Apart(cell, city));
            var price = ground + (Math.Abs(apart - plan.Wished) * plan.Pull);
            if (apart >= plan.Nearest && price < least && feeds(cell))
            {
                (best, least) = (cell, price);
            }
        }
        return best;
    }

    private static long Apart(Cell a, Cell b) => WholeMath.Root(((long)(a.C - b.C) * (a.C - b.C)) + ((long)(a.R - b.R) * (a.R - b.R)));

    // Each place where a village can stand, with the price of its land. Less is better.
    private static List<(Cell Cell, int Soil, int Price)> Candidates(Land land, Terrain.Generation.Reach reach, TreeCount trees)
    {
        var start = Cell.Of(land.Start);
        List<(Cell, int, int)> all = [];
        for (var r = Margin; r < land.Rows - Margin; r += Spacing)
        {
            for (var c = Margin; c < land.Columns - Margin; c += Spacing)
            {
                var at = new Cell(c, r).Center;
                var water = land.FreshWaterDistance(at.X, at.Z);
                if (Apart(new(c, r), start) < Nearest || !reach.At(c, r) || water is < 24_000 or > 220_000 || Rise(land, c, r) is not { } rise)
                {
                    continue;
                }
                // A village inside a forest is hidden from the player, and its people have no place to build. With its own
                // stone, the city has something to sell for many years.
                var soil = Fertility(land, at);
                all.Add((new(c, r), soil, rise + (water / 100) + ((100 - soil) * SoilWorth) + (trees.Around(c, r) * TreeWeight)
                    - (HasStone(land, reach, c, r) ? StoneWorth : 0)));
            }
        }
        return all;
    }

    // The number of trees in each square, from sums over the whole map.
    private sealed class TreeCount
    {
        private const int Open = 20;
        private readonly int[,] _sums;

        public TreeCount(World world, Land land)
        {
            _sums = new int[land.Rows + 1, land.Columns + 1];
            foreach (var (tree, _) in world.All<Tree>())
            {
                var cell = Cell.Of(world.Get<Position>(tree));
                _sums[cell.R + 1, cell.C + 1]++;
            }
            for (var r = 1; r <= land.Rows; r++)
            {
                for (var c = 1; c <= land.Columns; c++)
                {
                    _sums[r, c] += _sums[r - 1, c] + _sums[r, c - 1] - _sums[r - 1, c - 1];
                }
            }
        }

        public int Around(int column, int row, int far = Open)
        {
            var (top, left) = (row - far, column - far);
            var (bottom, right) = (row + far + 1, column + far + 1);
            return _sums[bottom, right] - _sums[top, right] - _sums[bottom, left] + _sums[top, left];
        }
    }

    // The mean of the land where the farms will be.
    private static int Fertility(Land land, Position middle)
    {
        var (sum, count) = (0, 0);
        for (var z = -40_000; z <= 40_000; z += 10_000)
        {
            for (var x = -40_000; x <= 40_000; x += 10_000)
            {
                sum += land.FertilityAt(middle.X + x, middle.Z + z);
                count++;
            }
        }
        return sum / count;
    }

    // The village takes the middle, so only the land around it counts. Every second cell in both ways stands for four.
    private static bool HasSoil(Land land, Terrain.Generation.Reach reach, TreeCount trees, int column, int row)
    {
        var soil = 0;
        for (var r = Math.Max(0, row - FarField); r <= Math.Min(land.Rows - 1, row + FarField); r += 2)
        {
            for (var c = Math.Max(0, column - FarField); c <= Math.Min(land.Columns - 1, column + FarField); c += 2)
            {
                var at = new Cell(c, r).Center;
                if (Math.Max(Math.Abs(c - column), Math.Abs(r - row)) > Side && reach.At(c, r) && trees.Around(c, r, 0) == 0
                    && land.FertilityAt(at.X, at.Z) is >= Farming.Farms.LeastFertility and var fertility)
                {
                    soil += 4 * fertility;
                }
            }
        }
        return soil >= LeastSoil;
    }

    private static bool HasStone(Land land, Terrain.Generation.Reach reach, int column, int row)
    {
        var stones = 0;
        for (var r = Math.Max(0, row - StoneFar); r <= Math.Min(land.Rows - 1, row + StoneFar); r += Spacing)
        {
            for (var c = Math.Max(0, column - StoneFar); c <= Math.Min(land.Columns - 1, column + StoneFar); c += Spacing)
            {
                stones += reach.At(c, r) && land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.Stone ? 1 : 0;
            }
        }
        return stones >= 4;
    }

    // The difference of height in the square, or null when it is not all grass.
    private static int? Rise(Land land, int column, int row)
    {
        var (low, high) = (int.MaxValue, int.MinValue);
        for (var r = row - Side; r <= row + Side; r++)
        {
            for (var c = column - Side; c <= column + Side; c++)
            {
                if (land.StepCost(c, r) == 0 || land.GroundAt(c * Land.CellSize, r * Land.CellSize) != Ground.Grass)
                {
                    return null;
                }
                (low, high) = (Math.Min(low, land.CornerHeight(c, r)), Math.Max(high, land.CornerHeight(c, r)));
            }
        }
        return high - low;
    }
}
