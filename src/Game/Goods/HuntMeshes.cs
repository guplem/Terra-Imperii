using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>The spears of the hunt and the meat, from code. The spears of the hand are in art/people/bodies/hunting.py.</summary>
internal static class HuntMeshes
{
    /// <summary>A spear on a rack. It is long and thin, so many of them need little room.</summary>
    public static readonly Vector3 Room = new(1.86f, 0.056f, 0.1f);

    private const float High = 0.026f;

    private static readonly Color Pole = new("a67548");
    private static readonly Color Burnt = new("5d3d28");
    private static readonly Color Flint = new("8f887c");
    private static readonly Color Edge = new("c9c3b4");
    private static readonly Color Cord = new("e2cd9a");
    private static readonly Color Meat = new("b0503c");
    private static readonly Color DarkMeat = new("7e3328");
    private static readonly Color Fat = new("f0d9bd");
    private static readonly Color Leaf = new("6f9a3d");

    /// <summary>The fire made its point hard and dark.</summary>
    public static void WoodSpear(Sculpt sculpt)
    {
        Shaft(sculpt, 0.7f, 0.024f);
        sculpt.Tube(new(0.7f, High, 0), new(0.92f, High, 0), 0.022f, 0.003f, 6, Burnt, Pole.Lightened(0.15f));
    }

    /// <summary>A leaf of flint, with a cord around its foot.</summary>
    public static void StoneSpear(Sculpt sculpt)
    {
        Shaft(sculpt, 0.74f);
        sculpt.Tube(new(0.66f, High, 0), new(0.75f, High, 0), 0.024f, 0.024f, 6, Cord, Cord);
        sculpt.Tube(new(0.73f, High, 0), new(0.79f, High, 0), 0.014f, 0.027f, 4, Flint, Edge);
        sculpt.Tube(new(0.79f, High, 0), new(0.92f, High, 0), 0.027f, 0.003f, 4, Edge, Flint);
    }

    /// <summary>On green leaves in a basket, each with its bone.</summary>
    public static void Legs(Sculpt sculpt)
    {
        for (var i = 0; i < 7; i++)
        {
            var way = Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / 7);
            Ball(sculpt, (way * 0.2f) + new Vector3(0, 0.27f, 0), new(0.12f, 0.03f, 0.09f), Leaf.Darkened(0.2f), Leaf.Lightened(0.2f), i);
        }
        for (var i = 0; i < 6; i++)
        {
            var way = Vector3.Right.Rotated(Vector3.Up, (i * Mathf.Tau / 6) + 0.3f);
            Leg(sculpt, (way * 0.11f) + new Vector3(0, 0.325f + (0.02f * (i % 2)), 0), way, 0.085f);
        }
    }

    /// <summary>For a small button: one large leg with a white bone.</summary>
    public static void LegSign(Sculpt sculpt)
    {
        var way = new Vector3(0.72f, 0.69f, 0).Normalized();
        Ball(sculpt, new(-0.13f, 0.34f, 0), new(0.36f, 0.34f, 0.27f), DarkMeat, Meat.Lightened(0.22f), 1);
        sculpt.Tube(new Vector3(-0.05f, 0.42f, 0), new Vector3(-0.05f, 0.42f, 0) + (way * 0.33f), 0.24f, 0.09f, 12, DarkMeat, Meat.Lightened(0.12f));
        var end = new Vector3(-0.05f, 0.42f, 0) + (way * 0.62f);
        sculpt.Tube(new Vector3(-0.05f, 0.42f, 0) + (way * 0.3f), end, 0.055f, 0.055f, 10, Fat.Darkened(0.15f), Fat);
        Ball(sculpt, end + new Vector3(-0.045f, 0.045f, 0), Vector3.One * 0.085f, Fat.Darkened(0.2f), Fat.Lightened(0.3f), 2);
        Ball(sculpt, end + new Vector3(0.05f, -0.04f, 0), Vector3.One * 0.085f, Fat.Darkened(0.2f), Fat.Lightened(0.3f), 3);
    }

    /// <summary>For a small button: a short thick spear of pale wood.</summary>
    public static void WoodSpearSign(Sculpt sculpt) => GoodSigns.OneSpear(sculpt, isStone: false);

    /// <summary>The same with a large head of gray stone.</summary>
    public static void StoneSpearSign(Sculpt sculpt) => GoodSigns.OneSpear(sculpt, isStone: true);

    private static void Shaft(Sculpt sculpt, float end, float thick = 0.019f) =>
        sculpt.Tube(new(-0.92f, High, 0), new(end, High, 0), thick, thick - 0.001f, 6, Pole.Darkened(0.15f), Pole);

    private static void Leg(Sculpt sculpt, Vector3 at, Vector3 way, float size)
    {
        Ball(sculpt, at, new(size * 1.05f, size * 0.85f, size * 1.05f), DarkMeat, Meat.Lightened(0.15f), 4);
        sculpt.Tube(at + (way * size * 0.7f), at + (way * size * 2.1f) + (Vector3.Up * size * 0.4f), 0.021f, 0.024f, 6, Fat.Darkened(0.15f), Fat);
    }

    private static void Ball(Sculpt sculpt, Vector3 at, Vector3 radius, Color dark, Color light, int seed) =>
        sculpt.Lump(at, radius, 1, 0.08f, seed, (_, normal) => (dark.Lerp(light, Mathf.Clamp(0.4f + (normal.Dot(new Vector3(-0.2f, 0.8f, 0.45f)) * 0.7f), 0, 1)), normal, 0));
}
