using Terra.Sim.Core;

namespace Terra.Sim.Terrain;

public enum Ground : byte
{
    Sea,
    River,
    Sand,
    Grass,
    Stone,

    /// <summary>Red and soft.</summary>
    Clay,
    Ore,
}

/// <summary>
/// The ground of the map. It never changes. Columns go east, rows go south, and the origin is the north-west corner.
/// Lengths are millimetres and the sea level is 0. A place outside the map reads as the nearest place inside it.
/// </summary>
public sealed partial record Land
{
    public const int CellSize = 2000;

    /// <summary>The value of <see cref="CornerWater"/> for a corner with no water near it.</summary>
    public const int NoWater = int.MinValue;

    // One value for each corner, row after row.
    private readonly int[] _height;
    private readonly int[] _water;
    private readonly Ground[] _ground;
    private readonly int[] _fresh;

    // A land from an old save has none of these two.
    private readonly int[]? _zone;
    private readonly int[]? _rich;
    private readonly string _digest;

    internal Land(int columns, int rows, Position start, int[] height, int[] water, Ground[] ground, int[] fresh,
        int[]? zone = null, int[]? rich = null)
    {
        (Columns, Rows, Start) = (columns, rows, start);
        (_height, _water, _ground, _fresh) = (height, water, ground, fresh);
        (_zone, _rich) = (zone, rich);
        _digest = Digest();
    }

    /// <summary>The number of cells from west to east.</summary>
    public int Columns { get; }

    /// <summary>The number of cells from north to south.</summary>
    public int Rows { get; }

    /// <summary>The place for the first settlers: flat, and near fresh water.</summary>
    public Position Start { get; }

    /// <summary>Each corner has all its values. A save from another place can lack some.</summary>
    public bool IsWhole => Columns > 0 && Rows > 0 && (Columns + 1L) * (Rows + 1L) is var count
        && _height?.Length == count && _water?.Length == count && _ground?.Length == count && _fresh?.Length == count
        && (_zone == null ? _rich == null : _zone.Length == count && _rich?.Length == count);

    /// <summary>The land says where its materials are. See <c>Sim.Deposits</c>.</summary>
    public bool HasZones => _zone != null;

    public bool Has(Cell cell) => cell.C >= 0 && cell.R >= 0 && cell.C < Columns && cell.R < Rows;

    public int CornerHeight(int c, int r) => _height[Corner(c, r)];

    /// <summary>
    /// The height of the water surface, or <see cref="NoWater"/>. The corner is under water only if the surface is
    /// above its height. The dry corners next to water have a value too, so that a surface can end under the ground.
    /// </summary>
    public int CornerWater(int c, int r) => _water[Corner(c, r)];

    /// <summary>A short text for the whole land, so that the state hash of the world stays cheap.</summary>
    public override string ToString() => _digest;

    private int Corner(int c, int r) => (Math.Clamp(r, 0, Rows) * (Columns + 1)) + Math.Clamp(c, 0, Columns);

    private string Digest()
    {
        var hash = 0xCBF29CE484222325;
        void Add(int value)
        {
            hash = (hash ^ (uint)value) * 0x100000001B3;
        }
        Add(Columns);
        Add(Rows);
        Add(Start.X);
        Add(Start.Z);
        for (var i = 0; i < _height.Length; i++)
        {
            Add(_height[i]);
            Add(_water[i]);
            Add((int)_ground[i]);
            Add(_fresh[i]);
        }
        for (var i = 0; i < _zone?.Length; i++)
        {
            Add(_zone[i]);
            Add(_rich![i]);
        }
        return $"Land {hash:X16}";
    }
}
