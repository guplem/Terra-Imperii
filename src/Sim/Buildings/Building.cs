using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>A building, ready or not. The entity also has a <see cref="Position"/>: the middle of the building.</summary>
/// <param name="Type">The row in <see cref="BuildingKinds"/>.</param>
/// <param name="Column">The most western column.</param>
/// <param name="Row">The most northern row.</param>
/// <param name="Turn">The side of the front: 0 south, 1 west, 2 north, 3 east.</param>
public sealed record Building(BuildingType Type, int Column, int Row, int Turn)
{
    /// <summary>The people who built it. It keeps their look and their size. <see cref="Culture.Plan"/> sets it.</summary>
    public Civilization Builders { get; init; }

    /// <summary>The cells from one end to the other, for a building that the player drags to its size. Else it is 0.</summary>
    public int Length { get; init; }

    /// <summary>How it leaves the grid, or null for a building that looks straight to one of the four sides.</summary>
    public Slant? Slant { get; init; }

    public BuildingKind Kind => BuildingKinds.Of(Type, Builders, Length);

    /// <summary>What it is for the city. The rules ask for this, and not for the type.</summary>
    public Role Role => BuildingKinds.RoleOf(Type);

    /// <summary>The angle of the front, from 0 to 359: 0 is south, and 90 is west.</summary>
    public int Degrees => (Turn * 90) + (Slant?.Degrees ?? 0);

    /// <summary>The cells from west to east, without the slant. <see cref="Bounds"/> has all cells.</summary>
    public int Columns => Turn % 2 == 0 ? Kind.Width : Kind.Depth;

    public int Rows => Turn % 2 == 0 ? Kind.Depth : Kind.Width;

    /// <summary>
    /// The cell in front of the door. Everybody goes in and out here. A road is its own entrance, and the one of a bridge is
    /// its first cell.
    /// </summary>
    public Cell Entrance => Slant != null ? TurnedGround.Of(this).Entrance : Kind.Open ? Door : Before;

    private Cell Before => Turn switch
    {
        0 => new(Column + (Columns / 2), Row + Rows),
        1 => new(Column - 1, Row + (Rows / 2)),
        2 => new(Column + (Columns / 2), Row - 1),
        _ => new(Column + Columns, Row + (Rows / 2)),
    };

    /// <summary>The cell just inside the door.</summary>
    public Cell Door => Slant != null ? TurnedGround.Of(this).Door : Turn switch
    {
        0 => Before with { R = Before.R - 1 },
        1 => Before with { C = Before.C + 1 },
        2 => Before with { R = Before.R + 1 },
        _ => Before with { C = Before.C - 1 },
    };

    public Position Middle =>
        new((((2 * Column) + Columns) * Land.CellSize / 2) + (Slant?.East ?? 0), (((2 * Row) + Rows) * Land.CellSize / 2) + (Slant?.South ?? 0));

    /// <summary>
    /// The building closes this cell. Aslant, it also closes the cells that its walls only cut, so not the whole cell is
    /// inside: for the place of a person, ask <see cref="Holds"/>.
    /// </summary>
    public bool Covers(Cell cell) => Slant != null ? IsNear(cell) && TurnedGround.Of(this).Covers(cell)
        : cell.C >= Column && cell.R >= Row && cell.C < Column + Columns && cell.R < Row + Rows;

    // No building is larger. Many rules ask each building about each person, and almost all of them are far away.
    internal const int Farthest = 24;

    private bool IsNear(Cell cell) => cell.C - Column is > -Farthest and < Farthest && cell.R - Row is > -Farthest and < Farthest;

    /// <summary>The place is between its walls.</summary>
    public bool Holds(Position at) => Slant != null ? IsNear(Cell.Of(at)) && TurnedGround.Of(this).Walls.Holds(at) : Covers(Cell.Of(at));

    /// <summary>The place of the door along the front, in millimetres from its middle.</summary>
    public int DoorAside => Doors.AsideOf(Type, Builders);

    /// <summary>The two buildings need the same ground. Two walls can touch.</summary>
    public bool Overlaps(Building other) => Placement.Overlap(this, other);

    /// <summary>The rectangle around all its cells.</summary>
    public CellBox Bounds => Slant != null ? TurnedGround.Of(this).Bounds : new(Column, Row, Columns, Rows);

    internal WallBox Walls => Slant != null ? TurnedGround.Of(this).Walls : new(Middle, Turn * 90, Kind.Width * Land.CellSize, Kind.Depth * Land.CellSize);

    /// <summary>
    /// The same building with another middle and another angle. At a right angle it goes to the nearest place on the grid.
    /// </summary>
    public Building StandAt(Position middle, int degrees)
    {
        static int First(int at, int cells)
        {
            var place = at - ((cells - 1) * Land.CellSize / 2);
            return (place < 0 ? place - Land.CellSize + 1 : place) / Land.CellSize;
        }
        var straight = this with { Turn = degrees / 90, Slant = null };
        straight = straight with { Column = First(middle.X, straight.Columns), Row = First(middle.Z, straight.Rows) };
        return degrees % 90 == 0 ? straight
            : straight with { Slant = new(degrees % 90, middle.X - straight.Middle.X, middle.Z - straight.Middle.Z) };
    }

    // The text of the state hash. It names the builders only when they are not Roman, so a Roman city has the same hash as
    // before the other civilizations. In the same way, only a bridge names its length, and only a slanted one its slant. The row is not here: the type, the builders
    // and the length already say which one it is, and a list in a row would show only its type name.
    public override string ToString() =>
        $"Building {{ Type = {Type}, Column = {Column}, Row = {Row}, Turn = {Turn}, Columns = {Columns}, Rows = {Rows}, "
        + $"Entrance = {Entrance}, Door = {Door}, Middle = {Middle}{(Slant == null ? "" : $", {Slant}")}{(Length == 0 ? "" : $", Length = {Length}")}{(Builders == Civilization.Rome ? "" : $", Builders = {Builders}")} }}";

    /// <summary>All cells that <see cref="Covers"/> knows.</summary>
    public IEnumerable<Cell> Cells() => Slant != null ? TurnedGround.Of(this).Cells : Straight();

    private IEnumerable<Cell> Straight()
    {
        for (var r = Row; r < Row + Rows; r++)
        {
            for (var c = Column; c < Column + Columns; c++)
            {
                yield return new(c, r);
            }
        }
    }
}

/// <summary>
/// People take the building down. It is closed: no job, no work and no new goods. Its <c>WorkDone</c> counts the work.
/// </summary>
/// <param name="Since">The tick of the order.</param>
/// <param name="Next">The building that comes in its place, or null.</param>
public sealed record Demolition(long Since, Building? Next);

/// <summary>People must cut this tree, because a site or its field needs the ground. It is a component of the tree.</summary>
/// <param name="Site">The number of the entity of the site.</param>
public sealed record Felling(int Site);

/// <summary>The building is not ready. Its <c>Stock</c> has the goods that came, and its <c>WorkDone</c> the work.</summary>
public sealed record Site(long Since);
