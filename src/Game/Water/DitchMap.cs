using Godot;
using Terra.Game.Land;
using Terra.Play.Water;
using Terra.Sim.Terrain;

namespace Terra.Game.Water;

/// <summary>
/// The distance to the canals, as a picture for the shaders. It covers only the part of the land with canals, so it stays
/// small. `ditch.gdshaderinc` reads it.
/// </summary>
/// <param name="Values">One byte for each pixel: 255 is <see cref="Far"/> or more.</param>
/// <param name="Columns">The pixels from west to east.</param>
/// <param name="Rows">The pixels from north to south.</param>
/// <param name="Start">The north west corner in metres.</param>
internal sealed record DitchMap(byte[] Values, int Columns, int Rows, Vector2 Start)
{
    /// <summary>The metres of a pixel.</summary>
    public const float Pixel = 0.5f;

    /// <summary>The largest distance that the picture knows, in widths of the ditch.</summary>
    public const float Far = 2;

    // The ground is whole from `ChannelShape.Cut`, and the first blade grows a little farther away: see `grass.gdshader`.
    private const double Bare = 1.08;

    private const int Steps = (int)(Relief.Cell / Pixel);

    /// <summary>The place and the size of the picture in metres.</summary>
    public Vector4 Area => new(Start.X, Start.Y, Columns * Pixel, Rows * Pixel);

    /// <param name="shape">All canals.</param>
    /// <param name="sites">Where people still dig. The ground has no hole there, but no grass.</param>
    public static DitchMap Of(ChannelShape shape, HashSet<Cell> sites)
    {
        var cells = shape.Cells.Select(item => item.Cell).Union(sites).ToList();
        if (cells.Count == 0)
        {
            return new([255], 1, 1, Vector2.Zero);
        }

        // The last pixels at each side are far from every ditch, because the shader repeats them for the rest of the land.
        var (left, top) = (cells.Min(cell => cell.C) - 3, cells.Min(cell => cell.R) - 3);
        var (columns, rows) = ((cells.Max(cell => cell.C) + 4 - left) * Steps, (cells.Max(cell => cell.R) + 4 - top) * Steps);
        var values = new byte[columns * rows];
        Array.Fill(values, (byte)255);
        foreach (var cell in cells.SelectMany(Farms.Patch.Around).Distinct())
        {
            for (var i = 0; i < Steps * Steps; i++)
            {
                var (column, row) = (((cell.C - left) * Steps) + (i % Steps), ((cell.R - top) * Steps) + (i / Steps));
                var side = shape.At((left * Relief.Cell) + ((column + 0.5f) * Pixel), (top * Relief.Cell) + ((row + 0.5f) * Pixel))?.Side ?? Far;
                side = sites.Contains(cell) ? Math.Min(side, Bare) : side;
                values[(row * columns) + column] = (byte)Math.Min(255, (side / Far * 255) + 0.5);
            }
        }
        return new(values, columns, rows, new Vector2(left, top) * Relief.Cell);
    }
}
