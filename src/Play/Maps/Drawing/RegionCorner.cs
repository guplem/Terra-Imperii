using System.Numerics;
using Terra.Play.Setup;

namespace Terra.Play.Maps.Drawing;

/// <summary>
/// Finds the corner of a large map where the small one hides nothing. It lies over the border there, so it needs only a
/// narrow strip of open sea. Places go from 0 to 1 on the whole sheet.
/// </summary>
internal static class RegionCorner
{
    // It hangs over the edge of the sheet, but no farther than the room around the map on the page.
    private const double Outside = 0.026;

    private const int Steps = 48;

    // What a covered thing costs. A river, a stone, a city or a sign of the sea is worse than a corner full of land.
    private const double Covered = 10;

    public static Box Of(LandChart chart, MapRoom room, IReadOnlyList<Box> signs, double wide, double high)
    {
        double Cost(Box box) => Land(chart, box)
            + (room.In(box.Left, box.Top, box.Right, box.Bottom).Kept is var kept and > 0 ? Covered * (1 + kept) : 0)
            + (Covered * signs.Count(box.Meets));
        return new[] { (0, 1), (0, 0), (1, 1), (1, 0) }
            .Select(corner => (Left: corner.Item1 == 0 ? -Outside : 1 + Outside - wide, Top: corner.Item2 == 0 ? -Outside : 1 + Outside - high))
            .Select(at => new Box(at.Left, at.Top, at.Left + wide, at.Top + high))
            .MinBy(Cost);
    }

    // The share of the box with land below it.
    private static double Land(LandChart chart, Box box)
    {
        var frame = new MapFrame(1, false);
        return Enumerable.Range(0, Steps * Steps).Average(at =>
        {
            var place = frame.Under(new((float)double.Lerp(box.Left, box.Right, (at % Steps + 0.5) / Steps), (float)double.Lerp(box.Top, box.Bottom, ((at / Steps) + 0.5) / Steps)));
            return place == Vector2.Clamp(place, Vector2.Zero, Vector2.One) && Fields.At(chart.Dry, place) >= 0.5f ? 1 : 0;
        });
    }
}
