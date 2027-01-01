using System.Numerics;
using Terra.Play.Setup;

namespace Terra.Play.Maps.Drawing;

/// <summary>Trees, grass and stones. A size is the pixels of one unit of the sign.</summary>
internal static class PlantForms
{
    private const float Solid = 0.97f;

    /// <summary>A broadleaf tree with a round crown.</summary>
    public static void Tree(MapHand hand, Vector2 foot, float size, float seed)
    {
        const int points = 30;
        var (sheet, look, isSmall) = (hand.Sheet, hand.Look, hand.Frame.IsSmall);
        var (middle, radius) = (foot - new Vector2(0, 10.5f * size), 6.6f * size);
        Trunk(hand, foot, 6 * size);
        List<Vector2> crown = [];
        for (var i = 0; i <= points; i++)
        {
            var turn = i * MathF.Tau / points;
            var bump = 1 + (0.13f * MathF.Abs(MathF.Sin((turn * 2.5f) + (seed * 6)))) + (0.05f * SoftNoise.At(i * 0.8f, seed * 77, 81));
            crown.Add(middle + (new Vector2(MathF.Cos(turn) * 1.08f, MathF.Sin(turn) * 0.92f) * radius * bump));
        }
        sheet.Fill(crown, pixel =>
        {
            var dark = (((pixel.X - middle.X) * 0.75f) + pixel.Y - middle.Y) / radius;
            return (Vector3.Lerp(look.Leaf, look.LeafShade, Math.Clamp((dark * 1.6f) + 0.05f, 0, 1) * 0.8f), Solid);
        });
        sheet.Ink(crown, isSmall ? 1.05f : 1.25f, look.Ink, 0.9f, 0.15f, 0);
        if (!isSmall)
        {
            sheet.Ink(Lines.Soft(middle + (new Vector2(-3, -1) * size), middle + (new Vector2(-0.8f, -3) * size), middle + (new Vector2(1.6f, -1.4f) * size)), 0.8f, look.Ink, 0.5f, 0.1f, 0.4f);
        }
    }

    /// <summary>The sign for the pines: a tall dark tree, as around each city of the Mediterranean.</summary>
    public static void Cypress(MapHand hand, Vector2 foot, float size, float seed)
    {
        var (look, isSmall, wide) = (hand.Look, hand.Frame.IsSmall, 4.1f * size);
        Trunk(hand, foot, 4 * size);
        Vector2 At(float x, float y) => foot + new Vector2(x * wide, (-3 - (19 * y)) * size);
        var crown = Lines.Soft(At(0, 0), At(-0.95f, 0.16f), At(-0.8f, 0.45f), At(-0.25f, 0.8f), At((seed - 0.5f) * 0.24f, 0.94f), At(0.3f, 0.78f), At(0.85f, 0.42f), At(0.9f, 0.14f), At(0, 0));
        hand.Sheet.Fill(crown, pixel => (Vector3.Lerp(look.Needle, look.LeafShade, Math.Clamp(((pixel.X - foot.X) / wide) + 0.4f, 0, 1) * 0.8f), Solid));
        hand.Sheet.Ink(crown, isSmall ? 1.05f : 1.25f, look.Ink, 0.9f, 0.15f, 0);
        if (!isSmall)
        {
            hand.Sheet.Ink([At(0.15f, 0.62f), At(0.25f, 0.2f)], 0.8f, look.Ink, 0.5f, 0.2f, 0.4f);
        }
    }

    public static void Grass(MapHand hand, Vector2 foot, bool isGreen)
    {
        var color = isGreen ? Vector3.Lerp(hand.Look.Ink, hand.Look.LeafShade, 0.6f) : Vector3.Lerp(hand.Look.Shade, hand.Look.Slope, 0.3f);
        for (var blade = -1; blade <= 1; blade++)
        {
            var tip = new Vector2(blade * 4.2f, -6.5f + (MathF.Abs(blade) * 2));
            hand.Sheet.Ink([foot + (new Vector2(blade * 2.4f, 0) * hand.Frame.Unit), foot + (tip * hand.Frame.Unit)], 1.1f, color, 0.8f, 0.2f, 0.5f);
        }
    }

    /// <summary>The room of the sign of a material on a large map around its middle, with its ink, in units.</summary>
    public static Box SizeOf(Material material) => material == Material.Clay ? new(-31, -12, 31, 17) : new(-33, -22, 33, 17);

    /// <summary>The cut stones of a quarry.</summary>
    public static void Stones(MapHand hand, Vector2 middle) => Stones(hand, middle, hand.Look.Rock);

    /// <summary>The same in dark red, for the ore.</summary>
    public static void Ore(MapHand hand, Vector2 middle) => Stones(hand, middle, Vector3.Lerp(hand.Look.Clay, hand.Look.Ink, 0.4f));

    private static void Stones(MapHand hand, Vector2 middle, Vector3 rock)
    {
        var (sheet, look, isSmall) = (hand.Sheet, hand.Look, hand.Frame.IsSmall);
        var size = hand.Frame.Sign * (isSmall ? 0.8f : 1.35f);
        ReadOnlySpan<Vector3> stones = [new(-13, -3, 9), new(9, -6, 10.5f), new(-2, 3, 8), new(16, 5, 7), new(-17, 8, 6)];
        foreach (var stone in stones)
        {
            Vector2 At(float x, float y) => middle + ((new Vector2(stone.X, stone.Y) + (new Vector2(x + (SoftNoise.At(stone.X * 7.1f, x * 3, 91) * 0.12f), y) * stone.Z)) * size);
            Vector2[] form = [At(-1, 0.5f), At(-0.85f, -0.25f), At(-0.3f, -0.85f), At(0.45f, -0.8f), At(0.95f, -0.1f), At(0.85f, 0.55f)];
            sheet.Fill(form, rock, Solid);
            sheet.Fill([At(0.05f, -0.1f), form[3], form[4], form[5], At(0.1f, 0.55f)], Vector3.Lerp(rock, look.Ink, 0.42f), 0.85f);
            sheet.Ink(Lines.Closed(form), isSmall ? 1.2f : 1.85f, look.Ink, 0.95f, 0.25f, 0);
            if (!isSmall)
            {
                sheet.Ink([form[1], At(0.05f, -0.1f), form[3]], 1.1f, look.Ink, 0.8f, 0.2f);
                sheet.Ink([At(0.05f, -0.1f), At(0.1f, 0.55f)], 1.1f, look.Ink, 0.8f, 0.2f);
            }
        }
    }

    /// <summary>The red heaps of a clay pit, with the marks of the spade.</summary>
    public static void Clay(MapHand hand, Vector2 middle)
    {
        var (sheet, look, isSmall) = (hand.Sheet, hand.Look, hand.Frame.IsSmall);
        var size = hand.Frame.Sign * (isSmall ? 0.8f : 1.35f);
        ReadOnlySpan<Vector3> heaps = [new(-9, -2, 11), new(10, 0, 9.5f), new(-1, 8, 8)];
        foreach (var heap in heaps)
        {
            Vector2 At(float x, float y) => middle + ((new Vector2(heap.X, heap.Y) + (new Vector2(x + (SoftNoise.At(heap.X * 5.3f, x * 3, 47) * 0.1f), y) * heap.Z)) * size);
            Vector2[] form = [At(-1.1f, 0.4f), At(-0.75f, -0.1f), At(-0.25f, -0.5f), At(0.35f, -0.45f), At(0.8f, 0), At(1.1f, 0.4f)];
            sheet.Fill(form, look.Clay, Solid);
            sheet.Fill([At(0.2f, 0.4f), At(0.1f, -0.1f), form[3], form[4], form[5]], Vector3.Lerp(look.Clay, look.Ink, 0.35f), 0.85f);
            sheet.Ink(Lines.Closed(form), isSmall ? 1.2f : 1.7f, look.Ink, 0.95f, 0.25f, 0);
            if (!isSmall)
            {
                sheet.Ink([At(-0.55f, 0.15f), At(-0.4f, -0.2f)], 1.1f, look.Ink, 0.7f, 0.2f);
                sheet.Ink([At(-0.2f, 0.2f), At(-0.05f, -0.2f)], 1.1f, look.Ink, 0.7f, 0.2f);
            }
        }
    }

    private static void Trunk(MapHand hand, Vector2 foot, float height) =>
        hand.Sheet.Ink([foot, foot - new Vector2(0, height)], hand.Frame.IsSmall ? 1.5f : 1.7f, hand.Look.Ink, 0.95f, 0.2f, 0);
}
