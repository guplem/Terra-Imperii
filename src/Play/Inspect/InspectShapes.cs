using Terra.Play.Cities;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using static Terra.Play.Inspect.InspectLines;

namespace Terra.Play.Inspect;

/// <summary>One shape on the ground.</summary>
/// <param name="Mark">What it says. A solid part and a cell are closed rings, and all others are open lines.</param>
/// <param name="Line">The corners, in millimetres.</param>
/// <param name="Building">The building on whose floor it lies, or 0 for a shape on the land.</param>
public sealed record InspectShape(InspectMark Mark, IReadOnlyList<Position> Line, int Building = 0);

/// <summary>
/// The shapes of F3 in the world, and the words over the people. Each one is an answer of the rules, and none is a copy,
/// because a wrong picture is worse than none. It reads only the world that the screen shows, and changes nothing.
/// </summary>
public static class InspectShapes
{
    /// <summary>In metres around the middle of the picture.</summary>
    public const int Around = 40;

    /// <summary>More lines over the heads than this hide each other.</summary>
    public const int MostWords = 12;

    private const int Far = Around * 1000;
    private const int MostCells = 60;

    /// <param name="world">What the city of the player sees.</param>
    /// <param name="ways">A cache that only these shapes use.</param>
    /// <param name="middle">The middle of the picture.</param>
    public static IEnumerable<InspectShape> Of(World world, Ways ways, Position middle)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (!IsShown(world, middle, building.Middle))
            {
                continue;
            }
            foreach (var cell in building.Cells())
            {
                yield return new(InspectMark.Cells, Ring(cell), entity.Id);
            }
            foreach (var part in Stride.SolidParts(world, entity, building))
            {
                yield return new(InspectMark.Solid, part, entity.Id);
            }
            if (!building.Kind.Open)
            {
                yield return new(InspectMark.Door, [building.Entrance.Center, building.Door.Center], entity.Id);
            }
        }
        foreach (var (at, circle) in Stride.SolidTrunks(world))
        {
            if (IsShown(world, middle, at))
            {
                yield return new(InspectMark.Solid, circle());
            }
        }
        foreach (var cell in Near(world, middle))
        {
            if (Stride.IsClosed(world, ways, cell) && IsShown(world, middle, cell.Center))
            {
                yield return new(InspectMark.Solid, Ring(cell));
            }
        }
        foreach (var (person, _) in world.All<Citizen>())
        {
            if (!world.IsForeign(person.Id) && IsShown(world, middle, world.Get<Position>(person)!))
            {
                // The rules can know a way through land that the player did not see yet.
                var way = Course.Of(world, ways, person, MostCells).TakeWhile(at => IsKnown(world, at)).ToList();
                if (way.Count > 1)
                {
                    yield return new(InspectMark.Way, way);
                }
            }
        }
    }

    /// <summary>One short line for each of the nearest people, and how many people are near.</summary>
    public static (IReadOnlyList<(int Person, string Words)> People, int Near) Words(World world, Position middle)
    {
        var near = world.All<Citizen>().Select(item => (item.Entity, At: world.Get<Position>(item.Entity)!))
            .Where(item => IsShown(world, middle, item.At)).OrderBy(item => Apart(item.At, middle)).ToList();
        return ([.. near.Take(MostWords).Select(item => (item.Entity.Id, About(world, item.Entity)))], near.Count);
    }

    /// <summary>What the colors say.</summary>
    /// <param name="words">People with a line.</param>
    /// <param name="near">People near the middle of the picture.</param>
    /// <param name="ownMs">What the shapes cost each time.</param>
    public static IReadOnlyList<string> Legend(int words, int near, double ownMs) =>
    [
        "",
        Line($"shapes, {Around} m around the middle (yellow, orange and pink: of the model, all others: of the rules)"),
        .. InspectMarks.All.Select(row => $"  {row.Color}: {row.Meaning}"),
        Line($"  a body keeps {Stride.SolidAir / 1000.0:F1} m from red, and red circles count that"),
        Line($"  words over {words} of {near} people · shapes cost {ownMs:F1} ms, 4 times a second"),
    ];

    private static string About(World world, Entity person)
    {
        if (world.IsForeign(person.Id))
        {
            return $"#{person.Id} of another city";
        }
        var errand = world.TryGet<Errand>(person, out var task)
            ? $"{task.Kind}{(task.Good == Good.None ? "" : $" {task.Good} {task.Amount}")}{(task.To == 0 ? "" : $" to #{task.To}")}"
            : $"no errand{(world.TryGet<Doing>(person, out var doing) ? $", {doing.Act.Deed}" : "")}";
        return $"#{person.Id} {errand}{string.Concat(Loads(world, person).Select(load => $" · {load}"))}";
    }

    // All three can be true at once: the hands, the basket of a home keeper and the cart.
    private static IEnumerable<string> Loads(World world, Entity person)
    {
        if (world.TryGet<Hands>(person, out var hands) && hands.Load != Good.None)
        {
            yield return $"has {hands.Load} {hands.Amount}";
        }
        if (Basket.Of(world, person) is var basket && GoodKinds.All.Any(good => basket[good] > 0))
        {
            yield return $"basket {ThingLines.List(basket)}";
        }
        if (Carriers.Led(world, person) is { } led && world.TryGet<Carrier>(led, out var cart))
        {
            yield return $"cart #{led.Id} {(cart.Load == Good.None ? "empty" : $"{cart.Load} {cart.Amount}")}";
        }
    }

    private static IEnumerable<Cell> Near(World world, Position middle)
    {
        const int cells = Far / Land.CellSize;
        var (land, here) = (world.All<Land>()[0].Component, Cell.Of(middle));
        for (var r = here.R - cells; r <= here.R + cells; r++)
        {
            for (var c = here.C - cells; c <= here.C + cells; c++)
            {
                if (land.Has(new(c, r)))
                {
                    yield return new(c, r);
                }
            }
        }
    }

    private static Position[] Ring(Cell cell)
    {
        var (x, z) = (cell.C * Land.CellSize, cell.R * Land.CellSize);
        return [new(x, z), new(x + Land.CellSize, z), new(x + Land.CellSize, z + Land.CellSize), new(x, z + Land.CellSize)];
    }

    private static bool IsShown(World world, Position middle, Position at) => Reach.Near(middle, at, Far) && IsKnown(world, at);

    private static bool IsKnown(World world, Position at) => Sights.Of(world, Ownership.FirstCity, at) != View.Unknown;

    private static long Apart(Position a, Position b) => (((long)a.X - b.X) * ((long)a.X - b.X)) + (((long)a.Z - b.Z) * ((long)a.Z - b.Z));
}
