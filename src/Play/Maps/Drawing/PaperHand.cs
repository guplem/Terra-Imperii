using System.Numerics;

namespace Terra.Play.Maps.Drawing;

/// <summary>The papyrus: its fibers, the thin paint on it and its worn edge.</summary>
internal static class PaperHand
{
    private static readonly Vector3 _shadow = MapLook.Color("3a2614");

    // The paper and the paint are most of the work, and each row stands alone. Most of the computer stays free for the game.
    private static readonly ParallelOptions _helpers = new() { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 4, 1, 4) };

    public static void Lay(MapHand hand)
    {
        Lay(hand.Sheet, hand.Look, hand.Frame.Unit, hand.Frame.IsSmall ? 0.55f : 1);
    }

    /// <param name="sheet">The sheet that gets its paper.</param>
    /// <param name="look">The style of the map.</param>
    /// <param name="unit">The pixels of one unit.</param>
    /// <param name="strong">How clear the fibers are, from 0 to 1.</param>
    public static void Lay(Sheet sheet, MapLook look, float unit, float strong)
    {
        Parallel.For(0, sheet.Side, _helpers, row =>
        {
            for (var column = 0; column < sheet.Side; column++)
            {
                var at = (row * sheet.Side) + column;
                sheet.Grain[at] = 1 - (Dark(look.Ground, column / unit, row / unit) * strong);
                sheet.Lay(at, look.Paper, 1);
            }
        });
    }

    private static float Dark(MapGround ground, float x, float y)
    {
        var stain = MathF.Max(0, SoftNoise.Rich((x / 260) + 3, y / 260, 45) - 0.12f) * 0.16f;
        return stain + (ground.Fibers > 0 ? Fibers(x, y) * ground.Fibers : 0) + (ground.Skin > 0 ? Skin(x, y) * ground.Skin : 0);
    }

    // Soft clouds, fine grains, and the small holes of the hair.
    private static float Skin(float x, float y) =>
        (MathF.Max(0, SoftNoise.At(x / 3.3f, y / 3.3f, 44) - 0.8f) * 0.3f)
        - (SoftNoise.Rich(x / 120, y / 120, 41) * 0.05f) - ((SoftNoise.At(x / 2.3f, y / 2.3f, 42) + SoftNoise.At(x / 6, y / 7, 43)) * 0.018f);

    // Two layers of strips of the plant: one lies, and one stands. The strips and their fibers bend a little.
    private static float Fibers(float x, float y)
    {
        const float strip = 27;
        var down = y + (SoftNoise.At(x / 210, y / 300, 3) * 9) + (SoftNoise.At(x / 60, y / 90, 4) * 2);
        var across = x + (SoftNoise.At(x / 300, y / 190, 5) * 9);
        var lying = (SoftNoise.At(x / 160, down / 3.1f, 31) + SoftNoise.At(x / 75, down / 1.5f, 32)) * 0.017f;
        var standing = (SoftNoise.At(across / 3.4f, y / 170, 33) + SoftNoise.At(across / 1.7f, y / 80, 34)) * 0.009f;
        var strips = ((SoftNoise.Dot((int)MathF.Floor(down / strip), 0, 35) - 0.5f) * 0.04f) + ((SoftNoise.Dot((int)MathF.Floor(across / 31), 0, 36) - 0.5f) * 0.016f);
        var fibers = MathF.Max(0, SoftNoise.At(x / 110, down / 2.2f, 37) - 0.62f) + MathF.Max(0, SoftNoise.At(across / 2.2f, y / 120, 38) - 0.68f);
        var isSeam = (down / strip) - MathF.Floor(down / strip) < 0.05f;
        var seam = isSeam ? 0.025f * MathF.Max(0, SoftNoise.At(x / 140, down / strip, 39) + 0.4f) : 0;
        return lying + standing + strips + (fibers * 0.3f) + seam;
    }

    /// <summary>The thin colors under the lines: the sea, the plain and the high land.</summary>
    public static void Wash(MapHand hand)
    {
        var sheet = hand.Sheet;
        Parallel.For(sheet.From, sheet.To, _helpers, y =>
        {
            for (var x = sheet.From; x < sheet.To; x++)
            {
                var (pixel, at) = (new Vector2(x + 0.5f, y + 0.5f), (y * sheet.Side) + x);
                var cloud = SoftNoise.Rich(x / hand.Frame.Unit / 70, y / hand.Frame.Unit / 70, 51);
                if (hand.At(hand.Chart.Dry, pixel) < 0.5f)
                {
                    Sea(hand, pixel, at, cloud);
                }
                else
                {
                    Ground(hand, pixel, at, cloud);
                }
            }
        });
    }

    private static void Sea(MapHand hand, Vector2 pixel, int at, float cloud)
    {
        var far = Math.Clamp((hand.Away(hand.Chart.Offshore, pixel) / 120) + (cloud * 0.12f), 0, 1);
        if (hand.Frame.IsSmall)
        {
            hand.Sheet.Lay(at, Vector3.Lerp(hand.Look.SeaNear, hand.Look.SeaOfCard, far), 0.92f);
            return;
        }
        hand.Sheet.Lay(at, Vector3.Lerp(hand.Look.SeaNear, hand.Look.SeaFar, far * far * (3 - (2 * far))), float.Lerp(hand.Look.SeaCover.Near, hand.Look.SeaCover.Far, far) * (1 + (cloud * 0.1f)));
    }

    private static void Ground(MapHand hand, Vector2 pixel, int at, float cloud)
    {
        var (look, chart) = (hand.Look, hand.Chart);
        // A high plain is not a slope.
        var hill = Math.Clamp(((hand.At(chart.Height, pixel) - 9) / 26) + (cloud * 0.25f), 0, 1) * Math.Clamp(hand.At(chart.Rough, pixel) / 2, 0, 1);
        hand.Sheet.Lay(at, look.Slope, hill * 0.55f * look.Paint);

        // The edge of the green strays, as the edge of wet paint does. The paint dries darker there.
        var paper = pixel / hand.Frame.Unit / 48;
        var strayed = hand.Frame.Under(pixel) + (new Vector2(SoftNoise.Rich(paper.X, paper.Y, 52), SoftNoise.Rich(paper.X, paper.Y, 53)) * 0.022f);
        var inside = Fields.At(chart.Fertile, strayed) - 0.44f + (cloud * 0.1f);
        var green = Math.Clamp(inside * 14, 0, 1) * (0.78f + (0.5f * MathF.Exp(-MathF.Max(0, inside) * 22)) + (cloud * 0.12f));
        hand.Sheet.Lay(at, look.Plain, green * (1 - (hill * 0.6f)) * MathF.Min(1, look.Paint * 1.25f));
        hand.Sheet.Lay(at, look.Slope, MathF.Max(0, 1 - (hand.Away(chart.Inland, pixel) / 16)) * 0.5f * look.Paint);
    }

    /// <summary>Tears the edge of a large sheet. A small one only gets a little darker there.</summary>
    public static void Tear(MapHand hand)
    {
        var (sheet, unit) = (hand.Sheet, hand.Frame.Unit);
        var full = sheet.Side / unit;
        for (var at = 0; at < sheet.Side * sheet.Side; at++)
        {
            var (x, y) = (((at % sheet.Side) + 0.5f) / unit, ((at / sheet.Side) + 0.5f) / unit);
            var (across, down) = (MathF.Min(x, full - x), MathF.Min(y, full - y));
            var away = MathF.Min(across, down);
            if (hand.Frame.IsSmall)
            {
                sheet.Wear(at, Vector3.One * (1 - (0.22f * MathF.Exp(-away / 30))));
            }
            else if (away < 70)
            {
                var isFlat = down < across;
                var edge = isFlat ? (y < full / 2 ? 1.5f : 2.5f) : (x < full / 2 ? 3.5f : 4.5f);
                var inside = away - TearAt(isFlat ? x : y, edge * 9, hand.Look.Ground.Fibers);
                sheet.Wear(at, Vector3.One - (new Vector3(0.16f, 0.2f, 0.26f) * MathF.Exp(-MathF.Max(0, inside) / 5)) - (new Vector3(0.07f, 0.09f, 0.13f) * MathF.Exp(-MathF.Max(0, inside) / 26)));
                // The shadow ends before the picture does.
                sheet.Cut(at, Math.Clamp(inside, 0, 1), _shadow, 0.42f * MathF.Exp(MathF.Min(0, inside) / 3.5f) * Math.Clamp(away / 3, 0, 1));
            }
        }
    }

    // How deep the edge is worn, with some lost fibers.
    private static float TearAt(float along, float edge, float fibers) =>
        11 + (SoftNoise.Rich(along / 58, edge, 101) * 8) + (SoftNoise.At(along / 13, edge, 103) * 1.6f)
        + (MathF.Max(0, SoftNoise.At(along / 4.2f, edge, 102) - 0.25f) * 5 * fibers * MathF.Max(0, 0.4f + SoftNoise.At(along / 40, edge, 104)));
}
