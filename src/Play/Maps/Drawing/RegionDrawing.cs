using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>A small map: rows of red, green, blue and cover bytes from the north-west corner.</summary>
public sealed record RegionPicture(int Wide, int High, byte[] Pixels);

/// <summary>
/// Draws the small map in the corner of a large one: a whole region of the Earth, and a red mark on the land. It has the pen
/// and the paint of the large map, and nothing more, because it only answers "where is this?".
/// </summary>
public static class RegionDrawing
{
    // All lengths are in the units of the large map, which has 1000 of them on each side.
    private const float Units = 1000 * (float)Share;
    private const float Rim = 21;
    private const float Band = 10;

    // A real place has only about 9 units, so the mark is larger. Its middle is the true one.
    private const float MarkSide = 11;

    private static readonly Vector3 _shadow = MapLook.Color("3a2614");

    /// <summary>The width of the small map, as a share of the large one.</summary>
    public const double Share = 0.37;

    /// <summary>The height of the small map, as a share of its width.</summary>
    public static double HighOf(Region region) => (InsideHigh(region) + (2 * Rim)) / Units;

    /// <summary>Where a place of the Earth is on the small map, from 0 to 1.</summary>
    public static Vector2 On(Region region, double longitude, double latitude)
    {
        var inside = new Vector2(Units - (2 * Rim), (float)InsideHigh(region));
        var share = new Vector2((float)((longitude - region.West) / (region.East - region.West)), (float)((region.North - latitude) / (region.North - region.South)));
        return (new Vector2(Rim) + (share * inside)) / new Vector2(Units, inside.Y + (2 * Rim));
    }

    /// <summary>The small map of a real place, or null for a land that is not on the Earth.</summary>
    public static RegionPicture? Draw(string place, MapStyle style, int wide)
    {
        if (Region.Of(place) is not { } region)
        {
            return null;
        }
        var (look, unit, high) = (MapLook.Of(style), wide / Units, (int)Math.Round(wide * HighOf(region)));
        var size = new Vector2(wide, high);
        var sheet = new Sheet(wide, unit);
        PaperHand.Lay(sheet, look, unit, 1);
        Sea(sheet, look, high);
        List<Vector2> LineOf(Coast coast) => [.. Enumerable.Range(0, coast.At.Count / 2).Select(i => On(region, coast.At[2 * i] / 100.0, coast.At[(2 * i) + 1] / 100.0) * size)];
        (Coast Coast, List<Vector2> Line)[] coasts = [.. region.Coasts.Select(coast => (coast, LineOf(coast)))];

        // The bright water at a coast lies below all land.
        foreach (var (_, line) in coasts)
        {
            sheet.Ink(Lines.Closed([.. line]), 13, look.SeaNear, 0.8f, 0.3f, 0);
        }
        foreach (var (coast, line) in coasts)
        {
            sheet.Fill(line, coast.Kind == "sea" ? look.SeaOfCard : Vector3.Lerp(look.Paper, look.Slope, 0.22f * look.Paint), 1);
            sheet.Ink(Lines.Closed([.. line]), 2, look.Ink, 0.95f, 0.25f, 0);
        }
        var middle = region.MiddleOf(place);
        Mark(sheet, look, On(region, middle.Longitude, middle.Latitude) * size, unit);
        Edge(sheet, look, high, unit);
        return new(wide, high, sheet.Bytes()[..(wide * high * 4)]);
    }

    private static double InsideHigh(Region region)
    {
        // A degree to the east is shorter than one to the north. The middle of the region has the true form.
        var narrow = Math.Cos((region.North + region.South) / 2 * Math.PI / 180);
        return (Units - (2 * Rim)) * (region.North - region.South) / ((region.East - region.West) * narrow);
    }

    private static void Sea(Sheet sheet, MapLook look, int high)
    {
        for (var at = 0; at < sheet.Side * high; at++)
        {
            sheet.Lay(at, look.SeaOfCard, 0.9f);
        }
    }

    // A square, because the large map is one too, and a circle is a city. The paper around it keeps it clear of a coast.
    private static void Mark(Sheet sheet, MapLook look, Vector2 middle, float unit)
    {
        Vector2[] Square(float side) => [.. ((Vector2[])[new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)]).Select(corner => middle + (corner * side * unit / 2))];
        sheet.Fill(Square(MarkSide + 4), look.Paper, 0.95f);
        sheet.Fill(Square(MarkSide), look.Red);
        sheet.Ink(Lines.Closed(Square(MarkSide)), 1.8f, look.Ink, 0.95f, 0.1f, 0);
    }

    // The paper around the map hides what the pen drew too far. Then the edge gets worn, as on the large map.
    private static void Edge(Sheet sheet, MapLook look, int high, float unit)
    {
        var (full, tall) = (sheet.Side / unit, high / unit);
        for (var at = 0; at < sheet.Side * high; at++)
        {
            var (x, y) = (((at % sheet.Side) + 0.5f) / unit, ((at / sheet.Side) + 0.5f) / unit);
            var (across, down) = (MathF.Min(x, full - x), MathF.Min(y, tall - y));
            var away = MathF.Min(across, down);
            if (away < Rim)
            {
                sheet.Lay(at, look.Paper, Math.Clamp((Rim - away) * unit, 0, 1));
            }
        }
        Vector2[] Box(float inside) => [new Vector2(inside, inside) * unit, new Vector2(full - inside, inside) * unit, new Vector2(full - inside, tall - inside) * unit, new Vector2(inside, tall - inside) * unit];
        Border(sheet, look.Border, full, tall, unit);
        sheet.Ink(Lines.Closed(Box(Rim)), 2, look.Ink, 0.95f, 0.2f, 0);
        sheet.Ink(Lines.Closed(Box(Rim - Band)), 1.5f, look.Ink, 0.9f, 0.2f, 0);
        for (var at = 0; at < sheet.Side * high; at++)
        {
            var (x, y) = (((at % sheet.Side) + 0.5f) / unit, ((at / sheet.Side) + 0.5f) / unit);
            var (across, down) = (MathF.Min(x, full - x), MathF.Min(y, tall - y));
            var (away, along) = (MathF.Min(across, down), down < across ? x : y);
            if (away < Rim)
            {
                var edge = down < across ? (y < tall / 2 ? 1.5f : 2.5f) : (x < full / 2 ? 3.5f : 4.5f);
                var inside = away - 5.5f - (SoftNoise.Rich(along / 24, edge * 9, 111) * 2.2f);
                sheet.Wear(at, Vector3.One - (new Vector3(0.18f, 0.22f, 0.28f) * MathF.Exp(-MathF.Max(0, inside) / 3)));
                sheet.Cut(at, Math.Clamp(inside * unit, 0, 1), _shadow, 0.6f * MathF.Exp(MathF.Min(0, inside) / 2.6f) * Math.Clamp(away / 2, 0, 1));
            }
        }
    }

    // The motif of the large map, a little larger for its band, or the pen could not show it.
    private static void Border(Sheet sheet, MapBorder border, float full, float tall, float unit)
    {
        const float start = Rim - Band;
        for (var side = 0; side < 4; side++)
        {
            var (length, turn) = (side % 2 == 0 ? full - (2 * start) : tall - (2 * start), side);
            Vector2 At(float along, float deep) => turn switch
            {
                0 => new Vector2(start + along, start + deep),
                1 => new Vector2(full - start - deep, start + along),
                2 => new Vector2(full - start - along, tall - start - deep),
                _ => new Vector2(start + deep, tall - start - along),
            } * unit;
            sheet.Fill([At(0, 0), At(length - Band, 0), At(length - Band, Band), At(0, Band)], border.Ground, border.Cover);
            var forms = (int)((length - (2 * Band)) / (Band * border.Step * 1.15f));
            var step = (length - (2 * Band)) / forms;
            for (var i = 0; i < forms; i++)
            {
                Vector2[] Placed(Vector2[] form) => [.. form.Select(place => At(Band + ((i + place.X) * step), place.Y * Band))];
                foreach (var fill in border.Fills.Select(Placed))
                {
                    sheet.Fill(fill, border.Drawn, 0.9f);
                }
                foreach (var line in border.Lines.Select(Placed))
                {
                    sheet.Ink(line, border.Pen * 0.62f, border.Drawn, 0.95f, 0, 0);
                }
            }
            sheet.Fill([.. border.Corner.Select(place => At(place.X * Band, place.Y * Band))], border.Drawn, 0.95f);
        }
    }
}
