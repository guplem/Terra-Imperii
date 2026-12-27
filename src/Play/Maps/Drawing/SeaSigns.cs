using System.Numerics;
using Terra.Play.Setup;

namespace Terra.Play.Maps.Drawing;

/// <summary>The ship and the rose of the winds. They stand only in a wide empty sea, so they never hide a coast.</summary>
internal static class SeaSigns
{
    // The units around a sign with no coast.
    private const float Least = 48;
    private const float Full = 92;

    public static void Draw(MapHand hand)
    {
        var (ship, rose) = Find(hand.Chart, hand.Frame);
        if (ship is { } sail)
        {
            Ship(hand, sail.At, sail.Size);
        }
        if (rose is { } winds)
        {
            Rose(hand, winds.At, winds.Radius);
        }
    }

    /// <summary>The room of each sign on the sheet, from 0 to 1.</summary>
    public static IReadOnlyList<Box> Of(LandChart chart)
    {
        var (ship, rose) = Find(chart, new(1000, false));
        Box Around(Vector2 at, float left, float top, float right, float bottom) => new((at.X - left) / 1000, (at.Y - top) / 1000, (at.X + right) / 1000, (at.Y + bottom) / 1000);
        return
        [
            .. ship is { } sail ? [Around(sail.At, 66 * sail.Size, 84 * sail.Size, 67 * sail.Size, 34 * sail.Size)] : (Box[])[],
            .. rose is { } winds ? [Around(winds.At, winds.Radius, winds.Radius, winds.Radius, winds.Radius)] : (Box[])[],
        ];
    }

    // A small sea has only the rose.
    private static ((Vector2 At, float Size)? Ship, (Vector2 At, float Radius)? Rose) Find(LandChart chart, MapFrame frame)
    {
        var widest = Widest(chart, frame, null);
        if (widest.Room < Least)
        {
            return (null, null);
        }
        var next = Widest(chart, frame, widest);
        return next.Room < Least
            ? (null, (widest.At, MathF.Min(widest.Room * 0.72f, 58)))
            : ((widest.At, MathF.Min(1, widest.Room / Full) * 0.92f), (next.At, MathF.Min(next.Room * 0.74f, 62)));
    }

    // The place with the most units of open sea around it.
    private static (Vector2 At, float Room) Widest(LandChart chart, MapFrame frame, (Vector2 At, float Room)? taken)
    {
        const int step = 3;
        var best = (At: Vector2.Zero, Room: 0f);
        for (var row = 0; row < Fields.Side; row += step)
        {
            for (var column = 0; column < Fields.Side; column += step)
            {
                var place = Fields.PlaceOf(column, row);
                var (at, edge) = (frame.On(place), Vector2.Min(place, Vector2.One - place) * (frame.End - frame.Start));
                var room = MathF.Min(chart.Offshore[(row * Fields.Side) + column] * frame.Cell, MathF.Min(edge.X, edge.Y)) / frame.Unit;
                room = MathF.Min(room, taken is { } other ? (Vector2.Distance(at, other.At) / frame.Unit) - MathF.Min(other.Room, Full) : room);
                best = room > best.Room ? (at, room) : best;
            }
        }
        return best;
    }

    private static void Rose(MapHand hand, Vector2 middle, float radius)
    {
        var (sheet, look) = (hand.Sheet, hand.Look);
        radius *= hand.Frame.Unit;
        sheet.Fill(Lines.Circle(middle, radius * 0.78f, 60), look.Paper, 0.55f);
        sheet.Ink(Lines.Circle(middle, radius * 0.78f, 60), 1.5f, look.Ink, 0.9f, 0.3f, 0);
        sheet.Ink(Lines.Circle(middle, radius * 0.7f, 60), 0.9f, look.Ink, 0.8f, 0.3f, 0);
        void Wind(float turn, float length, float wide, Vector3 color)
        {
            Vector2 At(float more, float away) => middle + (new Vector2(MathF.Sin(turn + more), -MathF.Cos(turn + more)) * away * radius);
            var (tip, left, right) = (At(0, length), At(-wide, length * 0.27f), At(wide, length * 0.27f));
            sheet.Fill([middle, left, tip], look.Paper);
            sheet.Fill([middle, right, tip], color);
            sheet.Ink([middle, left, tip, right, middle], 1.15f, look.Ink, 0.95f, 0.12f, 0);
            sheet.Ink([middle, tip], 0.9f, look.Ink, 0.9f, 0.1f, 0);
        }
        for (var i = 0; i < 4; i++)
        {
            Wind((i + 0.5f) * MathF.PI / 2, 0.72f, 0.43f, look.OtherWinds);
        }
        for (var i = 0; i < 4; i++)
        {
            Wind(i * MathF.PI / 2, 1, 0.51f, look.Red);
        }
        sheet.Fill(Lines.Circle(middle, radius * 0.09f, 20), look.Paper);
        sheet.Ink(Lines.Circle(middle, radius * 0.09f, 20), 1.2f, look.Ink, 1, 0.1f, 0);
    }

    private static void Ship(MapHand hand, Vector2 middle, float size)
    {
        var (sheet, look) = (hand.Sheet, hand.Look);
        Vector2 At(float x, float y) => middle + (new Vector2(x, y) * size * hand.Frame.Unit);
        sheet.Fill(Lines.Soft(At(-64, 17), At(0, 20), At(64, 16), At(40, 28), At(0, 31), At(-44, 27), At(-64, 17)), look.SeaFar, 0.5f);
        for (var i = 0; i < 9; i++)
        {
            sheet.Ink([At(-34 + (i * 8.5f), 7), At(-41 + (i * 8.5f), 26)], 1.5f, look.Ink, 0.9f, 0.2f, 0);
        }
        List<Vector2> hull =
        [
            .. Lines.Soft(At(-62, -8), At(-52, 4), At(-36, 12), At(0, 16), At(34, 12), At(52, 2), At(60, -16), At(66, -30), At(58, -34)),
            .. Lines.Soft(At(58, -34), At(54, -26), At(50, -12), At(38, -3), At(0, 1), At(-34, -2), At(-50, -8), At(-62, -8)),
        ];
        sheet.Fill(hull, look.Slope, 0.97f);
        sheet.Fill(Lines.Soft(At(-46, 5), At(0, 9), At(48, 3), At(34, 12), At(0, 16), At(-36, 12), At(-46, 5)), look.Shade, 0.7f);
        sheet.Ink(hull, 2, look.Ink, 0.95f, 0.25f, 0);
        sheet.Ink(Lines.Soft(At(-50, 0), At(-30, 5), At(0, 8), At(34, 4), At(52, -6)), 1.2f, look.Ink, 0.8f, 0.2f, 0.1f);

        // The eye that finds the way.
        sheet.Fill(Lines.Circle(At(-46, -1), 2.6f * size * hand.Frame.Unit, 12), look.Paper);
        sheet.Fill(Lines.Circle(At(-46, -1), 1.2f * size * hand.Frame.Unit, 10), look.Ink);

        sheet.Ink([At(2, 0), At(1, -74)], 2.6f, look.Ink, 0.95f, 0.2f, 0);
        List<Vector2> sail =
        [
            .. Lines.Soft(At(-33, -65), At(-10, -68), At(12, -68), At(35, -64)),
            .. Lines.Soft(At(35, -64), At(29, -42), At(33, -20)),
            .. Lines.Soft(At(33, -20), At(12, -14), At(-10, -14), At(-31, -19)),
            .. Lines.Soft(At(-31, -19), At(-38, -42), At(-33, -65)),
        ];
        var (start, stripe) = (At(-36, 0).X, 11.8f * size * hand.Frame.Unit);
        sheet.Fill(sail, pixel => ((int)MathF.Floor((pixel.X - start) / stripe) % 2 == 0 ? look.Paper * 1.03f : look.Red, 0.96f));
        sheet.Fill(sail, pixel => (look.Shade, Math.Clamp((pixel.X - middle.X) / (stripe * 3.4f), 0, 1) * 0.35f));
        sheet.Ink(sail, 1.8f, look.Ink, 0.95f, 0.25f, 0);
        sheet.Ink([At(-37, -66), At(39, -65)], 2.6f, look.Ink, 0.95f, 0.2f, 0.05f);
        sheet.Ink([At(1, -74), At(-58, -10)], 0.9f, look.Ink, 0.7f, 0.1f, 0);
        sheet.Ink([At(1, -74), At(58, -32)], 0.9f, look.Ink, 0.7f, 0.1f, 0);
        sheet.Fill([At(1, -82), At(-17, -79), At(1, -75)], look.Red);
        sheet.Ink([At(1, -74), At(1, -83), At(-17, -79), At(1, -75)], 1.2f, look.Ink, 0.9f, 0.1f, 0);
        for (var i = 0; i < 4; i++)
        {
            var (x, y) = (-66 + (i * 34), 27 + (i % 2 * 4));
            sheet.Ink(Lines.Soft(At(x, y), At(x + 9, y - 4), At(x + 18, y), At(x + 27, y - 4)), 1.4f, look.Water, 0.85f, 0.2f, 0.3f);
        }
    }
}
