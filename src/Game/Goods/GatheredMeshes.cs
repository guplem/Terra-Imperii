using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>What people gather by hand, from code: on top of a basket, in a bundle, and for a small button.</summary>
internal static class GatheredMeshes
{
    private static readonly Color Berry = new("b3263f");
    private static readonly Color DarkBerry = new("7f1c45");
    private static readonly Color Leaf = new("5f8f35");
    private static readonly Color LightLeaf = new("a5cb58");
    private static readonly Color Egg = new("f3ead6");
    private static readonly Color Stone = new("a89f8e");
    private static readonly Color LightStone = new("dad1bd");
    private static readonly Color RedClay = new("b0573a");
    private static readonly Color Straw = new("e6c67c");
    private static readonly Color OldStraw = new("a9854a");
    private static readonly Color Rope = new("7d4f2b");
    private static readonly Color Rust = new("8a3b27");
    private static readonly Color Coal = new("221f1d");
    private static readonly Color Ash = new("6b645e");
    private static readonly Color Iron = new("35373d");
    private static readonly Color Honed = new("8b929b");

    /// <summary>Heavy lumps of rust red ore.</summary>
    public static void Ore(Sculpt sculpt) => Heap(11, 0.11f, 4, (at, size, i) =>
        Ball(sculpt, at, new(size * 1.1f, size * 0.85f, size), 0, Rust.Darkened(0.35f), Rust.Lightened(0.18f), 0.3f, i));

    /// <summary>Light black sticks of charred wood, across each other.</summary>
    public static void Charcoal(Sculpt sculpt) => Heap(12, 0.14f, 5, (at, size, i) =>
        Stick(sculpt, at, size, Mathf.Tau * i * 0.38f, 0.032f));

    /// <summary>One dark bar of iron.</summary>
    public static void Bar(Sculpt sculpt) => sculpt.Tube(new(-0.23f, 0.042f, 0), new(0.23f, 0.042f, 0), 0.05f, 0.05f, 4, Iron, Honed);

    public static void OreSign(Sculpt sculpt)
    {
        foreach (var (at, size, seed) in ((Vector3, float, int)[])[(new(-0.25f, 0.2f, 0), 0.29f, 4), (new(0.27f, 0.17f, 0.06f), 0.25f, 7), (new(0.02f, 0.5f, 0), 0.25f, 2)])
        {
            Ball(sculpt, at, new(size, size * 0.85f, size), 0, Rust.Darkened(0.35f), Rust.Lightened(0.25f), 0.3f, seed);
        }
    }

    public static void CharcoalSign(Sculpt sculpt)
    {
        Stick(sculpt, new(0, 0.14f, 0.1f), 0.4f, 0.25f, 0.11f);
        Stick(sculpt, new(0.05f, 0.34f, -0.05f), 0.38f, -0.4f, 0.1f);
        Stick(sculpt, new(-0.04f, 0.52f, 0), 0.32f, 0.7f, 0.09f);
    }

    public static void BarSign(Sculpt sculpt)
    {
        foreach (var at in (Vector3[])[new(0, 0.11f, 0.17f), new(0, 0.11f, -0.17f), new(0, 0.33f, 0)])
        {
            sculpt.Tube(at + new Vector3(-0.42f, 0, 0), at + new Vector3(0.42f, 0, 0), 0.14f, 0.14f, 4, Iron, Honed);
        }
    }

    private static void Stick(Sculpt sculpt, Vector3 at, float half, float turn, float thick)
    {
        var way = Vector3.Right.Rotated(Vector3.Up, turn) * half;
        sculpt.Tube(at - way, at + way, thick, thick * 0.85f, 5, Coal, Ash);
    }

    public static void Berries(Sculpt sculpt) => Heap(24, 0.062f, 0, (at, size, i) =>
        Ball(sculpt, at, Vector3.One * size, 0, i % 3 == 0 ? DarkBerry : Berry, (i % 3 == 0 ? DarkBerry : Berry).Lightened(0.3f), 0));

    public static void Greens(Sculpt sculpt)
    {
        Heap(15, 0.1f, 1, (at, size, i) =>
            Ball(sculpt, at, new(size * 1.2f, size * 0.55f, size * 0.8f), 0, Leaf.Darkened(0.1f), i % 2 == 0 ? LightLeaf : Leaf.Lightened(0.15f), 0.15f, i));
        foreach (var at in (Vector3[])[new(-0.09f, 0.33f, 0.08f), new(0.05f, 0.34f, 0.12f), new(0, 0.345f, -0.01f)])
        {
            Ball(sculpt, at, new(0.05f, 0.048f, 0.062f), 1, Egg.Darkened(0.2f), Egg, 0);
        }
    }

    public static void Stones(Sculpt sculpt) => Heap(13, 0.1f, 2, (at, size, i) =>
        Ball(sculpt, at, new(size * 1.15f, size * 0.8f, size), 0, Stone.Darkened(0.2f), LightStone, 0.22f, i));

    /// <summary>Wet lumps, as the spade cut them.</summary>
    public static void Clay(Sculpt sculpt) => Heap(9, 0.125f, 3, (at, size, i) =>
        Ball(sculpt, at, new(size * 1.15f, size * 0.75f, size), 0, RedClay.Darkened(0.25f), RedClay.Lightened(0.14f), 0.16f, i));

    /// <summary>A bundle that lies along X, with a rope around its middle.</summary>
    public static void StrawBundle(Sculpt sculpt)
    {
        const float middle = 0.155f;
        foreach (var side in (float[])[-1, 1])
        {
            sculpt.Tube(new(0, middle, 0), new(side * 0.2f, middle, 0), 0.105f, 0.135f, 10, OldStraw, Straw);
            sculpt.Tube(new(side * 0.2f, middle, 0), new(side * 0.5f, middle, 0), 0.135f, 0.155f, 10, Straw, Straw.Lightened(0.1f));
            GoodMeshes.Disc(sculpt, new(side * 0.5f, middle, 0), Vector3.Right * side, 0.155f, 10, OldStraw.Lightened(0.15f), Straw.Lightened(0.2f));

            // Single stalks stick out, so the ends are not cut like a log.
            for (var i = 0; i < 9; i++)
            {
                var way = Vector3.Up.Rotated(Vector3.Right, i * Mathf.Tau / 9);
                var from = new Vector3(side * 0.42f, middle, 0) + (way * 0.12f);
                sculpt.Tube(from, from + new Vector3(side * (0.1f + (0.05f * (i % 3))), 0, 0) + (way * 0.025f), 0.014f, 0.004f, 3, Straw.Darkened(0.08f), Straw.Lightened(0.2f));
            }
        }
        sculpt.Tube(new(-0.025f, middle, 0), new(0.025f, middle, 0), 0.118f, 0.118f, 10, Rope, Rope);
    }

    /// <summary>For a small button: three large berries with a leaf.</summary>
    public static void BerrySign(Sculpt sculpt)
    {
        foreach (var (at, color) in ((Vector3, Color)[])[(new(-0.24f, 0.27f, 0.05f), Berry), (new(0.24f, 0.25f, 0.05f), DarkBerry), (new(0.02f, 0.55f, -0.05f), Berry)])
        {
            Ball(sculpt, at, Vector3.One * 0.26f, 2, color.Darkened(0.3f), color.Lightened(0.28f), 0);
        }
        Ball(sculpt, new(0.26f, 0.84f, 0), new(0.27f, 0.1f, 0.13f), 1, Leaf.Darkened(0.1f), LightLeaf, 0);
        sculpt.Tube(new(0.02f, 0.72f, 0), new(0.08f, 0.95f, 0), 0.03f, 0.03f, 6, Leaf, Leaf);
    }

    /// <summary>For a small button: a plant with a white root, and an egg beside it.</summary>
    public static void GreensSign(Sculpt sculpt)
    {
        sculpt.Tube(new(-0.12f, 0, 0), new(-0.12f, 0.4f, 0), 0.02f, 0.13f, 12, Egg.Darkened(0.15f), Egg);
        for (var i = 0; i < 5; i++)
        {
            var lean = (i - 2) * 0.17f;
            var (foot, top) = (new Vector3(-0.12f + (lean * 0.3f), 0.36f, 0.02f * i), new Vector3(-0.12f + (lean * 1.7f), 0.98f - (Mathf.Abs(lean) * 0.7f), 0.02f * i));
            sculpt.Tube(foot, foot.Lerp(top, 0.6f), 0.035f, 0.1f, 8, Leaf, LightLeaf);
            sculpt.Tube(foot.Lerp(top, 0.6f), top, 0.1f, 0.01f, 8, LightLeaf, LightLeaf);
        }
        Ball(sculpt, new(0.3f, 0.2f, 0.16f), new(0.16f, 0.2f, 0.16f), 2, Egg.Darkened(0.28f), Egg.Lightened(0.3f), 0);
    }

    /// <summary>For a small button: a bundle that stands, wide at both ends.</summary>
    public static void StrawSign(Sculpt sculpt)
    {
        sculpt.Tube(new(0, 0.02f, 0), new(0, 0.42f, 0), 0.25f, 0.12f, 14, OldStraw, Straw);
        sculpt.Tube(new(0, 0.42f, 0), new(0, 0.8f, 0), 0.12f, 0.3f, 14, OldStraw, Straw.Lightened(0.15f));
        for (var i = 0; i < 14; i++)
        {
            var way = Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / 14);
            sculpt.Tube((way * 0.24f) + new Vector3(0, 0.72f, 0), (way * 0.34f) + new Vector3(0, 0.96f, 0), 0.055f, 0.01f, 5, Straw.Darkened(0.1f), Straw.Lightened(0.25f));
        }
        sculpt.Tube(new(0, 0.37f, 0), new(0, 0.46f, 0), 0.15f, 0.15f, 14, Rope, Rope);
    }

    /// <summary>For a small button: three stones as large as a hand.</summary>
    public static void StoneSign(Sculpt sculpt)
    {
        foreach (var (at, size, seed) in ((Vector3, float, int)[])[(new(-0.25f, 0.2f, 0), 0.29f, 3), (new(0.27f, 0.17f, 0.06f), 0.25f, 5), (new(0.02f, 0.5f, 0), 0.25f, 8)])
        {
            Ball(sculpt, at, new(size, size * 0.8f, size), 1, Stone.Darkened(0.3f), LightStone, 0.12f, seed);
        }
    }

    /// <summary>For a small button: a heap of red clay with two fresh cuts of the spade.</summary>
    public static void ClaySign(Sculpt sculpt)
    {
        foreach (var (at, size, seed) in ((Vector3, Vector3, int)[])
            [(new(-0.22f, 0.17f, 0), new(0.33f, 0.2f, 0.3f), 4), (new(0.27f, 0.15f, 0.04f), new(0.28f, 0.18f, 0.27f), 6), (new(0.02f, 0.42f, 0), new(0.3f, 0.2f, 0.27f), 9)])
        {
            Ball(sculpt, at, size, 1, RedClay.Darkened(0.35f), RedClay.Lightened(0.22f), 0.09f, seed);
        }
        sculpt.Tube(new(-0.32f, 0.2f, 0.27f), new(-0.12f, 0.24f, 0.29f), 0.03f, 0.02f, 5, RedClay.Darkened(0.5f), RedClay.Darkened(0.4f));
        sculpt.Tube(new(0.16f, 0.17f, 0.29f), new(0.36f, 0.2f, 0.28f), 0.03f, 0.02f, 5, RedClay.Darkened(0.5f), RedClay.Darkened(0.4f));
    }

    // Small things in the round opening of the basket, higher in the middle.
    private static void Heap(int count, float size, int kind, Action<Vector3, float, int> put)
    {
        for (var i = 0; i < count; i++)
        {
            var away = 0.25f * Mathf.Sqrt((i + 0.4f) / count);
            var at = Vector3.Right.Rotated(Vector3.Up, i * 2.4f) * away;
            at.Y = 0.31f - (away * away * 1.7f);
            put(at, size * (0.85f + (SoftNoise.Hash(i, kind, 450) * 0.3f)), i);
        }
    }

    private static void Ball(Sculpt sculpt, Vector3 at, Vector3 radius, int detail, Color dark, Color light, float bumps, int seed = 0) =>
        sculpt.Lump(at, radius, detail, bumps, seed, (_, normal) => (dark.Lerp(light, Mathf.Clamp(0.4f + (normal.Dot(new Vector3(-0.2f, 0.8f, 0.45f)) * 0.7f), 0, 1)), normal, 0));
}
