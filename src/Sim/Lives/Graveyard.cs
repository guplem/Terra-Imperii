using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Lives;

/// <summary>Finds the place of a grave. The graves of a city lie in rows outside the houses, and a full yard gets a new one.</summary>
internal sealed class Graveyard
{
    /// <summary>The cells between two graves, so that a person can walk around each one.</summary>
    public const int Step = 2;

    private const int InARow = 6;
    private const int Rows = 6;

    /// <summary>A new yard needs room for this many graves.</summary>
    private const int Least = 12;

    // In cells: from the houses, from the middle of the city, and between two places to try.
    private const int Quiet = 8;
    private const int Nearest = 14;
    private const int Farthest = 90;
    private const int Search = 4;
    private const int MostRise = 700;

    private readonly World _world;
    private readonly Ways _ways;
    private readonly Territory _territory;
    private readonly int _city;
    private readonly Land _land;
    private readonly Dictionary<Cell, bool> _taken = [];
    private readonly Building[] _buildings;

    public Graveyard(World world, Ways ways, Territory territory, int city)
    {
        (_world, _ways, _territory, _city, _land) = (world, ways, territory, city, Placement.TheLand(world));
        _buildings = [.. world.All<Building>().Select(item => item.Component)];
        foreach (var (entity, building) in world.All<Building>())
        {
            var field = world.TryGet<Field>(entity, out var its) ? its.Cells : new([]);
            foreach (var cell in building.Cells().Append(building.Entrance).Concat(Crossings.Mouths(building)).Concat(field))
            {
                _taken[cell] = true;
            }
        }
        foreach (var (tree, _) in world.All<Tree>())
        {
            Take(tree);
        }
        // A new tree grows where the old one stood.
        foreach (var (stump, _) in world.All<Stump>())
        {
            Take(stump);
        }
        foreach (var (sapling, _) in world.All<Sapling>())
        {
            Take(sapling);
        }
        foreach (var (stone, _) in world.All<StoneOutcrop>())
        {
            Take(stone);
        }
        foreach (var (grave, _) in world.All<Grave>())
        {
            Take(grave);
        }
        // Nobody could fetch goods from under a stone.
        foreach (var (pile, _) in world.All<Pile>())
        {
            Take(pile);
        }
        foreach (var (cart, carrier) in world.All<Carrier>())
        {
            Take(cart);
            _taken[Cell.Of(carrier.Poles)] = true;
        }
    }

    private void Take(Entity thing)
    {
        if (_world.TryGet<Position>(thing, out var at))
        {
            _taken[Cell.Of(at)] = true;
        }
    }

    /// <summary>The next free place, with the first grave of its yard, or 0 for a new yard.</summary>
    public (Cell Place, int Yard)? Next()
    {
        var last = Ownership.All<Grave>(_world, _city).LastOrDefault(item => _world.Has<Position>(item.Entity));
        if (last.Component is { } grave && Cell.Of(_world.Get<Position>(new(grave.Yard))) is var first
            && Slots(first).Where(Fits).Select(cell => (Cell?)cell).FirstOrDefault() is { } free)
        {
            return (free, grave.Yard);
        }
        return Start() is { } start ? (start, 0) : null;
    }

    private static IEnumerable<Cell> Slots(Cell first) =>
        Enumerable.Range(0, InARow * Rows).Select(i => new Cell(first.C + (i % InARow * Step), first.R + (i / InARow * Step)));

    // The nearest quiet place around the city.
    private Cell? Start()
    {
        var middle = Cell.Of(Ownership.Middle(_world, _city));
        for (var ring = Nearest; ring <= Farthest; ring += Search)
        {
            for (var along = -ring; along < ring; along += Search)
            {
                foreach (var cell in (ReadOnlySpan<Cell>)
                    [new(middle.C + along, middle.R - ring), new(middle.C + ring, middle.R + along), new(middle.C - along, middle.R + ring), new(middle.C - ring, middle.R - along)])
                {
                    if (IsQuiet(cell) && Fits(cell) && Slots(cell).Count(Fits) >= Least && _ways.CanReach(_world, Door(middle), Front(cell)))
                    {
                        return cell;
                    }
                }
            }
        }
        return null;
    }

    // The middle can be inside a house. The people live at the doors.
    private Cell Door(Cell middle) => Ownership.All<Building>(_world, _city)
        .Where(item => !item.Component.Kind.Open).Select(item => (Cell?)item.Component.Entrance).FirstOrDefault() ?? middle;

    /// <summary>The cell before a grave, where the visitors stand.</summary>
    public static Cell Front(Cell grave) => new(grave.C, grave.R + 1);

    private bool IsQuiet(Cell first)
    {
        var (wide, deep) = (InARow * Step, Rows * Step);
        return _buildings.Select(building => building.Bounds).All(building =>
            first.C - Quiet > building.Column + building.Columns || building.Column > first.C + wide + Quiet
            || first.R - Quiet > building.Row + building.Rows || building.Row > first.R + deep + Quiet);
    }

    // The visitors need the cells beside it and before it too. Closed ground on any side is wrong: somebody who stands here
    // could step into the water, and a tree on a cliff can have this cell as the only place to cut it.
    private bool Fits(Cell cell)
    {
        for (var c = -1; c <= 1; c++)
        {
            for (var r = -1; r <= 1; r++)
            {
                var near = new Cell(cell.C + c, cell.R + r);
                if ((r >= 0 && _taken.ContainsKey(near)) || Placement.Ground(_land, near) != Refusal.None)
                {
                    return false;
                }
            }
        }
        // A grave stays for ever, and nobody could dig there any more.
        if (_land.ZoneAt(cell.Center.X, cell.Center.Z) > 0)
        {
            return false;
        }
        var (low, high) = _land.HeightRange(cell.C * Land.CellSize, cell.R * Land.CellSize, Land.CellSize, Land.CellSize);
        return high - low <= MostRise && (_territory.At(_world, cell) ?? _city) == _city;
    }
}
