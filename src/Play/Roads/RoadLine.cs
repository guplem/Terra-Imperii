using System.Numerics;
using Terra.Sim.Terrain;

namespace Terra.Play.Roads;

/// <summary>
/// The surface of some cells of a road: a line of one width through the places of <see cref="RoadShape"/>, with round ends
/// and round corners where lines meet. Where roads lie side by side, it is one wide surface. All places are in metres.
/// </summary>
public sealed class RoadLine
{
    /// <summary>The value of <see cref="Depth"/> at the side of the road.</summary>
    public const float Border = 0.5f;

    /// <summary>Half of the width of a ready road, in cells.</summary>
    public const float ReadyHalf = 0.62f;

    /// <summary>Half of the width of a road that waits for its stones, in cells.</summary>
    public const float SiteHalf = 0.54f;

    private const float Cell = Land.CellSize / 1000f;

    // The value goes from 1 to 0 over this distance at the side, in cells.
    private const float Soft = 0.8f;

    // How far a line fills the corner beside it, in cells.
    private const float Reach = 1.18f;

    // A piece begins at most this many cells from a place that it reaches.
    private const int Block = 2;

    // The side of a wide road is the mean of the cells so near, in cells. It hides the steps of a stair.
    private const float Mean = 2;

    // This mean gives the side of a wide road the same place as the side of a narrow one, for half a width of 0.62.
    private const float AtSide = 0.44f;
    private const float Steep = 2.45f;

    // A wide road fills its steps, and this is the farthest place of one from its cell, in cells.
    private const float Fills = 0.9f;

    // The sum of the weights of a mean over cells that are all there.
    private const float All = Mean * Mean * MathF.PI / 3;

    private static readonly IReadOnlyList<(Vector2, Vector2)> Nothing = [];

    private readonly IReadOnlySet<Cell> _cells;
    private readonly float _half;
    private readonly float _full;
    private readonly Dictionary<Cell, IReadOnlyList<(Vector2 From, Vector2 To)>> _pieces = [];

    /// <param name="shape">The places of all roads.</param>
    /// <param name="cells">The cells to draw. The line goes only between these.</param>
    /// <param name="half">Half of the width, in cells.</param>
    public RoadLine(RoadShape shape, IReadOnlySet<Cell> cells, float half)
    {
        (Shape, _cells, _half) = (shape, cells, half);
        // A long straight line has the value of the border at its side, as the distance says it too.
        _full = Border / Power(half, -Reach, Reach);
    }

    public RoadShape Shape { get; }

    /// <summary>How far a place is inside the road: 0 outside, <see cref="Border"/> at the side, and more in the middle.</summary>
    public float Depth(Vector2 place)
    {
        var at = place / Cell;
        var here = new Cell((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y));
        var (far, filled) = (float.MaxValue, 0f);
        var (farBroad, broad) = (float.MaxValue, 0f);
        for (var r = here.R - Block; r <= here.R + Block; r++)
        {
            for (var c = here.C - Block; c <= here.C + Block; c++)
            {
                var cell = new Cell(c, r);
                if (Shape.IsBroad(cell))
                {
                    var apart = Vector2.DistanceSquared(at, new(c + 0.5f, r + 0.5f));
                    var near = Math.Max(0, 1 - (apart / (Mean * Mean)));
                    broad += near * near;
                    farBroad = _cells.Contains(cell) ? Math.Min(farBroad, MathF.Sqrt(apart)) : farBroad;
                    if (!_cells.Contains(cell) || !Shape.IsHeld(cell))
                    {
                        continue;
                    }
                    // The mean makes the end round, but a bridge or a door needs all of it.
                }
                foreach (var (from, to) in PiecesOf(cell))
                {
                    var (aside, along, length) = Measure(at, from, to);
                    far = Math.Min(far, Vector2.Distance(at, length == 0 ? from : Vector2.Lerp(from, to, Math.Clamp(along / length, 0, 1))));
                    filled += Power(aside, -along, length - along);
                }
            }
        }
        var narrow = Math.Max(Border + ((_half - far) / Soft), filled * _full);
        var wide = Math.Min(Border + (((broad / All) - AtSide) * Steep) - ((ReadyHalf - _half) / Soft), Border + ((Fills - farBroad) / Soft));
        return Math.Clamp(Math.Max(narrow, wide), 0, 1.2f);
    }

    /// <summary>The ground below the stones of this cell, as strips with four corners. The plants leave them.</summary>
    public IEnumerable<Vector2[]> Strips(Cell cell)
    {
        if (Shape.IsBroad(cell))
        {
            var (from, size) = (new Vector2(cell.C, cell.R) * Cell, Cell);
            yield return [from, from + new Vector2(size, 0), from + new Vector2(size, size), from + new Vector2(0, size)];
            yield break;
        }
        foreach (var (from, to) in PiecesOf(cell))
        {
            var way = from == to ? Vector2.UnitX : Vector2.Normalize(to - from);
            var aside = new Vector2(-way.Y, way.X) * _half;
            // An end is round, and a curve has no gap between two strips.
            var (first, last) = (from - (way * _half), to + (way * (from == to ? _half : 0)));
            yield return [(first - aside) * Cell, (last - aside) * Cell, (last + aside) * Cell, (first + aside) * Cell];
        }
    }

    /// <summary>The cell of the road that the player sees at this place, or null.</summary>
    public Cell? CellAt(Vector2 place)
    {
        if (Depth(place) <= Border)
        {
            return null;
        }
        var at = place / Cell;
        var (found, best) = ((Cell?)null, float.MaxValue);
        for (var r = (int)MathF.Floor(at.Y) - Block; r <= (int)MathF.Floor(at.Y) + Block; r++)
        {
            for (var c = (int)MathF.Floor(at.X) - Block; c <= (int)MathF.Floor(at.X) + Block; c++)
            {
                var cell = new Cell(c, r);
                if (_cells.Contains(cell) && Vector2.Distance(place, Shape.At(cell)) is var far && far < best)
                {
                    (found, best) = (cell, far);
                }
            }
        }
        return found;
    }

    // From the place of the cell to the middle of the way to each neighbor, in cells.
    private IReadOnlyList<(Vector2 From, Vector2 To)> PiecesOf(Cell cell)
    {
        if (!_cells.Contains(cell))
        {
            return Nothing;
        }
        if (!_pieces.TryGetValue(cell, out var pieces))
        {
            var from = Shape.At(cell) / Cell;
            (Vector2, Vector2)[] found = [.. Shape.Next(cell).Where(_cells.Contains).Select(next => (from, (from + (Shape.At(next) / Cell)) / 2))];
            _pieces[cell] = pieces = found.Length > 0 ? found : [(from, from)];
        }
        return pieces;
    }

    // The distance from the endless line, and the place along it from its first end.
    private static (float Aside, float Along, float Length) Measure(Vector2 at, Vector2 from, Vector2 to)
    {
        var (way, length) = (to - from, Vector2.Distance(from, to));
        if (length == 0)
        {
            return (Vector2.Distance(at, from), 0, 0);
        }
        way /= length;
        var apart = at - from;
        return (Math.Abs((apart.X * way.Y) - (apart.Y * way.X)), Vector2.Dot(apart, way), length);
    }

    // The sum of (1 - distance² / reach²)² over a piece of a line. Two pieces in a row give the same as one long piece, so
    // a line has no knots, and two lines that meet fill the corner between them.
    private static float Power(float aside, float from, float to)
    {
        var inner = 1 - (aside * aside / (Reach * Reach));
        if (inner <= 0)
        {
            return 0;
        }
        var end = Reach * MathF.Sqrt(inner);
        float Sum(float along)
        {
            var at = Math.Clamp(along, -end, end);
            var square = at * at / (Reach * Reach);
            return at * ((inner * inner) - (2 * inner * square / 3) + (square * square / 5));
        }
        return Sum(to) - Sum(from);
    }
}
