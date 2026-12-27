using Terra.Sim.Terrain;

namespace Terra.Sim.Swimming;

/// <summary>A straight way through deep water, from an open cell to another one.</summary>
/// <param name="From">The cell where the body goes into the water.</param>
/// <param name="To">The cell where it comes out.</param>
/// <param name="Length">The length, as the cost of a walk over flat grass: 10 for each cell.</param>
internal readonly record struct SwimPlace(Cell From, Cell To, int Length);

/// <summary>
/// The places where people can swim from one bank to the other one. They depend only on the land, so a loaded game has the
/// same. A few of them are enough: one for each direction in each small square.
/// </summary>
internal static class SwimPlaces
{
    /// <summary>The longest swim: 24 metres. The widest river has 16. So nobody swims far out into the sea.</summary>
    public const int Longest = 120;

    private const int Square = 4;

    private static readonly (int C, int R)[] Ways = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    public static SwimPlace[] Of(Land land)
    {
        var best = new Dictionary<(int, int, int), SwimPlace>();
        for (var r = 0; r < land.Rows; r++)
        {
            for (var c = 0; c < land.Columns; c++)
            {
                if (land.StepCost(c, r) == 0)
                {
                    continue;
                }
                for (var way = 0; way < Ways.Length; way++)
                {
                    var key = (c / Square, r / Square, way);
                    if (land.IsDeep(c + Ways[way].C, r + Ways[way].R)
                        && Along(land, new(c, r), way, cell => land.StepCost(cell.C, cell.R) > 0) is { } place
                        && (!best.TryGetValue(key, out var known) || place.Length < known.Length))
                    {
                        best[key] = place;
                    }
                }
            }
        }
        return [.. best.Values.OrderBy(place => place.From.R).ThenBy(place => place.From.C).ThenBy(place => place.To.R).ThenBy(place => place.To.C)];
    }

    /// <summary>The straight ways out of the water, from a cell in it.</summary>
    /// <param name="land">The land.</param>
    /// <param name="from">A cell in deep water.</param>
    /// <param name="isOpen">A person can stand in this cell.</param>
    public static IEnumerable<SwimPlace> Out(Land land, Cell from, Func<Cell, bool> isOpen)
    {
        for (var way = 0; way < Ways.Length; way++)
        {
            if (Along(land, from, way, isOpen) is { } place)
            {
                yield return place;
            }
        }
    }

    // From the middle of a cell to the middle of the first open one. Only deep water can lie between them.
    private static SwimPlace? Along(Land land, Cell from, int way, Func<Cell, bool> isOpen)
    {
        var (c, r) = Ways[way];
        var step = c != 0 && r != 0 ? 14 : 10;
        for (var (at, length) = (new Cell(from.C + c, from.R + r), step); length <= Longest; (at, length) = (new(at.C + c, at.R + r), length + step))
        {
            if (land.Has(at) && isOpen(at))
            {
                return new(from, at, length);
            }
            if (!land.IsDeep(at.C, at.R))
            {
                return null;
            }
        }
        return null;
    }
}
