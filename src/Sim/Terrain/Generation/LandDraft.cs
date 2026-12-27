using Terra.Sim.Core;
using Terra.Sim.Terrain.Maps;

namespace Terra.Sim.Terrain.Generation;

/// <summary>The land while the stages make it: one value for each corner.</summary>
internal sealed class LandDraft
{
    private const int SmallSide = 384;

    /// <param name="scale">The size of a map that comes from a number.</param>
    public LandDraft(LandScale scale)
        : this(SideOf(scale), SideOf(scale)) => Scale = scale;

    public LandDraft(RealMap real)
        : this(real.Columns, real.Rows) => Real = real;

    private LandDraft(int columns, int rows)
    {
        (Columns, Rows) = (columns, rows);
        Height = new int[Count];
        Water = [.. Enumerable.Repeat(Land.NoWater, Count)];
        Ground = [.. Enumerable.Repeat(Terrain.Ground.Grass, Count)];
        Fresh = new int[Count];
        Inland = new int[Count];
        Channel = new bool[Count];
    }

    public LandScale Scale { get; }

    public int Columns { get; }

    public int Rows { get; }

    public int Width => Columns * Land.CellSize;

    public int Depth => Rows * Land.CellSize;

    public int Count => (Columns + 1) * (Rows + 1);

    /// <summary>The settlers look for their place around here.</summary>
    public Position Middle => Real?.City ?? new(Width / 2, Depth / 2);

    /// <summary>The real place that the land comes from, or nothing for a map from a number.</summary>
    public RealMap? Real { get; }

    public int[] Height { get; }

    public int[] Water { get; }

    public Ground[] Ground { get; }

    /// <summary>The distance to the nearest river.</summary>
    public int[] Fresh { get; }

    /// <summary>The distance to the shore line, positive on the land side.</summary>
    public int[] Inland { get; }

    /// <summary>The corners in the bed of the river, and under its water or not.</summary>
    public bool[] Channel { get; }

    /// <summary>The cells on each side of a map that comes from a number.</summary>
    public static int SideOf(LandScale scale) => SmallSide << (int)scale;

    public int At(int c, int r) => (r * (Columns + 1)) + c;

    public int Nearest(int x, int z) =>
        At(
            Math.Clamp((x + (Land.CellSize / 2)) / Land.CellSize, 0, Columns),
            Math.Clamp((z + (Land.CellSize / 2)) / Land.CellSize, 0, Rows));

    /// <summary>The slope at a corner, in percent.</summary>
    public int Slope(int c, int r)
    {
        long east = Height[At(Math.Min(c + 1, Columns), r)] - Height[At(Math.Max(c - 1, 0), r)];
        long south = Height[At(c, Math.Min(r + 1, Rows))] - Height[At(c, Math.Max(r - 1, 0))];
        return (int)(WholeMath.Root((east * east) + (south * south)) * 100 / (2 * Land.CellSize));
    }
}
