namespace Terra.Play.Panels;

/// <param name="X">The left side of the plate, from the left side of the bar.</param>
/// <param name="Row">0, or 1 for the second row.</param>
public readonly record struct BarPlace(float X, int Row);

public sealed record BarPlaces(IReadOnlyList<BarPlace> Left, BarPlace Middle, IReadOnlyList<BarPlace> Right);

/// <summary>
/// The three zones of the bar at the top: what we have at the left edge, the time in the middle, and who at the right edge.
/// Each zone grows away from its edge, so a wider plate moves nothing in another zone while there is room.
/// </summary>
public static class BarZones
{
    /// <summary>The width that one row needs.</summary>
    /// <param name="left">The widths of the plates of the left zone.</param>
    /// <param name="gap">The room between two plates of one zone.</param>
    /// <param name="between">The room between two zones.</param>
    public static float OneRow(IReadOnlyList<float> left, float middle, IReadOnlyList<float> right, float gap, float between) =>
        FirstRow(left, middle, gap, between) + between + Wide(right, gap);

    /// <summary>The width that the first row needs when the right zone is in the second one.</summary>
    public static float FirstRow(IReadOnlyList<float> left, float middle, float gap, float between) => Wide(left, gap) + between + middle;

    public static BarPlaces Of(float room, IReadOnlyList<float> left, float middle, IReadOnlyList<float> right, float gap, float between)
    {
        var (start, end) = (Wide(left, gap), room - Wide(right, gap));

        // A hair of room for the rounding of a scaled bar.
        var isOneRow = OneRow(left, middle, right, gap, between) <= room + 0.5f;
        var isTimeUp = isOneRow || FirstRow(left, middle, gap, between) <= room + 0.5f;

        // The time stands in the middle of the screen, and moves only as far as the zones beside it make it.
        var least = isTimeUp ? start + between : 0;
        var most = isOneRow ? end - between - middle : isTimeUp ? room - middle : end - between - middle;
        var time = Math.Max(0, Math.Max(least, Math.Min((room - middle) / 2, most)));
        return new(Row(left, 0, gap, 0), new(time, isTimeUp ? 0 : 1), Row(right, end, gap, isOneRow ? 0 : 1));
    }

    private static float Wide(IReadOnlyList<float> plates, float gap) => plates.Sum() + (Math.Max(0, plates.Count - 1) * gap);

    private static BarPlace[] Row(IReadOnlyList<float> plates, float from, float gap, int row)
    {
        var places = new BarPlace[plates.Count];
        for (var i = 0; i < plates.Count; i++)
        {
            places[i] = new(from, row);
            from += plates[i] + gap;
        }
        return places;
    }
}
