using System.Numerics;
using Terra.Play.Setup;

namespace Terra.Play.Maps.Drawing;

/// <summary>A corner of a large map. When two are as good, the first one wins.</summary>
public enum Corner : byte
{
    BottomLeft,
    TopLeft,
    BottomRight,
    TopRight,
}

/// <summary>
/// Finds the corner of a large map where the small one hides nothing. It lies over the border there, so it needs only a
/// narrow strip of open sea. Places go from 0 to 1 on the whole sheet.
/// </summary>
public static class RegionCorner
{
    // It hangs over the edge of the sheet, but no farther than the room around the map on the page.
    private const double Outside = 0.026;

    private const int Steps = 48;

    // What a covered thing costs. A river, a stone, a city or a sign of the sea is worse than a corner full of land.
    private const double Covered = 10;

    // The room around the true place of a city, for a mark or a number.
    private const double City = 0.03;

    private const string Resource = "corners.txt";

    private static readonly Lazy<Dictionary<string, Corner>> Corners = new(Read);

    /// <summary>The room of the small map of a real place. Null when nobody looked for its corner yet.</summary>
    public static Box? Known(string place) => Region.Of(place) is { } region && Corners.Value.TryGetValue(place, out var corner) ? RoomIn(corner, region) : null;

    /// <summary>The line of a real place in the file of the corners. `bun run maps` writes it, because the page cannot wait for the land.</summary>
    public static string LineOf(string place, LandDrawing drawing) =>
        Region.Of(place) is { } region ? $"{place} {Enum.GetValues<Corner>().First(corner => RoomIn(corner, region) == drawing.FindRegionPlace())}\n" : "";

    internal static Box Of(LandChart chart, IReadOnlyList<Box> signs, double wide, double high)
    {
        var (frame, room) = (new MapFrame(1, false), new MapRoom(chart, []));
        Box[] taken = [.. signs, .. chart.Cities.Select(frame.On).Select(at => new Box(at.X - City, at.Y - City, at.X + City, at.Y + City))];
        double Cost(Box box) => Land(chart, frame, box)
            + (room.In(box.Left, box.Top, box.Right, box.Bottom).Kept is var kept and > 0 ? Covered * (1 + kept) : 0)
            + (Covered * taken.Count(box.Meets));
        return Enum.GetValues<Corner>().Select(corner => RoomIn(corner, wide, high)).MinBy(Cost);
    }

    private static Box RoomIn(Corner corner, Region region) => RoomIn(corner, RegionDrawing.Share, RegionDrawing.Share * RegionDrawing.HighOf(region));

    private static Box RoomIn(Corner corner, double wide, double high)
    {
        var left = corner is Corner.BottomLeft or Corner.TopLeft ? -Outside : 1 + Outside - wide;
        var top = corner is Corner.TopLeft or Corner.TopRight ? -Outside : 1 + Outside - high;
        return new(left, top, left + wide, top + high);
    }

    // The share of the box with land below it.
    private static double Land(LandChart chart, MapFrame frame, Box box) => Enumerable.Range(0, Steps * Steps).Average(at =>
    {
        var place = frame.Under(new((float)double.Lerp(box.Left, box.Right, ((at % Steps) + 0.5) / Steps), (float)double.Lerp(box.Top, box.Bottom, ((at / Steps) + 0.5) / Steps)));
        return place == Vector2.Clamp(place, Vector2.Zero, Vector2.One) && Fields.At(chart.Dry, place) >= 0.5f ? 1 : 0;
    });

    private static Dictionary<string, Corner> Read()
    {
        using var file = typeof(RegionCorner).Assembly.GetManifestResourceStream(Resource);
        if (file is null)
        {
            return [];
        }
        using var reader = new StreamReader(file);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split(' ')).ToDictionary(words => words[0], words => Enum.Parse<Corner>(words[1]));
    }
}
