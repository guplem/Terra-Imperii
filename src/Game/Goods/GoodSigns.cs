using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>
/// Goods for a small button, where the piece of the world says too little. Each one has a clear outline, looks to the
/// camera of the photo and is thick enough for a picture of 24 pixels.
/// </summary>
internal static class GoodSigns
{
    private static readonly Color Rope = new("7d4f2b");
    private static readonly Color Iron = new("7f8a95");

    // The camera stands a little to the right of the front.
    private static readonly Basis Front = new(Vector3.Up, 0.6f);

    /// <summary>A full sack with a tied neck. The ear on it says what the white meal comes from.</summary>
    public static void FlourSack(Sculpt sculpt)
    {
        var (light, dark) = (new Color("fffaf0"), new Color("9c7b4c"));
        (Color, Vector3, float) Cloth(Vector3 point, Vector3 normal) =>
            (dark.Lerp(light, Mathf.Clamp(0.3f + (normal.Dot(Front * new Vector3(-0.35f, 0.5f, 0.8f)) * 0.85f), 0, 1)), normal, 0);
        sculpt.Lump(new(0, 0.33f, 0), new(0.36f, 0.35f, 0.3f), 2, 0.02f, 3, Cloth);
        sculpt.Tube(new(0, 0.56f, 0), new(0, 0.69f, 0), 0.2f, 0.09f, 14, light.Darkened(0.12f), dark);
        sculpt.Tube(new(0, 0.665f, 0), new(0, 0.725f, 0), 0.115f, 0.115f, 14, Rope, Rope);
        sculpt.Tube(new(0, 0.72f, 0), new(0, 0.86f, 0), 0.09f, 0.2f, 14, dark, light);
        GoodMeshes.Disc(sculpt, new(0, 0.84f, 0), Vector3.Up, 0.18f, 14, light, light.Darkened(0.15f));
        var (gold, stalk) = (new Color("a9640c"), new Color("8a500a"));
        Bar(sculpt, new(0, 0.13f, 0.32f), new(0, 0.5f, 0.32f), 0.018f, stalk);
        for (var i = 0; i < 3; i++)
        {
            foreach (var side in (float[])[-1, 1])
            {
                Seed(sculpt, new(side * 0.015f, 0.23f + (i * 0.09f), 0.33f), new(side * 0.13f, 0.32f + (i * 0.09f), 0.33f), gold);
            }
        }
        Seed(sculpt, new(0, 0.47f, 0.33f), new(0, 0.6f, 0.31f), gold);
    }

    /// <summary>An axe and a hammer across each other: tools of all kinds, and not only the axe.</summary>
    public static void CrossedTools(Sculpt sculpt)
    {
        var (wood, light) = (new Color("8a5429"), new Color("dfe5ea"));
        Bar(sculpt, new(0.33f, 0, 0), new(-0.27f, 0.8f, 0), 0.045f, wood);
        var hammer = new Basis(Vector3.Back, 0.64f);
        Block(sculpt, new Transform3D(Front * hammer, Front * new Vector3(-0.27f, 0.8f, 0)), new(0.2f, 0.095f, 0.09f), Iron);
        Bar(sculpt, new(-0.33f, 0, 0.1f), new(0.31f, 0.86f, 0.1f), 0.045f, wood.Lightened(0.15f));
        Plate(sculpt, 0.12f, 0.06f, Iron, light, [new(0.16f, 0.78f), new(0.29f, 0.62f), new(0.5f, 0.5f), new(0.52f, 0.68f), new(0.44f, 0.86f), new(0.3f, 0.98f)]);
    }

    /// <summary>A ball of spun wool with its loose end. A white bundle looked like a cheese.</summary>
    public static void WoolBall(Sculpt sculpt)
    {
        var (light, dark, thread) = (new Color("f6ead2"), new Color("c3a87c"), new Color("96744a"));
        var middle = new Vector3(0, 0.38f, 0);
        sculpt.Lump(middle, Vector3.One * 0.37f, 2, 0, 1, (_, normal) =>
            (dark.Lerp(light, Mathf.Clamp(0.35f + (normal.Dot(Front * new Vector3(-0.4f, 0.6f, 0.7f)) * 0.75f), 0, 1)), normal, 0));

        // Three groups of windings, each in another direction.
        foreach (var (lean, places) in ((Basis, float[])[])[(new(Vector3.Back, 0.7f), [-0.02f, 0.11f, 0.24f]), (new(Vector3.Back, -0.75f), [0.1f, 0.22f])])
        {
            foreach (var place in places)
            {
                const int sides = 28;
                var wide = Mathf.Sqrt((0.375f * 0.375f) - (place * place));
                Vector3 At(int step) => middle + (Front * lean * new Vector3(Mathf.Sin(Mathf.Tau * step / sides) * wide, place, Mathf.Cos(Mathf.Tau * step / sides) * wide));
                for (var i = 0; i < sides; i++)
                {
                    sculpt.Tube(At(i), At(i + 1), 0.018f, 0.018f, 5, thread, thread);
                }
            }
        }
        Vector3[] end = [new(0.2f, 0.06f, 0.2f), new(0.36f, 0.03f, 0.22f), new(0.5f, 0.07f, 0.2f), new(0.58f, 0.16f, 0.15f)];
        for (var i = 1; i < end.Length; i++)
        {
            Bar(sculpt, end[i - 1], end[i], 0.026f, thread);
        }
    }

    /// <summary>A tunic as somebody wears it. A folded pile looked like books.</summary>
    public static void Tunic(Sculpt sculpt)
    {
        var (cloth, light, hem) = (new Color("a8432c"), new Color("cd6346"), new Color("f0dcae"));
        Vector2[] half = [new(0.13f, 0.98f), new(0.3f, 0.93f), new(0.52f, 0.68f), new(0.38f, 0.55f), new(0.26f, 0.66f), new(0.25f, 0.46f), new(0.36f, 0)];
        Plate(sculpt, 0.05f, 0.09f, cloth, light, [new(0, 0.86f), .. half, new(0, 0)]);
        Plate(sculpt, 0.05f, 0.09f, cloth, light, [new(0, 0.86f), .. half.Select(point => new Vector2(-point.X, point.Y)), new(0, 0)]);
        foreach (var side in (float[])[-1, 1])
        {
            Bar(sculpt, new(side * 0.14f, 0.97f, 0.06f), new(0, 0.85f, 0.06f), 0.026f, hem);
            Bar(sculpt, new(side * 0.5f, 0.68f, 0.05f), new(side * 0.38f, 0.57f, 0.05f), 0.028f, hem);
        }
        Bar(sculpt, new(-0.34f, 0.04f, 0.05f), new(0.34f, 0.04f, 0.05f), 0.032f, hem);
        Bar(sculpt, new(-0.25f, 0.45f, 0.05f), new(0.25f, 0.45f, 0.05f), 0.034f, Rope);
    }

    /// <summary>An open crate with a sack and a jar: things of many kinds.</summary>
    public static void Crate(Sculpt sculpt)
    {
        var (wood, dark) = (new Color("b9854c"), new Color("4a2e17"));
        void Board(float x, float y, float z, float wide, float high, float deep, Color color) =>
            Block(sculpt, new Transform3D(Front, Front * new Vector3(x, y, z)), new(wide, high, deep), color);
        Board(0, 0.25f, 0, 0.5f, 0.23f, 0.3f, dark);
        foreach (var y in (float[])[0.12f, 0.4f])
        {
            Board(0, y, 0.32f, 0.54f, 0.11f, 0.03f, wood);
            Board(0.52f, y, 0, 0.03f, 0.11f, 0.32f, wood.Darkened(0.2f));
        }
        foreach (var x in (float[])[-0.47f, 0.47f])
        {
            Board(x, 0.26f, 0.36f, 0.07f, 0.27f, 0.03f, wood.Darkened(0.3f));
        }
        var (cloth, clay) = (new Color("fbf0d6"), new Color("bf5330"));
        sculpt.Lump(Front * new Vector3(-0.22f, 0.62f, 0), new(0.26f, 0.27f, 0.22f), 2, 0, 3, (_, normal) => (cloth.Darkened(0.35f).Lerp(cloth, Mathf.Clamp(0.6f + normal.Y, 0, 1)), normal, 0));
        sculpt.Tube(Front * new Vector3(-0.22f, 0.84f, 0), Front * new Vector3(-0.22f, 0.98f, 0), 0.07f, 0.15f, 14, Rope, cloth);
        sculpt.Tube(Front * new Vector3(0.25f, 0.45f, 0), Front * new Vector3(0.25f, 0.78f, 0), 0.22f, 0.13f, 14, clay.Darkened(0.1f), clay);
        sculpt.Tube(Front * new Vector3(0.25f, 0.78f, 0), Front * new Vector3(0.25f, 0.92f, 0), 0.1f, 0.18f, 14, clay, clay.Lightened(0.2f));
        GoodMeshes.Disc(sculpt, Front * new Vector3(0.25f, 0.92f, 0), Vector3.Up, 0.18f, 14, dark, clay);
    }

    private static void Bar(Sculpt sculpt, Vector3 from, Vector3 to, float thick, Color color) =>
        sculpt.Tube(Front * from, Front * to, thick, thick, 8, color.Darkened(0.1f), color);

    private static void Seed(Sculpt sculpt, Vector3 from, Vector3 to, Color color)
    {
        var middle = from.Lerp(to, 0.5f);
        sculpt.Tube(Front * from, Front * middle, 0.012f, 0.04f, 6, color, color);
        sculpt.Tube(Front * middle, Front * to, 0.04f, 0.004f, 6, color, color);
    }

    private static void Block(Sculpt sculpt, Transform3D at, Vector3 half, Color color)
    {
        foreach (var (way, up) in ((Vector3, Vector3)[])
            [(Vector3.Back, Vector3.Up), (Vector3.Up, Vector3.Forward), (Vector3.Right, Vector3.Up), (Vector3.Left, Vector3.Up), (Vector3.Down, Vector3.Back)])
        {
            var side = up.Cross(way);
            var paint = way == Vector3.Back ? color.Lightened(0.25f) : way == Vector3.Up ? color.Lightened(0.45f) : color;
            int Corner(float x, float y) => sculpt.Add(at * ((way + (side * x) + (up * y)) * half), at.Basis * way, paint);
            var (a, b, c, d) = (Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1));
            sculpt.Face(a, b, c);
            sculpt.Face(a, c, d);
        }
    }

    // A flat form with a thick edge. The first point sees all the others.
    private static void Plate(Sculpt sculpt, float front, float thick, Color dark, Color light, Vector2[] outline)
    {
        var (low, high) = (outline.Min(point => point.Y), outline.Max(point => point.Y));
        int[] face = [.. outline.Select(point => sculpt.Add(Front * new Vector3(point.X, point.Y, front), Front * Vector3.Back, dark.Lerp(light, (point.Y - low) / (high - low))))];
        for (var i = 2; i < face.Length; i++)
        {
            sculpt.Face(face[0], face[i - 1], face[i]);
        }
        var middle = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
        for (var i = 0; i < outline.Length; i++)
        {
            var (from, to) = (outline[i], outline[(i + 1) % outline.Length]);
            var away = new Vector2(to.Y - from.Y, from.X - to.X).Normalized();
            away = away.Dot(((from + to) / 2) - middle) < 0 ? -away : away;
            int Edge(Vector2 point, float depth) => sculpt.Add(Front * new Vector3(point.X, point.Y, depth), Front * new Vector3(away.X, away.Y, 0), dark.Darkened(0.2f));
            var (a, b, c, d) = (Edge(from, front), Edge(to, front), Edge(to, front - thick), Edge(from, front - thick));
            sculpt.Face(a, b, c);
            sculpt.Face(a, c, d);
        }
    }
}
