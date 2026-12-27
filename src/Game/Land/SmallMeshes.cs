using Godot;

namespace Terra.Game.Land;

/// <summary>The shapes of the small plants and the stones, from code.</summary>
internal static class SmallMeshes
{
    /// <summary>A bush of round parts. From far, it needs fewer of them, with fewer faces.</summary>
    public static ArrayMesh Bush(int seed, bool isFar = false)
    {
        var sculpt = new Sculpt();
        var (shade, light) = (new Color("3f5a27"), new Color("93a84a"));
        (Vector3 Center, float Radius)[] balls =
            [(new(0, 0.55f, 0), 0.8f), (new(0.7f, 0.4f, 0.25f), 0.58f), (new(-0.55f, 0.42f, 0.4f), 0.6f), (new(0.05f, 0.4f, -0.65f), 0.55f)];
        for (var i = 0; i < (isFar ? 3 : balls.Length); i++)
        {
            sculpt.Lump(balls[i].Center, new Vector3(1, 0.85f, 1) * balls[i].Radius, i == 0 && !isFar ? 1 : 0, 0.2f, seed + i, (point, normal) =>
            {
                var glow = Mathf.Clamp((point.Y * 0.62f) + (normal.Y * 0.25f), 0, 1);
                return (shade.Lerp(light, glow), normal + new Vector3(0, 0.3f, 0), point.Y * 0.35f);
            });
        }
        return sculpt.Build();
    }

    /// <summary>One flat ball in the place of a bush. It makes the shadow from far.</summary>
    public static ArrayMesh BushShadow()
    {
        var sculpt = new Sculpt();
        sculpt.Lump(new(0.05f, 0.45f, 0), new(1.1f, 0.68f, 1.1f), 0, 0, 0, (_, normal) => (Colors.White, normal, 0));
        return sculpt.Build();
    }

    /// <summary>A group of flowers. Its petals have the mark 1, so they take the petal color of the copy. The middle has 0.5. From far, a flower needs fewer points.</summary>
    public static ArrayMesh Flowers(bool isFar = false)
    {
        var sculpt = new Sculpt();
        var (dark, green) = (new Color("5d7a30"), new Color("9db654"));
        for (var i = 0; i < 26; i++)
        {
            var (turn, away) = (SoftNoise.Hash(i, 0, 150) * Mathf.Tau, Mathf.Sqrt(SoftNoise.Hash(i, 0, 151)) * 1.2f);
            var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var root = (way * away) - new Vector3(0, 0.05f, 0);
            var top = root + (way * 0.06f);
            top.Y = 0.30f + (SoftNoise.Hash(i, 0, 153) * 0.18f) - (away * 0.08f);
            var side = new Vector3(-way.Z, 0, way.X);
            Blade(sculpt, root, top - new Vector3(0, 0.02f, 0), 0.05f, dark, green);
            if (!isFar)
            {
                Blade(sculpt, root, root + (side * 0.16f) + new Vector3(0, 0.24f, 0), 0.10f, dark, green);
                Blade(sculpt, root, root - (side * 0.14f) + new Vector3(0, 0.2f, 0), 0.10f, dark, green);
            }
            var middle = sculpt.Add(top + new Vector3(0, 0.02f, 0), Vector3.Up, new Color(1, 0.86f, 0.5f), 0.6f, 0.5f);
            var points = isFar ? 5 : 10;
            for (var petal = 0; petal < points; petal++)
            {
                // Five petals: each second point is near the middle.
                var reach = (0.12f + (0.05f * SoftNoise.Hash(i, 0, 154))) * (isFar ? 0.93f : petal % 2 == 0 ? 1 : 0.7f);
                var open = new Vector3(Mathf.Cos(petal * Mathf.Tau / points), 0.55f, Mathf.Sin(petal * Mathf.Tau / points)) * reach;
                sculpt.Add(top + open, Vector3.Up + open, Colors.White, 0.6f, 1);
            }
            for (var petal = 0; petal < points; petal++)
            {
                sculpt.Face(middle, middle + 1 + petal, middle + 1 + ((petal + 1) % points));
            }
        }
        return sculpt.Build();
    }

    // The shader makes a blade with this mark golden in autumn. A bush keeps its green.
    private const float BladeMark = 0.06f;

    public static ArrayMesh Reeds()
    {
        var sculpt = new Sculpt { LeafMark = BladeMark };
        var (dark, green, head) = (new Color("55702f"), new Color("b3bd62"), new Color("8a5a34"));
        for (var i = 0; i < 20; i++)
        {
            var (turn, away) = (SoftNoise.Hash(i, 0, 160) * Mathf.Tau, Mathf.Sqrt(SoftNoise.Hash(i, 0, 161)) * 0.75f);
            var out1 = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var tall = 1.1f + (SoftNoise.Hash(i, 0, 162) * 1.0f);
            var root = (out1 * away) + new Vector3(0, -0.4f, 0);
            var top = (out1 * (away + (0.15f * tall))) + new Vector3(0, tall, 0);
            Blade(sculpt, root, top, 0.09f, dark, green);
            if (i % 4 == 0)
            {
                sculpt.Tube(root, top + new Vector3(0, 0.1f, 0), 0.015f, 0.015f, 3, green, green, 0.9f);
                sculpt.Tube(top - new Vector3(0, 0.2f, 0), top + new Vector3(0, 0.12f, 0), 0.05f, 0.04f, 4, head, head, 1);
            }
        }
        return sculpt.Build();
    }

    /// <summary>A tuft of high grass that you can still see from a normal camera height.</summary>
    public static ArrayMesh TallGrass()
    {
        var sculpt = new Sculpt { LeafMark = BladeMark };
        var (dark, green) = (new Color("7d8c3c"), new Color("d2cb7c"));
        for (var i = 0; i < 30; i++)
        {
            var (turn, away) = (i * 2.4f, 0.10f + (0.40f * Mathf.Sqrt(i / 30f)));
            var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var tall = 0.75f + (SoftNoise.Hash(i, 0, 170) * 0.35f) - (away * 0.7f);
            Blade(sculpt, (way * away * 0.55f) - new Vector3(0, 0.05f, 0), (way * away * 1.45f) + new Vector3(0, tall, 0), 0.055f, dark, green);
        }
        return sculpt.Build();
    }

    /// <summary>A stone with flat cuts, as if a chisel made it.</summary>
    public static ArrayMesh Rock(int seed, int detail, int cuts)
    {
        var sculpt = new Sculpt();
        var planes = new (Vector3 Way, float Far)[cuts];
        for (var i = 0; i < cuts; i++)
        {
            var turn = SoftNoise.Hash(i, seed, 180) * Mathf.Tau;
            var up = (SoftNoise.Hash(i, seed, 181) * 1.5f) - 0.5f;
            planes[i] = (new Vector3(Mathf.Cos(turn), up, Mathf.Sin(turn)).Normalized(), 0.58f + (SoftNoise.Hash(i, seed, 182) * 0.24f));
        }
        var (shade, light) = (new Color("7f776c", 0), new Color("cfc5b1", 0));
        sculpt.Lump(Vector3.Zero, Vector3.One, detail, 0.05f, seed, (point, _) => (shade, point, 0));
        return sculpt.Moved(point =>
        {
            // Each point goes towards the middle, so no face can cover another one and flicker.
            foreach (var (way, far) in planes)
            {
                var past = point.Dot(way) / far;
                point /= Mathf.Max(past, 1);
            }
            return point;
        }, point => shade.Lerp(light, Mathf.Clamp((point.Y * 0.6f) + 0.45f, 0, 1))).Build();
    }

    private static void Blade(Sculpt sculpt, Vector3 root, Vector3 top, float width, Color low, Color high)
    {
        var way = (top - root).Normalized();
        var side = way.Cross(new Vector3(root.Z + 0.1f, 0.2f, 0.3f - root.X)).Normalized() * width;
        var normal = Vector3.Up + (way * 0.3f);
        var middle = root.Lerp(top, 0.55f) + new Vector3(0, 0.08f * (top.Y - root.Y), 0);
        var (a, b) = (sculpt.Add(root - (side * 0.5f), normal, low), sculpt.Add(root + (side * 0.5f), normal, low));
        var (c, d) = (sculpt.Add(middle - (side * 0.4f), normal, low.Lerp(high, 0.6f), 0.4f), sculpt.Add(middle + (side * 0.4f), normal, low.Lerp(high, 0.6f), 0.4f));
        var end = sculpt.Add(top, normal, high, 1);
        sculpt.Face(a, b, c);
        sculpt.Face(b, d, c);
        sculpt.Face(c, d, end);
    }
}
