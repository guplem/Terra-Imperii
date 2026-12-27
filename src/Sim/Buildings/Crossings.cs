using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>
/// People take this bridge down now, so nobody can go on it. It comes after the <see cref="Demolition"/>, when the last
/// person left the bridge.
/// </summary>
public sealed record Barred;

/// <summary>Where a bridge can stand, and what happens to the people when it goes away. A bridge has a <see cref="Deck"/>.</summary>
public static class Crossings
{
    // The player can begin to drag this many cells before the water.
    private const int Before = 4;

    /// <summary>The bridge over the water in front of a cell. Its ends stand on the first dry cells.</summary>
    /// <param name="world">The world.</param>
    /// <param name="design">A building with a deck.</param>
    /// <param name="from">A cell before the water, or in it.</param>
    /// <param name="turn">The side of the front, which is the bank where the builders begin. The bridge goes away from it.</param>
    /// <param name="city">The city that builds.</param>
    public static Building Plan(World world, Design design, Cell from, int turn, int city = Ownership.FirstCity)
    {
        var land = Placement.TheLand(world);
        var shape = Culture.Plan(world, design, from.C, from.R, turn, city);
        var (width, deck) = (shape.Kind.Width, shape.Kind.Deck!);
        var (dc, dr) = Way(turn);
        Cell At(int along, int side) => dr != 0
            ? new(from.C - (width / 2) + side, from.R + (along * dr))
            : new(from.C + (along * dc), from.R - (width / 2) + side);
        bool Any(int along, Func<Cell, bool> holds) => Enumerable.Range(0, width).Any(side => holds(At(along, side)));
        bool IsWet(int along) => Any(along, cell => Placement.Ground(land, cell) == Refusal.Water);
        bool IsGap(int along) => Any(along, cell => land.Has(cell) && land.StepCost(cell.C, cell.R) == 0) || IsWet(along);

        var most = deck.Most + 1;
        var first = 0;
        while (first < Before && !IsWet(first))
        {
            first++;
        }
        // With no water near, the plan stays at the cell, so that the player sees what the answer is about.
        first = IsWet(first) ? first : 0;
        var last = first;
        while (last - first < most && IsGap(last))
        {
            last++;
        }
        while (last - first < most && last > first && IsGap(first - 1))
        {
            first--;
        }
        var length = last - first + (2 * deck.Ramp);
        var (one, other) = (At(first - deck.Ramp, 0), At(first - deck.Ramp + length - 1, 0));
        return shape with { Column = Math.Min(one.C, other.C), Row = Math.Min(one.R, other.R), Length = length };
    }

    /// <summary>The cells on the ground in front of both ends. They must stay open.</summary>
    public static IEnumerable<Cell> Mouths(Building building)
    {
        if (building.Kind.Deck == null)
        {
            yield break;
        }
        var isAlongZ = building.Turn % 2 == 0;
        for (var side = 0; side < building.Kind.Width; side++)
        {
            yield return isAlongZ ? new(building.Column + side, building.Row - 1) : new(building.Column - 1, building.Row + side);
            yield return isAlongZ ? new(building.Column + side, building.Row + building.Rows) : new(building.Column + building.Columns, building.Row + side);
        }
    }

    /// <summary>From the middle line of a bridge of stone to the wood and the stones of its builders, in millimetres.</summary>
    public const int StackAside = 4_400;

    /// <summary>The cell on the bank where the builders put their wood, or the one before the bridge when that is not free.</summary>
    internal static Cell StackOf(World world, Building building)
    {
        const int before = 2_500;
        var (dc, dr) = Way(building.Turn);
        var (middle, half) = (building.Middle, building.Kind.Depth * Land.CellSize / 2);
        var stack = Cell.Of(new Position(middle.X - (dc * (half + before)) - (dr * StackAside), middle.Z - (dr * (half + before)) + (dc * StackAside)));
        var land = Placement.TheLand(world);
        if (land.Has(stack) && land.StepCost(stack.C, stack.R) > 0 && !world.All<Building>().Any(item => item.Component.Covers(stack)))
        {
            return stack;
        }
        var door = building.Entrance;
        return Mouths(building).DefaultIfEmpty(door).MinBy(cell => Math.Abs(cell.C - door.C) + Math.Abs(cell.R - door.R));
    }

    /// <summary>The cell lies between the two banks.</summary>
    public static bool IsOver(Building building, Cell cell)
    {
        if (building.Kind.Deck is not { } deck || !building.Covers(cell))
        {
            return false;
        }
        var (at, all) = building.Turn % 2 == 0 ? (cell.R - building.Row, building.Rows) : (cell.C - building.Column, building.Columns);
        return at >= deck.Ramp && at < all - deck.Ramp;
    }

    /// <summary>The first problem of the place itself.</summary>
    internal static Refusal Check(World world, Land land, Building building)
    {
        var deck = building.Kind.Deck!;
        if (building.Cells().Any(cell => !land.Has(cell)))
        {
            return Refusal.OutsideTheMap;
        }
        var over = building.Cells().Where(cell => IsOver(building, cell)).ToArray();
        if (!over.Any(cell => Placement.Ground(land, cell) == Refusal.Water))
        {
            return Refusal.NothingToCross;
        }
        if (building.Length > deck.Most + (2 * deck.Ramp))
        {
            return Refusal.TooWide;
        }
        if (building.Cells().Except(over).Select(cell => Placement.Ground(land, cell)).FirstOrDefault(ground => ground != Refusal.None) is not Refusal.None)
        {
            return Refusal.NoWayIn;
        }
        if (Mouths(building).Any(cell => land.StepCost(cell.C, cell.R) == 0))
        {
            return Refusal.NoWayIn;
        }
        var (low, high) = Floors.Ends(land, building);
        if (Math.Abs(high - low) > deck.BankRise)
        {
            return Refusal.BanksTooDifferent;
        }
        // Two floors side by side would look like one to the ways.
        return world.All<Building>().Any(item => item.Component.Kind.Deck != null && Touches(building, item.Component))
            ? Refusal.SomethingInTheWay
            : Refusal.None;
    }

    /// <summary>A road can already go to the water. The end of the bridge takes its last cell.</summary>
    internal static bool TakesRoad(Building building, Building other) =>
        building.Kind.Deck != null && other.Role == Role.Road && !IsOver(building, other.Entrance);

    internal static void TakeRoads(World world, Building building)
    {
        if (building.Kind.Deck == null)
        {
            return;
        }
        foreach (var (entity, other) in world.All<Building>())
        {
            if (other.Role == Role.Road && building.Covers(other.Entrance))
            {
                // The stone of a road that nobody built yet lies on the ground then.
                if (Construction.Cancel(world, entity) != Refusal.None)
                {
                    world.Destroy(entity);
                }
            }
        }
    }

    /// <summary>
    /// Without this bridge, the land falls into two parts, and people, houses or goods of one city are on both of them.
    /// </summary>
    public static bool PartsTheCity(World world, Entity bridge)
    {
        if (!world.TryGet<Building>(bridge, out var building) || building.Kind.Deck == null || world.Has<Site>(bridge))
        {
            return false;
        }
        var map = new CostMap(Placement.TheLand(world), Travel.Feet);
        map.Update(world, bridge);
        Cell[] mouths = [.. Mouths(building)];
        var near = Around(map, map.Index(mouths[0]));
        var other = map.Index(mouths[1]);
        if (near[other])
        {
            return false;
        }
        var far = Around(map, other);
        // The cities with somebody or something on each of the two sides.
        List<int> here = [];
        List<int> there = [];
        void See(Entity thing, Cell at)
        {
            var place = map.Outside(map.Index(at));
            if (near[place])
            {
                here.Add(Ownership.Of(world, thing));
            }
            else if (far[place])
            {
                there.Add(Ownership.Of(world, thing));
            }
        }
        foreach (var (person, _) in world.All<Citizen>())
        {
            See(person, Cell.Of(world.Get<Position>(person)));
        }
        foreach (var (pile, _) in world.All<Pile>())
        {
            See(pile, Cell.Of(world.Get<Position>(pile)));
        }
        foreach (var (entity, house) in world.All<Building>())
        {
            if (!house.Kind.Open)
            {
                See(entity, house.Entrance);
            }
        }
        return here.Any(there.Contains);
    }

    /// <summary>The work to take a building down can begin. A bridge first waits until everybody left it.</summary>
    internal static bool Closes(World world, Entity entity)
    {
        var building = world.Get<Building>(entity);
        if (building.Kind.Deck == null || world.Has<Barred>(entity))
        {
            return true;
        }
        // Somebody can come to the other bank after the order. The search for them reads the whole map, so it waits.
        if (world.Now % World.TicksPerSecond != 0
            || world.All<Citizen>().Any(item => IsOver(building, Cell.Of(world.Get<Position>(item.Entity))))
            || PartsTheCity(world, entity))
        {
            return false;
        }
        world.Set(entity, new Barred());
        return true;
    }

    // The way over the bridge, from the front to the other end.
    private static (int C, int R) Way(int turn) => turn switch
    {
        0 => (0, -1),
        1 => (1, 0),
        2 => (0, 1),
        _ => (-1, 0),
    };

    private static bool Touches(Building a, Building b) =>
        a.Column <= b.Column + b.Columns && b.Column <= a.Column + a.Columns
        && a.Row <= b.Row + b.Rows && b.Row <= a.Row + a.Rows;

    private static bool[] Around(CostMap map, int start)
    {
        var seen = new bool[map.Width * map.Height];
        seen[start] = true;
        var open = new Stack<int>([start]);
        while (open.TryPop(out var cell))
        {
            for (var direction = 0; direction < 4; direction++)
            {
                if (map.Neighbor(cell, direction, long.MaxValue) is >= 0 and var next && !seen[next])
                {
                    seen[next] = true;
                    open.Push(next);
                }
            }
        }
        return seen;
    }
}
