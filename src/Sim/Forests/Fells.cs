using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Terrain;

namespace Terra.Sim.Forests;

/// <summary>How a tree falls: away from the person, and not on a house. The logs lie beside the stump.</summary>
public static class Fells
{
    // From the foot of the tree, in millimetres.
    private const int Beside = 1_600;
    private const int HalfLog = 950;
    private const int Farther = 2_900;
    private const int Room = 1_300;

    // Two piles with this room between their middles never touch, whatever their turns.
    private const int PileRoom = 2_100;
    private const int Long = 8_000;
    private const int Wide = 1_500;

    // The turns away from the straight line, in thousandths: 0, 35 and 70 degrees to each side.
    private static readonly (int Cos, int Sin)[] Turns = [(1000, 0), (819, 574), (819, -574), (342, 940), (342, -940)];

    /// <summary>The last blow. The tree is a stump now, and it falls.</summary>
    internal static void Start(World world, Entity entity, Position person, int city, Entity by = default)
    {
        var tree = world.Get<Tree>(entity);
        var way = Way(world, entity, person);
        world.Remove<Tree>(entity);
        world.Remove<Felling>(entity);
        world.Remove<WorkDone>(entity);
        world.Set(entity, new Stump(tree.Kind, tree.SizePermille, tree.Turn, world.Now));
        world.Set(entity, new Falling(way.X, way.Z, city, by.Id));
    }

    /// <summary>The trunk is so many logs long. The thick lengths give two logs, because people split them.</summary>
    public static int Lengths(int logs) => (logs + 1) / 2;

    /// <summary>The logs that the tree of this stump gave, or gives when it lies.</summary>
    public static int Logs(Stump stump) => Timber.Logs(new(stump.Kind, stump.SizePermille, stump.Turn));

    /// <summary>The place where the logs of a tree that falls come to rest. The picture rolls them there.</summary>
    public static Position PilePlace(World world, Entity entity) =>
        Reach.Ground(world, LogPlace(world, entity, world.Get<Falling>(entity), Logs(world.Get<Stump>(entity))));

    /// <summary>The tree lies, and it is logs now. The answer is their pile.</summary>
    internal static Entity End(World world, Entity entity)
    {
        var (stump, falling) = (world.Get<Stump>(entity), world.Get<Falling>(entity));
        var (logs, place) = (Logs(stump), PilePlace(world, entity));
        world.Remove<Falling>(entity);
        var pile = Piles.Drop(world, place, Good.Wood, logs, falling.City);
        if (world.Get<Pile>(pile).Amount == logs)
        {
            // A new pile lies along the trunk that it came from.
            world.Set(pile, new Laid(falling.AlongX, falling.AlongZ));
        }
        GoodsLog.Make(world, falling.City, Good.Wood, logs);
        Statistics.Add(world, falling.City, Statistic.TreesCut, person: new(falling.By));
        var cell = Cell.Of(world.Get<Position>(entity));
        if (IsUsed(world, cell) || world.All<Building>().Any(item => Transport.Yard.Clears(item.Component, cell)))
        {
            world.Destroy(entity);
        }
        return pile;
    }

    /// <summary>No tree grows again so near to a building, in cells. Its crown would go through the roof.</summary>
    internal const int Yard = 3;

    /// <summary>The place is in the building or in its yard.</summary>
    internal static bool IsNear(Building building, Cell cell) =>
        building.Bounds is var box && cell.C >= box.Column - Yard && cell.C < box.Column + box.Columns + Yard
        && cell.R >= box.Row - Yard && cell.R < box.Row + box.Rows + Yard;

    /// <summary>A new building takes its ground, and people take the young trees out of its yard. A road or a square has no yard.</summary>
    internal static void Clear(World world, Building building) =>
        Clear(world, cell => Transport.Yard.Clears(building, cell), building.Kind.Open ? building.Covers : cell => IsNear(building, cell));

    /// <summary>A field takes this ground. People take the stumps and the young trees out.</summary>
    internal static void Clear(World world, Func<Cell, bool> covers) => Clear(world, covers, covers);

    private static void Clear(World world, Func<Cell, bool> covers, Func<Cell, bool> isTooNear)
    {
        Wilds.WildRules.Clear(world, covers);
        foreach (var (entity, _) in world.All<Stump>())
        {
            // The site gets the logs of a tree that still falls. After that, its stump goes away.
            if (!world.Has<Falling>(entity) && covers(Cell.Of(world.Get<Position>(entity))))
            {
                world.Destroy(entity);
            }
        }
        foreach (var (entity, _) in world.All<Sapling>())
        {
            if (isTooNear(Cell.Of(world.Get<Position>(entity))))
            {
                world.Destroy(entity);
            }
        }
    }

    private static (int X, int Z) Way(World world, Entity entity, Position person)
    {
        var foot = world.Get<Position>(entity);
        long x = foot.X - person.X;
        long z = foot.Z - person.Z;
        var length = WholeMath.Root((x * x) + (z * z));
        var (alongX, alongZ) = length == 0 ? (1000, 0) : ((int)(x * 1000 / length), (int)(z * 1000 / length));
        var (best, least) = ((X: alongX, Z: alongZ), int.MaxValue);
        foreach (var (cos, sin) in Turns)
        {
            var way = (X: ((alongX * cos) - (alongZ * sin)) / 1000, Z: ((alongX * sin) + (alongZ * cos)) / 1000);
            var harm = Harm(world, entity, foot, way);
            if (harm < least)
            {
                (best, least) = (way, harm);
            }
        }
        return best;
    }

    // A house in the way is much worse than another tree.
    private static int Harm(World world, Entity entity, Position foot, (int X, int Z) way)
    {
        var harm = 0;
        for (var far = 2_000; far <= Long; far += Land.CellSize / 2)
        {
            var cell = Cell.Of(new(foot.X + (way.X * far / 1000), foot.Z + (way.Z * far / 1000)));
            harm += world.All<Building>().Any(item => !item.Component.Kind.Open && item.Component.Covers(cell)) ? 100 : 0;
        }
        foreach (var (other, _) in world.All<Tree>())
        {
            var place = world.Get<Position>(other);
            long x = place.X - foot.X;
            long z = place.Z - foot.Z;
            if (other == entity || Math.Abs(x) > Long || Math.Abs(z) > Long)
            {
                continue;
            }
            var along = ((x * way.X) + (z * way.Z)) / 1000;
            var aside = Math.Abs((x * way.Z) - (z * way.X)) / 1000;
            harm += along is > 0 and < Long && aside < Wide ? 1 : 0;
        }
        return harm;
    }

    // The trunk lies on the line of the fall, and its logs roll to one side of it. So the pile is beside the middle of the
    // trunk, or a little before or after it. No log is in a stump, a trunk, a crop or an older pile.
    private static Position LogPlace(World world, Entity entity, Falling way, int logs)
    {
        var foot = world.Get<Position>(entity);
        var middle = (Beside / 5) + (HalfLog * Lengths(logs));
        foreach (var side in (ReadOnlySpan<int>)[Beside, -Beside, Farther, -Farther])
        {
            foreach (var along in (ReadOnlySpan<int>)[middle, middle - 1_200, middle + 1_200])
            {
                var place = new Position(
                    foot.X + (((way.AlongX * along) - (way.AlongZ * side)) / 1000),
                    foot.Z + (((way.AlongZ * along) + (way.AlongX * side)) / 1000));
                if (IsOpen(world, place))
                {
                    return place;
                }
            }
        }
        return foot;
    }

    private static bool IsOpen(World world, Position place)
    {
        var cell = Cell.Of(place);
        return Placement.Ground(Placement.TheLand(world), cell) == Refusal.None && !IsUsed(world, cell)
            && !world.All<Pile>().Any(item => Reach.Near(place, world.Get<Position>(item.Entity), PileRoom))
            && !world.All<Tree>().Any(item => Reach.Near(place, world.Get<Position>(item.Entity), Room))
            && !world.All<Stump>().Any(item => Reach.Near(place, world.Get<Position>(item.Entity), Room));
    }

    private static bool IsUsed(World world, Cell cell) =>
        world.All<Building>().Any(item => item.Component.Covers(cell)) || world.All<Field>().Any(item => item.Component.Cells.Contains(cell));
}
