using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>Draws one piece of each good, from code. <see cref="GoodLooks"/> says which good uses it.</summary>
internal static class GoodMeshes
{
    public const float LogLength = 1.9f;
    public const float LogRadius = 0.15f;
    private static readonly Color Bark = new("7d5636");
    private static readonly Color Cut = new("e3bd82");
    private static readonly Color Clay = new("c06a42");
    private static readonly Color Crust = new("cf8a3f");
    private static readonly Color Flat = new("d9a765");
    private static readonly Color Baked = new("b98247");

    public static void Log(Sculpt sculpt)
    {
        const int sides = 8;
        var (from, to) = (new Vector3(-LogLength / 2, LogRadius, 0), new Vector3(LogLength / 2, LogRadius, 0));
        sculpt.Tube(from, to, LogRadius, LogRadius * 0.92f, sides, Bark, Bark.Lightened(0.12f));
        foreach (var (end, way) in ((Vector3, Vector3)[])[(from, Vector3.Left), (to, Vector3.Right)])
        {
            Disc(sculpt, end, way, LogRadius * 0.98f, sides, Cut, Cut.Darkened(0.22f));
            Disc(sculpt, end + (way * 0.006f), way, LogRadius * 0.45f, sides, Cut.Darkened(0.15f), Cut);
        }

        // The stump of a branch makes one log different from the next one, because each copy has another turn.
        sculpt.Tube(new(0.35f, LogRadius, 0.08f), new(0.42f, LogRadius + 0.1f, 0.2f), 0.05f, 0.04f, 5, Bark, Cut);
    }

    // The fleeces are rolled, and two ropes hold them.
    public static void Bundle(Sculpt sculpt)
    {
        var (light, dark, rope) = (new Color("f4ead6"), new Color("cdbd9f"), new Color("8a5a34"));
        sculpt.Lump(new(0, 0.225f, 0), new(0.235f, 0.225f, 0.195f), 2, 0.13f, 7, (point, normal) =>
            (dark.Lerp(light, Mathf.Clamp(point.Y * 2.6f, 0, 1)), normal, 0));
        foreach (var side in (float[])[-0.09f, 0.09f])
        {
            const int sides = 10;
            for (var i = 0; i < sides; i++)
            {
                Vector3 At(int step) => new(side, 0.225f + (Mathf.Sin(Mathf.Tau * step / sides) * 0.222f), Mathf.Cos(Mathf.Tau * step / sides) * 0.193f);
                sculpt.Tube(At(i), At(i + 1), 0.013f, 0.013f, 4, rope, rope);
            }
        }
    }

    // Tunics and cloaks in the colors of wool, each one folded.
    public static void Folded(Sculpt sculpt)
    {
        Color[] cloth = [new("a9674a"), new("e0d0ae"), new("7a93a3"), new("8e7358"), new("b95540")];
        for (var i = 0; i < cloth.Length; i++)
        {
            var (foot, half) = (i * 0.088f, new Vector2(0.21f - (i % 2 * 0.012f), 0.17f - (i % 3 * 0.01f)));
            Buildings.Masonry.BoxOf(sculpt, new(-half.X, foot, -half.Y), new(half.X, foot + 0.05f, half.Y), cloth[i].Darkened(0.12f));
            Buildings.Masonry.BoxOf(sculpt, new(-half.X + 0.008f, foot + 0.05f, -half.Y + 0.01f), new(half.X - 0.008f, foot + 0.086f, half.Y - 0.004f), cloth[i]);
        }
    }

    public static void Sack(Sculpt sculpt, Color cloth, Color content)
    {
        sculpt.Lump(new(0, 0.27f, 0), new(0.24f, 0.31f, 0.2f), 1, 0.06f, 3, (point, normal) =>
            (cloth.Darkened(0.22f).Lerp(cloth, Mathf.Clamp(point.Y * 1.9f, 0, 1)), normal, 0));
        sculpt.Tube(new(0, 0.5f, 0), new(0.01f, 0.64f, 0), 0.07f, 0.12f, 7, cloth.Darkened(0.12f), cloth);
        sculpt.Tube(new(0, 0.53f, 0), new(0, 0.56f, 0), 0.1f, 0.1f, 7, new Color("8a5a34"), new Color("8a5a34"));
        Disc(sculpt, new(0.01f, 0.62f, 0), Vector3.Up, 0.1f, 7, content, content.Darkened(0.1f));
    }

    /// <summary>Three ripe ears, for the button of the grain.</summary>
    public static void Ears(Sculpt sculpt)
    {
        var (gold, light, stalk) = (new Color("d9962e"), new Color("f6cd6a"), new Color("b98a3a"));
        foreach (var (lean, tall) in ((float, float)[])[(-0.28f, 0.88f), (0.3f, 0.92f), (0, 1.08f)])
        {
            var (foot, top) = (new Vector3(lean * 0.12f, 0, 0), new Vector3(lean * 1.25f, tall, 0));
            var way = (top - foot).Normalized();
            var side = way.Cross(Vector3.Back);
            sculpt.Tube(foot, top, 0.022f, 0.018f, 5, stalk, gold);
            for (var i = 0; i < 7; i++)
            {
                var at = foot.Lerp(top, 0.5f + (i * 0.078f));
                foreach (var hand in (float[])[-1, 1])
                {
                    var seed = at + (side * hand * 0.055f) + (way * 0.03f);
                    sculpt.Tube(seed - (way * 0.055f), seed + (side * hand * 0.03f) + (way * 0.02f), 0.018f, 0.05f, 6, gold, light);
                    sculpt.Tube(seed + (side * hand * 0.03f) + (way * 0.02f), seed + (side * hand * 0.045f) + (way * 0.1f), 0.05f, 0.004f, 6, light, gold);
                }
            }
        }
    }

    public static void Tool(Sculpt sculpt) =>
        // It lies flat, so that the next one can lie on it.
        Tools.Axe(sculpt, new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2) * new Basis(Vector3.Back, Mathf.Pi / 2), new(0.33f, 0.028f, -0.12f)));

    public static void Basket(Sculpt sculpt, Action<Sculpt> content)
    {
        var (straw, dark) = (new Color("c89a56"), new Color("8f6632"));
        for (var i = 0; i < 4; i++)
        {
            sculpt.Tube(new(0, i * 0.06f, 0), new(0, (i + 1) * 0.06f, 0), 0.25f + (i * 0.02f), 0.275f + (i * 0.02f), 12, dark, i % 2 == 0 ? straw : straw.Lightened(0.12f));
        }
        Disc(sculpt, new(0, 0.19f, 0), Vector3.Up, 0.3f, 12, dark, dark);
        content(sculpt);
    }

    public static void RomanBread(Sculpt sculpt)
    {
        Loaf(sculpt, new(-0.12f, 0.17f, 0.1f), 0);
        Loaf(sculpt, new(0.13f, 0.18f, 0.06f), 1);
        Loaf(sculpt, new(0, 0.2f, -0.13f), 2);
        Loaf(sculpt, new(0.01f, 0.29f, 0.03f), 0.4f);
    }

    /// <summary>
    /// The thin round bread of Egypt. The dough bakes on the inner wall of a clay oven, so it is flat. The loaves lean on
    /// each other, because a flat pile looks like one thick loaf from far.
    /// </summary>
    public static void FlatBread(Sculpt sculpt)
    {
        for (var i = 0; i < 6; i++)
        {
            float Any(int kind) => SoftNoise.Hash(i, 6, 350 + kind) - 0.5f;
            var lean = new Basis(Vector3.Up, Any(0) * 0.12f) * new Basis(Vector3.Back, 0.95f) * new Basis(Vector3.Up, Any(1) * Mathf.Tau);
            Flatbread(sculpt, new(lean, new((i - 2.5f) * 0.065f, 0.24f + (Any(2) * 0.02f), Any(3) * 0.04f)));
        }
    }

    /// <summary>For the button: the loaves show their round face, because a basket from the side looks like a plain block there.</summary>
    public static void FlatLoaves(Sculpt sculpt)
    {
        foreach (var (at, turn, lean) in ((Vector3, float, float)[])[(new(0.13f, 0.31f, -0.12f), 1.3f, 1), (new(-0.03f, 0.17f, 0.1f), 0, 0.8f)])
        {
            Flatbread(sculpt, new(new Basis(Vector3.Up, 0.6f) * new Basis(Vector3.Right, lean) * new Basis(Vector3.Up, turn), at));
        }
    }

    // Thin at the rim and a little higher in the middle, with dark places from the heat.
    private static void Flatbread(Sculpt sculpt, Transform3D at)
    {
        const int sides = 14;
        (float Wide, float High, Color Paint)[] rings = [(0.17f, 0, Baked.Darkened(0.25f)), (0.19f, 0.018f, Baked), (0.145f, 0.042f, Flat), (0.07f, 0.04f, Flat.Lightened(0.12f))];
        var all = rings.Select((ring, high) => Enumerable.Range(0, sides).Select(i =>
        {
            var way = Vector3.Right.Rotated(Vector3.Up, -Mathf.Tau * i / sides);
            var isDark = high > 1 && SoftNoise.Hash(i, high, 360) > 0.75f;
            return sculpt.Add(at * ((way * ring.Wide) + new Vector3(0, ring.High, 0)), at.Basis * (high < 2 ? way + (Vector3.Up * high * 0.6f) : Vector3.Up + (way * 0.15f)), isDark ? ring.Paint.Lerp(Baked, 0.55f) : ring.Paint);
        }).ToArray()).ToArray();
        var top = sculpt.Add(at * new Vector3(0, 0.046f, 0), at.Basis.Y, Flat);

        // The bottom has its own points, because its light comes from the other side.
        var under = Enumerable.Range(0, sides).Select(i => sculpt.Add(sculpt.Points[all[0][i]], -at.Basis.Y, Baked)).ToArray();
        var middle = sculpt.Add(at.Origin, -at.Basis.Y, Baked.Lightened(0.15f));
        for (var i = 0; i < sides; i++)
        {
            var next = (i + 1) % sides;
            for (var ring = 1; ring < rings.Length; ring++)
            {
                sculpt.Face(all[ring][i], all[ring - 1][i], all[ring][next]);
                sculpt.Face(all[ring - 1][i], all[ring - 1][next], all[ring][next]);
            }
            sculpt.Face(top, all[^1][i], all[^1][next]);
            sculpt.Face(middle, under[i], under[next]);
        }
    }

    // A round Roman loaf: panis quadratus, with cuts that make eight pieces.
    private static void Loaf(Sculpt sculpt, Vector3 at, float turn)
    {
        const int sides = 16;
        var top = sculpt.Add(at + new Vector3(0, 0.12f, 0), Vector3.Up, Crust.Darkened(0.12f));
        var (inner, outer, foot) = (new int[sides], new int[sides], new int[sides]);
        for (var i = 0; i < sides; i++)
        {
            var way = new Vector3(Mathf.Cos(turn + (Mathf.Tau * i / sides)), 0, Mathf.Sin(turn + (Mathf.Tau * i / sides)));
            var isCut = i % 2 == 0;
            inner[i] = sculpt.Add(at + (way * 0.1f) + new Vector3(0, isCut ? 0.13f : 0.17f, 0), Vector3.Up + (way * 0.3f), isCut ? new Color("edc98a") : Crust.Lightened(0.12f));
            outer[i] = sculpt.Add(at + (way * (isCut ? 0.19f : 0.22f)) + new Vector3(0, 0.09f, 0), way + (Vector3.Up * 0.6f), isCut ? Crust.Darkened(0.2f) : Crust);
            foot[i] = sculpt.Add(at + (way * 0.19f), way, Crust.Darkened(0.35f));
        }
        for (var i = 0; i < sides; i++)
        {
            var next = (i + 1) % sides;
            sculpt.Face(top, inner[i], inner[next]);
            sculpt.Face(inner[i], outer[i], inner[next]);
            sculpt.Face(outer[i], outer[next], inner[next]);
            sculpt.Face(outer[i], foot[i], outer[next]);
            sculpt.Face(foot[i], foot[next], outer[next]);
        }
    }

    public static void Jar(Sculpt sculpt)
    {
        (float High, float Wide)[] rings = [(0, 0.08f), (0.12f, 0.17f), (0.3f, 0.2f), (0.44f, 0.12f), (0.52f, 0.075f), (0.6f, 0.11f)];
        for (var i = 1; i < rings.Length; i++)
        {
            var color = i == 2 ? Clay.Darkened(0.35f) : Clay;
            sculpt.Tube(new(0, rings[i - 1].High, 0), new(0, rings[i].High, 0), rings[i - 1].Wide, rings[i].Wide, 9, color.Darkened(0.08f), color.Lightened(0.05f));
        }
        Disc(sculpt, new(0, 0.55f, 0), Vector3.Up, 0.09f, 9, new Color("5fa3b8"), new Color("3f7d97"));
        foreach (var side in (float[])[-1, 1])
        {
            sculpt.Tube(new(side * 0.09f, 0.55f, 0), new(side * 0.2f, 0.47f, 0), 0.02f, 0.02f, 4, Clay, Clay);
            sculpt.Tube(new(side * 0.2f, 0.47f, 0), new(side * 0.15f, 0.36f, 0), 0.02f, 0.02f, 4, Clay, Clay);
        }
    }

    /// <summary>Only for a small button: a drop says "water" there, and a jar can hold all things.</summary>
    public static void Drop(Sculpt sculpt)
    {
        const int sides = 32;
        const int rings = 24;
        var (deep, clear, shine) = (new Color("1f6fae"), new Color("58b4e4"), new Color("eefaff"));

        // The light comes from the left of the photo. The paint has no gloss, so the shine is a color.
        var toLight = new Vector3(0.08f, 0.35f, 0.94f).Normalized();
        var toShine = new Vector3(0.02f, 0.28f, 0.96f).Normalized();
        static Vector2 At(float turn) => new(Mathf.Sin(turn) * Mathf.Pow(Mathf.Sin(turn / 2), 1.4f) * 0.29f, 0.36f + (Mathf.Cos(turn) * 0.36f));
        for (var ring = 0; ring <= rings; ring++)
        {
            var turn = Mathf.Pi * ring / rings;
            var along = At(Mathf.Min(Mathf.Pi, turn + 0.01f)) - At(Mathf.Max(0, turn - 0.01f));
            for (var i = 0; i <= sides; i++)
            {
                var way = Vector3.Back.Rotated(Vector3.Up, Mathf.Tau * i / sides);
                var normal = ((way * -along.Y) + (Vector3.Up * along.X)).Normalized();
                var paint = deep.Lerp(clear, Mathf.SmoothStep(-0.7f, 0.9f, normal.Dot(toLight)));
                sculpt.Add((way * At(turn).X) + new Vector3(0, At(turn).Y, 0), normal, paint.Lerp(shine, 0.9f * Mathf.SmoothStep(0.93f, 0.975f, normal.Dot(toShine))));
            }
        }
        for (var ring = 0; ring < rings; ring++)
        {
            for (var i = 0; i < sides; i++)
            {
                var (above, below) = ((ring * (sides + 1)) + i, ((ring + 1) * (sides + 1)) + i);
                sculpt.Face(above, below, above + 1);
                sculpt.Face(above + 1, below, below + 1);
            }
        }
    }

    public static void Disc(Sculpt sculpt, Vector3 center, Vector3 way, float radius, int sides, Color middle, Color edge)
    {
        var side = way.Cross(Mathf.Abs(way.X) > 0.8f ? Vector3.Forward : Vector3.Right).Normalized();
        var first = sculpt.Add(center, way, middle);
        for (var i = 0; i <= sides; i++)
        {
            sculpt.Add(center + (side.Rotated(way, Mathf.Tau * i / sides) * radius), way, edge);
        }
        for (var i = 1; i <= sides; i++)
        {
            sculpt.Face(first, first + i, first + i + 1);
        }
    }
}
