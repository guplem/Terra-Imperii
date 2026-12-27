using Terra.Sim.Terrain;

namespace Terra.Play.Water;

/// <summary>One place of a thin furrow with water.</summary>
/// <param name="X">In metres to the east.</param>
/// <param name="Z">In metres to the south.</param>
/// <param name="Along">The metres from the canal.</param>
/// <param name="Left">The metres to the end of the furrow.</param>
public readonly record struct FurrowPoint(double X, double Z, double Along, double Left);

/// <summary>At a field, the water of a canal goes on in some thin furrows between the rows of the plants.</summary>
public static class FieldFurrows
{
    private const double Size = Land.CellSize / 1000.0;
    private const double Step = 0.4;

    // The water finds a furrow only when it begins this near to the end of the canal.
    private const double Reach = 4.2;
    private const double Shortest = 1.6;
    private const int Most = 3;

    // No two furrows are equally long.
    private static readonly double[] Lengths = [7.5, 5.2, 6.3];

    /// <param name="end">The end of the canal.</param>
    /// <param name="field">The cells of the field.</param>
    /// <param name="across">The way from one row to the next, with the length 1. The low places are at each whole row.</param>
    /// <param name="row">The width of a row.</param>
    /// <param name="firm">The cells of roads and houses. No furrow crosses one.</param>
    public static IReadOnlyList<FurrowPoint[]> From(ChannelEnd end, IReadOnlySet<Cell> field, (double X, double Z) across, double row, IReadOnlySet<Cell> firm)
    {
        bool IsIn(double x, double z) => field.Contains(new((int)Math.Floor(x / Size), (int)Math.Floor(z / Size)));
        var along = (X: -across.Z, Z: across.X);
        var (atRow, atStep) = ((end.X * across.X) + (end.Z * across.Z), (end.X * along.X) + (end.Z * along.Z));
        (double X, double Z) Place(int number, double step) =>
            ((across.X * number * row) + (along.X * step), (across.Z * number * row) + (along.Z * step));
        double Run(int number, double from, int way)
        {
            var length = 0.0;
            while (length < Lengths[0] && Place(number, from + (way * (length + Step))) is var (x, z) && IsIn(x, z))
            {
                length += Step;
            }
            return length;
        }

        bool IsFree(FurrowPoint point) => IsIn(point.X, point.Z) || !firm.Contains(new((int)Math.Floor(point.X / Size), (int)Math.Floor(point.Z / Size)));

        List<(double Away, int Number, double Step)> starts = [];
        var nearest = (int)Math.Round(atRow / row);
        for (var number = nearest - 5; number <= nearest + 5; number++)
        {
            var steps = Enumerable.Range(-16, 33).Select(i => atStep + (i * 0.2)).Where(step => Place(number, step) is var (x, z) && IsIn(x, z)).ToList();
            if (steps.Count > 0)
            {
                var step = steps.MinBy(step => Math.Abs(step - atStep));
                var (x, z) = Place(number, step);
                starts.Add((Math.Sqrt(Math.Pow(x - end.X, 2) + Math.Pow(z - end.Z, 2)), number, step));
            }
        }
        List<FurrowPoint[]> furrows = [];
        foreach (var (_, number, step) in starts.Where(start => start.Away < Reach).OrderBy(start => start.Away).Take(Most))
        {
            // The water goes on as it came. When it comes from the side of the rows, it takes the longer way.
            var same = (end.WayX * along.X) + (end.WayZ * along.Z);
            var way = Math.Abs(same) > 0.4 ? Math.Sign(same) : Run(number, step, 1) >= Run(number, step, -1) ? 1 : -1;
            var length = Math.Min(Run(number, step, way), Lengths[furrows.Count]);
            if (length >= Shortest && Line(end, [Place(number, step), .. Enumerable.Range(2, (int)(length / Step) - 1).Select(i => Place(number, step + (way * i * Step)))]) is var line && line.All(IsFree))
            {
                furrows.Add(line);
            }
        }
        return furrows;
    }

    // A soft curve from the canal into the row, and then the row.
    private static FurrowPoint[] Line(ChannelEnd end, List<(double X, double Z)> row)
    {
        const int pieces = 6;
        var (bend, first) = (row[0], row[1]);
        (double X, double Z)[] places =
        [
            .. Enumerable.Range(0, pieces).Select(i => i / (double)pieces).Select(t => (
                (end.X * (1 - t) * (1 - t)) + (bend.X * 2 * t * (1 - t)) + (first.X * t * t),
                (end.Z * (1 - t) * (1 - t)) + (bend.Z * 2 * t * (1 - t)) + (first.Z * t * t))),
            .. row.Skip(1),
        ];
        var along = new double[places.Length];
        for (var i = 1; i < places.Length; i++)
        {
            along[i] = along[i - 1] + Math.Sqrt(Math.Pow(places[i].X - places[i - 1].X, 2) + Math.Pow(places[i].Z - places[i - 1].Z, 2));
        }
        return [.. places.Select((place, i) => new FurrowPoint(place.X, place.Z, along[i], along[^1] - along[i]))];
    }
}
