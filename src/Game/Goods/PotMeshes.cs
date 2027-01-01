using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>What the potter makes, from code: round, with a wide neck and a dark line that a hand painted.</summary>
internal static class PotMeshes
{
    private static readonly Color Clay = new("bd6a45");
    private static readonly Color Paint = new("5b3326");
    private static readonly Color Dark = new("3b231b");
    private static readonly Color Soot = new("4a3a33");
    private static readonly Color Ash = new("8a8178");
    private static readonly Color Broth = new("a8743a");
    private static readonly Color Carrot = new("d9843b");
    private static readonly Color Leaf = new("7f9a4a");

    public static void Pot(Sculpt sculpt) => Turned(sculpt, 1, 10);

    /// <summary>For a small button: the same pot, large and round, with a lid.</summary>
    public static void Sign(Sculpt sculpt)
    {
        Turned(sculpt, 2.2f, 20);
        sculpt.Tube(new(0, 0.9f, 0), new(0, 0.97f, 0), 0.31f, 0.2f, 20, Clay.Darkened(0.1f), Clay.Lightened(0.15f));
        sculpt.Tube(new(0, 0.97f, 0), new(0, 1.07f, 0), 0.06f, 0.09f, 12, Clay, Clay.Lightened(0.2f));
        GoodMeshes.Disc(sculpt, new(0, 1.07f, 0), Vector3.Up, 0.09f, 12, Clay.Lightened(0.2f), Clay.Lightened(0.1f));
        GoodMeshes.Disc(sculpt, new(0, 0.97f, 0), Vector3.Up, 0.2f, 20, Clay, Clay.Lightened(0.15f));
    }

    /// <summary>Over the flames, on three stones, black from the smoke, with the stew in it.</summary>
    public static void Cooking(Sculpt sculpt)
    {
        for (var i = 0; i < 3; i++)
        {
            var side = new Vector3(Mathf.Cos(i * Mathf.Tau / 3), 0, Mathf.Sin(i * Mathf.Tau / 3)) * 0.19f;
            sculpt.Tube(side, side + (Vector3.Up * 0.2f), 0.06f, 0.045f, 6, Ash.Darkened(0.2f), Ash);
        }
        Belly(sculpt, [(0.18f, 0.08f), (0.22f, 0.17f), (0.31f, 0.22f), (0.39f, 0.2f), (0.43f, 0.16f), (0.47f, 0.185f)], 12, Soot, 0.44f);
    }

    /// <summary>For a small button: a bowl with the meal.</summary>
    public static void Stew(Sculpt sculpt)
    {
        Belly(sculpt, [(0, 0.16f), (0.05f, 0.17f), (0.12f, 0.33f), (0.24f, 0.45f), (0.34f, 0.5f)], 20, Clay, 0.3f);
        foreach (var (x, z, color) in ((float, float, Color)[])[(-0.15f, 0.05f, Carrot), (0.12f, 0.16f, Leaf), (0.1f, -0.15f, Carrot), (-0.1f, -0.2f, Leaf), (0.27f, 0, Carrot)])
        {
            sculpt.Tube(new(x, 0.29f, z), new(x, 0.34f, z), 0.07f, 0.055f, 8, color.Darkened(0.1f), color);
            GoodMeshes.Disc(sculpt, new(x, 0.34f, z), Vector3.Up, 0.055f, 8, color.Lightened(0.1f), color);
        }
    }

    private static void Belly(Sculpt sculpt, (float High, float Wide)[] rings, int sides, Color color, float full)
    {
        for (var i = 1; i < rings.Length; i++)
        {
            sculpt.Tube(new(0, rings[i - 1].High, 0), new(0, rings[i].High, 0), rings[i - 1].Wide, rings[i].Wide, sides, color.Darkened(0.1f), color.Lightened(0.06f));
        }
        GoodMeshes.Disc(sculpt, new(0, full, 0), Vector3.Up, rings[^1].Wide * 0.93f, sides, Broth, Broth.Darkened(0.2f));
    }

    private static void Turned(Sculpt sculpt, float size, int sides)
    {
        (float High, float Wide)[] rings = [(0, 0.09f), (0.07f, 0.15f), (0.17f, 0.19f), (0.21f, 0.192f), (0.29f, 0.165f), (0.35f, 0.115f), (0.4f, 0.14f)];
        for (var i = 1; i < rings.Length; i++)
        {
            var color = i == 3 ? Paint : Clay;
            sculpt.Tube(new(0, rings[i - 1].High * size, 0), new(0, rings[i].High * size, 0), rings[i - 1].Wide * size, rings[i].Wide * size, sides, color.Darkened(0.1f), color.Lightened(0.06f));
        }
        GoodMeshes.Disc(sculpt, new(0, 0.37f * size, 0), Vector3.Up, 0.12f * size, sides, Dark, Clay.Darkened(0.3f));
    }
}
