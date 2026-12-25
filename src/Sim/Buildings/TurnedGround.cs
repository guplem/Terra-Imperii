using System.Runtime.CompilerServices;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>
/// The cells of a building that stands aslant. They come only from the building, and many rules ask for them, so each
/// building finds them once.
/// </summary>
internal sealed class TurnedGround
{
    /// <summary>
    /// A cell is closed when its middle is so near to a wall, in millimetres. With this number, no straight step between two
    /// open cells goes through a corner. At a right angle the next middle is a metre away, so a wall there closes no more.
    /// </summary>
    internal const int Edge = 700;

    /// <summary>A place in a cell can only touch a wall that is nearer than this to the middle of the cell.</summary>
    private const int Touch = 1_800;

    private static readonly ConditionalWeakTable<Building, TurnedGround> Known = [];

    private readonly bool[] _closed;

    private TurnedGround(Building building)
    {
        var kind = building.Kind;
        Walls = new(building.Middle, building.Degrees, kind.Width * Land.CellSize, kind.Depth * Land.CellSize);
        var reach = ((kind.Width + kind.Depth) / 2) + 2;
        var middle = Cell.Of(building.Middle);
        List<Cell> cells = [];
        List<Cell> rooms = [];
        for (var i = 0; i < ((2 * reach) + 1) * ((2 * reach) + 1); i++)
        {
            var cell = new Cell(middle.C + (i % ((2 * reach) + 1)) - reach, middle.R + (i / ((2 * reach) + 1)) - reach);
            if (Walls.Holds(cell.Center))
            {
                rooms.Add(cell);
            }
            if (Walls.Far(cell.Center) < Edge)
            {
                cells.Add(cell);
            }
        }
        (Cells, Rooms) = ([.. cells], [.. rooms]);
        var (west, north) = (cells.Min(cell => cell.C), cells.Min(cell => cell.R));
        Bounds = new(west, north, cells.Max(cell => cell.C) - west + 1, cells.Max(cell => cell.R) - north + 1);
        _closed = new bool[Bounds.Columns * Bounds.Rows];
        foreach (var cell in cells)
        {
            _closed[((cell.R - north) * Bounds.Columns) + cell.C - west] = true;
        }
        (Door, Entrance) = FindDoor(building.DoorAside);
        Grounds = [.. Cells.Select(cell => (cell, IsSill(cell), Walls.Holds(cell.Center)))];
        var around = (Bounds.Columns + 2) * (Bounds.Rows + 2);
        Rim = [.. Enumerable.Range(0, around).Select(i => new Cell(west - 1 + (i % (Bounds.Columns + 2)), north - 1 + (i / (Bounds.Columns + 2)))).Where(cell => Walls.Far(cell.Center) < Touch)];
        Alone = [building];
    }

    public WallBox Walls { get; }

    /// <summary>Each cell that nobody can walk on, from north to south.</summary>
    public Cell[] Cells { get; }

    /// <summary>The cells with their middle between the walls.</summary>
    public Cell[] Rooms { get; }

    public CellBox Bounds { get; }

    public Cell Door { get; }

    public Cell Entrance { get; }

    // The map of the ways needs these for each building after each change, so they are ready.

    /// <summary>
    /// The closed cells. A sill is on the straight step between the entrance and the door, and a cell inside has its middle
    /// between the walls.
    /// </summary>
    public (Cell Cell, bool IsSill, bool IsInside)[] Grounds { get; }

    /// <summary>The cells in which a body can touch a wall.</summary>
    public Cell[] Rim { get; }

    /// <summary>A list with only this building, for the many cells that are near no other slanted wall.</summary>
    public Building[] Alone { get; }

    private bool IsSill(Cell cell) => cell.C >= Math.Min(Door.C, Entrance.C) && cell.C <= Math.Max(Door.C, Entrance.C)
        && cell.R >= Math.Min(Door.R, Entrance.R) && cell.R <= Math.Max(Door.R, Entrance.R);

    public static TurnedGround Of(Building building) => Known.GetValue(building, building => new(building));

    public bool Covers(Cell cell) => Bounds.Has(cell) && _closed[((cell.R - Bounds.Row) * Bounds.Columns) + cell.C - Bounds.Column];

    // The straight way through the front that is nearest to the true door, from a cell inside to an open cell. When a wall cuts
    // the cells between them, the open one is two cells away. A long way and a way aslant are a little worse.
    private (Cell Door, Cell Entrance) FindDoor(int middle)
    {
        var best = (Rooms[0], Rooms[0]);
        var least = long.MaxValue;
        foreach (var door in Rooms)
        {
            var (aside, ahead) = Walls.Into(door.Center);
            for (var i = 0; i < 25; i++)
            {
                var outside = new Cell(door.C + (i % 5) - 2, door.R + (i / 5) - 2);
                var (nextAside, nextAhead) = Walls.Into(outside.Center);
                if (nextAhead < Walls.HalfDeep || Covers(outside))
                {
                    continue;
                }
                var through = Math.Abs(aside + ((nextAside - aside) * (Walls.HalfDeep - ahead) / (nextAhead - ahead)) - middle);
                var bad = through + (Math.Abs(nextAside - aside) / 2) + ((nextAhead - ahead) / 4);
                if (bad < least)
                {
                    (least, best) = (bad, (door, outside));
                }
            }
        }
        return best;
    }
}

/// <summary>A rectangle of cells.</summary>
/// <param name="Column">The most western column.</param>
/// <param name="Row">The most northern row.</param>
/// <param name="Columns">From west to east.</param>
/// <param name="Rows">From north to south.</param>
public readonly record struct CellBox(int Column, int Row, int Columns, int Rows)
{
    public bool Has(Cell cell) => cell.C >= Column && cell.R >= Row && cell.C < Column + Columns && cell.R < Row + Rows;

    /// <summary>One free line of cells is between the two.</summary>
    public bool HasLane(CellBox other) =>
        Column > other.Column + other.Columns || other.Column > Column + Columns || Row > other.Row + other.Rows || other.Row > Row + Rows;
}
