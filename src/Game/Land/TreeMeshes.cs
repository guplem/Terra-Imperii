using Godot;

namespace Terra.Game.Land;

/// <summary>
/// The shapes of the trees, from code. Detail 0 is for trees next to the camera, 4 is for far away, and 5 and 6 are for
/// a tree that is a few pixels high. Details 0 and 1 have many leaves: see <see cref="NearLeaves"/>. The balls of leaves
/// stay at the same places, so a tree keeps its shape when its detail changes.
/// </summary>
internal static class TreeMeshes
{
    public const int Details = 7;

    /// <summary>A simple shape a little inside the leaves. It makes the shadow of a near tree, and nobody sees it.</summary>
    public const int Shadow = 7;

    /// <summary>The same with a straight trunk, for a tree that is not next to the camera. The crown stays, because the eye sees its shadow jump.</summary>
    public const int MiddleShadow = 8;

    /// <summary>The detail of a far tree. From far, it also makes the shadow.</summary>
    public const int Far = 4;

    private const int Tiny = 5;
    private const int Speck = 6;

    // How a part of a tree that is bare in winter changes. The shader of the plants reads these marks.
    private const float NearCrown = 0.12f;
    private const float FarCrown = 0.2f;

    private static readonly Color Bark = new("6b4a34", 0);
    private static readonly Color BarkLight = new("94704f", 0);
    private static readonly Color PineBark = new("84523a", 0);

    public static ArrayMesh Make(TreeShape shape, int detail) => Shape(shape, detail).Build();

    /// <summary>The points and the faces of a tree, for a mesh that is only a part of it.</summary>
    public static Sculpt Shape(TreeShape shape, int detail)
    {
        // Only an oak and an ash lose their leaves in winter. The mark tells the shader.
        var falls = BareTrees.Is(shape);
        var sculpt = new Sculpt { LeafMark = !falls ? 0 : detail <= 2 ? NearCrown : FarCrown };
        Func<Vector3, float> open = _ => 1;
        switch (shape)
        {
            case TreeShape.Oak:
                Stem(sculpt, shape, detail);
                open = Crown(sculpt, detail, 11, new("37561f"), new("7aa045"), 0.16f,
                    [(new(0, 5.6f, 0), 2.3f), (new(1.7f, 4.9f, 0.6f), 1.7f), (new(-1.6f, 5.1f, 0.7f), 1.75f), (new(0.3f, 5.0f, -1.8f), 1.65f), (new(-0.3f, 4.7f, 1.9f), 1.45f), (new(0.5f, 7.0f, 0.2f), 1.6f)]);
                break;
            case TreeShape.Ash:
                Stem(sculpt, shape, detail);
                open = Crown(sculpt, detail, 23, new("456a2a"), new("93b552"), 0.15f,
                    [(new(0, 4.6f, 0), 1.75f), (new(0.7f, 5.9f, 0.3f), 1.6f), (new(-0.7f, 6.4f, -0.2f), 1.5f), (new(0.1f, 7.7f, 0.1f), 1.3f), (new(-0.4f, 5.0f, 1.0f), 1.25f)]);
                break;
            case TreeShape.Olive:
                Trunk(sculpt, shape, detail, BarkLight, [new(1.1f, 2.9f, 0.4f), new(-1.0f, 3.0f, -0.4f), new(0.1f, 3.0f, 0.9f)]);
                open = Crown(sculpt, detail, 37, new("4d6440"), new("a9b880"), 0.2f,
                    [(new(0.2f, 3.9f, 0), 1.5f), (new(1.4f, 3.3f, 0.5f), 1.2f), (new(-1.3f, 3.5f, -0.4f), 1.3f), (new(0.1f, 3.3f, 1.3f), 1.1f), (new(0.2f, 3.4f, -1.3f), 1.05f)]);
                break;
            case TreeShape.Fir:
                Fir(sculpt, detail);
                break;
            case TreeShape.StonePine:
                Trunk(sculpt, shape, detail, PineBark, [new(1.7f, 7.3f, 0.6f), new(-1.6f, 7.4f, 0.3f), new(0.1f, 7.3f, -1.6f)]);
                open = Crown(sculpt, detail, 53, new("2f5230"), new("6f9a45"), 0.14f,
                    [(new(0, 8.2f, 0), 2.1f), (new(1.9f, 7.8f, 0.7f), 1.7f), (new(-1.8f, 7.9f, 0.5f), 1.75f), (new(0.2f, 7.8f, -1.9f), 1.65f), (new(-0.1f, 7.7f, 1.9f), 1.5f)], 0.62f);
                break;
            default:
                Cypress(sculpt, detail);
                break;
        }
        if (detail <= 1)
        {
            NearLeaves.Cover(sculpt, NearLeaves.Of(shape), open, isFar: detail == 1);
        }
        return sculpt;
    }

    /// <summary>The place of the middle of a trunk and its radius at a height, for a tool that hits it.</summary>
    public static (Vector2 Aside, float Radius) TrunkAt(TreeShape shape, float at)
    {
        var (height, radius) = Wood(shape);
        if (shape is TreeShape.Fir or TreeShape.Cypress)
        {
            return (Vector2.Zero, radius);
        }
        var bend = Bend(height, radius);
        var share = Mathf.Clamp(at / bend.Y, 0, 1);
        var foot = Mathf.Lerp(1.9f, 1, Mathf.Clamp((at + 0.5f) / 1.05f, 0, 1));
        return (new Vector2(bend.X, bend.Z) * share, radius * (at < 0.55f ? foot : Mathf.Lerp(1.03f, 0.8f, share)));
    }

    /// <summary>The color of the trunk.</summary>
    public static Color BarkOf(TreeShape shape) => shape switch
    {
        TreeShape.Oak or TreeShape.Cypress => Bark,
        TreeShape.Fir => Bark.Darkened(0.1f),
        TreeShape.StonePine => PineBark,
        _ => BarkLight,
    };

    /// <summary>The sides of a trunk near the camera.</summary>
    public static int SidesOf(TreeShape shape) => shape is TreeShape.Fir or TreeShape.Cypress ? 6 : 8;

    private static (float Height, float Radius) Wood(TreeShape shape) => shape switch
    {
        TreeShape.Oak => (3.4f, 0.42f),
        TreeShape.Ash => (3.2f, 0.32f),
        TreeShape.Olive => (1.9f, 0.40f),
        TreeShape.StonePine => (6.4f, 0.36f),
        TreeShape.Fir => (2.4f, 0.28f),
        _ => (1.2f, 0.21f),
    };

    private static Vector3 Bend(float height, float radius) => new(radius * 0.5f, height * 0.5f, radius * 0.4f);

    /// <summary>The trunk of a tree that is bare in winter. It is the same with and without leaves.</summary>
    public static void Stem(Sculpt sculpt, TreeShape shape, int detail)
    {
        if (shape == TreeShape.Oak)
        {
            Trunk(sculpt, shape, detail, Bark, [new(1.5f, 4.6f, 0.5f), new(-1.3f, 4.8f, -0.6f), new(0.1f, 5.0f, -1.4f)]);
            return;
        }
        Trunk(sculpt, shape, detail, BarkLight, [new(0.7f, 5.0f, 0.4f), new(-0.6f, 5.6f, -0.3f)]);
    }

    private static void Trunk(Sculpt sculpt, TreeShape shape, int detail, Color color, Vector3[] branches)
    {
        var (height, radius) = Wood(shape);
        var dark = color.Darkened(0.25f);
        var sides = detail == 0 ? 8 : detail <= 2 ? 6 : detail is Far or Shadow or MiddleShadow ? 3 : 4;
        var bend = Bend(height, radius);
        if (detail is Tiny or Speck)
        {
            Board(sculpt, height + 0.8f, radius, dark);
            return;
        }
        if (detail is Far or MiddleShadow)
        {
            sculpt.Tube(new(0, -0.4f, 0), new(0, height + 0.8f, 0), radius, radius * 0.6f, sides, dark, dark);
            return;
        }
        sculpt.Tube(new(0, -0.5f, 0), new(bend.X * 0.4f, 0.55f, bend.Z * 0.4f), radius * 1.9f, radius, sides, dark, color);
        sculpt.Tube(new(bend.X * 0.36f, 0.3f, bend.Z * 0.36f), bend + new Vector3(0, 0.05f, 0), radius * 1.03f, radius * 0.8f, sides, color, color);
        sculpt.Tube(bend - new Vector3(0, 0.3f, 0), new(0, height, 0), radius * 0.84f, radius * 0.65f, sides, color, dark, 0.1f);
        foreach (var end in detail <= 2 ? branches : [])
        {
            sculpt.Tube(new(0, height - 0.5f, 0), end, radius * 0.5f, radius * 0.2f, 5, color, dark, 0.2f);
        }
    }

    // One board is enough for a trunk that is a pixel wide. It keeps its width up to the crown, or the crown would hang in
    // the air.
    private static void Board(Sculpt sculpt, float height, float radius, Color color)
    {
        var (foot, top) = (new Vector3(0, -0.4f, 0), new Vector3(0, height, 0));
        sculpt.Flat([(foot, Vector2.Right), (top, Vector2.Right), (top, Vector2.Left), (foot, Vector2.Left)], radius * 0.8f, 0, _ => (color, 0));
    }

    // It returns how free a place on the crown is: see `NearLeaves.Cover`.
    private static Func<Vector3, float> Crown(
        Sculpt sculpt, int detail, int seed, Color shade, Color light, float bumps, (Vector3 Center, float Radius)[] balls, float flat = 1)
    {
        shade.A = light.A = 1;
        var low = balls.Min(ball => ball.Center.Y - (ball.Radius * flat));
        var high = balls.Max(ball => ball.Center.Y + (ball.Radius * flat));
        var middle = balls.Aggregate(Vector3.Zero, (sum, ball) => sum + ball.Center) / balls.Length;
        middle.Y = Mathf.Lerp(low, high, 0.3f);
        var used = detail is Far or Tiny or Speck ? Few(balls, flat) : detail is 3 or Shadow or MiddleShadow ? [.. balls.OrderByDescending(ball => ball.Radius).Take(4)] : balls;

        // The leaves cover the line between two balls, so less of each ball must go into the next one.
        var inside = detail <= 1 ? 0.97f : 0.86f;
        for (var i = 0; i < used.Length; i++)
        {
            var own = i;
            (Color, Vector3, float) Paint(Vector3 point, Vector3 normal)
            {
                // The top is light and the lower and inner parts are dark, as if the leaves hide the sky.
                var rise = (point.Y - low) / (high - low);
                var glow = Mathf.Clamp((rise * 0.62f) + (normal.Y * 0.30f) + 0.12f, 0, 1);
                var round = (normal * 0.55f) + ((point - middle).Normalized() * 0.6f);
                return (shade.Lerp(light, glow), round, 0.25f + (rise * 0.75f));
            }
            bool Hidden(Vector3 point)
            {
                for (var j = 0; j < used.Length; j++)
                {
                    if (j != own && ((point - used[j].Center) / new Vector3(1, flat, 1)).Length() < used[j].Radius * inside)
                    {
                        return true;
                    }
                }
                return false;
            }
            if (detail is Tiny or Speck)
            {
                Disc(sculpt, used[i].Center, used[i].Radius, used[i].Radius * flat, detail == Tiny ? 8 : 6, Paint);
                continue;
            }
            var radius = used[i].Radius * detail switch { <= 2 => 1, Shadow or MiddleShadow => 0.86f, _ => 1.07f };
            sculpt.Lump(used[i].Center, new(radius, radius * flat, radius), detail <= 2 ? 1 : 0, detail is Shadow or MiddleShadow ? 0 : bumps, seed + i, Paint, Hidden);
        }
        if (detail == 2)
        {
            Leaves(sculpt, seed, shade, light, balls, flat, middle);
        }
        return point =>
        {
            // Each place is on one ball. Its distance to the second one says if it is in a gap.
            var (first, second) = (float.MaxValue, float.MaxValue);
            foreach (var (center, radius) in balls)
            {
                var away = ((point - center) / new Vector3(1, flat, 1)).Length() / radius;
                (first, second) = away < first ? (away, first) : (first, Mathf.Min(second, away));
            }
            return first < 0.8f ? -1 : Mathf.SmoothStep(0.95f, 1.4f, second);
        };
    }

    // The outline of the ball of a far tree. The shader makes its middle lighter, because the camera looks at it a little from above.
    private static void Disc(Sculpt sculpt, Vector3 center, float wide, float high, int corners, Func<Vector3, Vector3, (Color Color, Vector3, float Sway)> paint)
    {
        var outline = Enumerable.Range(0, corners).Select(i => (center, Vector2.Right.Rotated((i + 0.5f) * Mathf.Tau / corners))).ToArray();
        sculpt.Flat(outline, wide, high, way =>
        {
            var normal = new Vector3(way.X, way.Y * 0.87f, 0);
            var (color, _, sway) = paint(center + (normal * new Vector3(wide, high, 0)), normal);
            return (color, sway);
        });
    }

    // Far away, one ball keeps the outline.
    private static (Vector3 Center, float Radius)[] Few((Vector3 Center, float Radius)[] balls, float flat)
    {
        var low = balls.Min(ball => ball.Center.Y - (ball.Radius * flat));
        var high = balls.Max(ball => ball.Center.Y + (ball.Radius * flat));
        var wide = balls.Max(ball => new Vector2(ball.Center.X, ball.Center.Z).Length() + ball.Radius);
        return [(new(0, (low + high) / 2, 0), Mathf.Min(wide, (high - low) * 0.56f / flat))];
    }

    // Small groups of leaves stick out of the crown, so its outline is not a set of balls. More of them hang at the
    // lower edge, because a person sees a tree from below.
    private static void Leaves(Sculpt sculpt, int seed, Color shade, Color light, (Vector3 Center, float Radius)[] balls, float flat, Vector3 middle)
    {
        const int count = 34;
        const float size = 0.46f;
        var scale = new Vector3(1, flat, 1);
        for (var i = 0; i < balls.Length * count; i++)
        {
            float Any(int layer) => SoftNoise.Hash(i, seed, layer);
            var (center, radius) = balls[i % balls.Length];
            var turn = Any(110) * Mathf.Tau;
            var up = i % 5 < 2 ? -0.95f + (Any(111) * 0.8f) : (Any(111) * 1.7f) - 0.7f;
            var side = Mathf.Sqrt(Mathf.Max(0, 1 - (up * up)));
            var way = new Vector3(Mathf.Cos(turn) * side, up, Mathf.Sin(turn) * side);
            var root = center + (way * scale * radius * (0.86f + (Any(114) * 0.1f)));
            if (balls.Any(ball => ball.Center != center && ((root - ball.Center) / scale).Length() < ball.Radius * 0.93f))
            {
                continue;
            }

            // Two leaves with one root, as an open V. They lie almost flat on the crown, and their tips stand out.
            var around = way.Cross(Vector3.Up).Normalized();
            var down = around.Cross(way).Normalized() * (up < 0.3f ? -1 : 1);
            down *= down.Y > 0 ? -1 : 1;
            var normal = (way * 0.5f) + ((root - middle).Normalized() * 0.6f);
            var color = shade.Lerp(light, Mathf.Clamp(0.44f + (up * 0.46f) + (Any(115) * 0.16f), 0.05f, 1));
            var start = sculpt.Add(root, normal, color, 0.8f);
            for (var leaf = -1; leaf <= 1; leaf += 2)
            {
                var length = size * (1 + (Any(116 + leaf) * 0.7f));
                var forward = (way * 0.62f) + (down * 0.45f) + (around * leaf * (0.25f + (Any(118) * 0.5f)));
                var tip = sculpt.Add(root + (forward * length), normal, color.Lightened(0.1f), 1);
                var corner = sculpt.Add(root + (forward * length * 0.45f) + (around * leaf * length * 0.5f), normal, color, 0.9f);
                sculpt.Face(start, tip, corner);
            }
        }
    }

    private static void Fir(Sculpt sculpt, int detail)
    {
        var (shade, light) = (new Color("23452f"), new Color("5f8b4a"));
        var isFar = detail is Far or Tiny or Speck;
        if (detail is Tiny or Speck)
        {
            Board(sculpt, 2.4f, 0.28f, Bark.Darkened(0.1f));
        }
        else
        {
            sculpt.Tube(new(0, -0.5f, 0), new(0, 2.4f, 0), 0.34f, 0.22f, detail <= 2 ? 6 : 3, Bark.Darkened(0.2f), Bark);
        }
        var layers = detail <= 2 ? 6 : detail == Speck ? 1 : isFar ? 2 : 4;
        var sides = detail <= 2 ? 9 : isFar ? 5 : 6;
        for (var layer = 0; layer < layers; layer++)
        {
            var part = (float)layer / layers;
            var bottom = 1.3f + (part * 7.2f);
            var top = Mathf.Min(bottom + (9.6f / layers) + 0.9f, 9.6f);
            Skirt(sculpt, layer, bottom, top, (detail is Shadow or MiddleShadow ? 2.0f : 2.25f) * Mathf.Pow(1 - (part * 0.94f), 0.85f), sides, isFar ? 0 : 0.3f, shade, light, detail is not (Tiny or Speck or MiddleShadow));
        }
    }

    // One layer of a fir: a cone with long and short points at its lower edge, and a dark side under it.
    private static void Skirt(Sculpt sculpt, int seed, float bottom, float top, float radius, int sides, float points, Color shade, Color light, bool hasUnder)
    {
        var apex = sculpt.Add(new(0, top, 0), Vector3.Up, light, 0.2f + (top * 0.07f));
        var under = sculpt.Add(new(0, bottom + (radius * 0.25f), 0), Vector3.Down, shade.Darkened(0.45f));
        var count = points > 0 ? sides * 2 : sides;
        var first = 0;
        for (var i = 0; i <= count; i++)
        {
            var turn = (Mathf.Tau * i / count) + (seed * 0.8f);
            var isLong = points == 0 || i % 2 == 0;
            var reach = radius * (isLong ? 1 : 1 - points) * (0.9f + (SoftNoise.Hash(i % count, seed, 120) * 0.2f));
            var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var place = (way * reach) + new Vector3(0, bottom - (isLong ? radius * 0.16f : 0), 0);
            var color = shade.Lerp(light, (isLong ? 0.5f : 0.12f) + (bottom * 0.045f));
            var rim = sculpt.Add(place, way + new Vector3(0, 0.55f, 0), color, 0.3f + (bottom * 0.07f));
            sculpt.Add(place, new(0, -1, 0), shade.Darkened(0.35f), 0.3f + (bottom * 0.07f));
            first = i == 0 ? rim : first;
        }
        for (var i = first; i < first + (count * 2); i += 2)
        {
            sculpt.Face(apex, i, i + 2);
            if (hasUnder)
            {
                sculpt.Face(under, i + 1, i + 3);
            }
        }
    }

    private static void Cypress(Sculpt sculpt, int detail)
    {
        var (shade, light) = (new Color("24422c"), new Color("5d8246"));
        if (detail != Speck)
        {
            sculpt.Tube(new(0, -0.5f, 0), new(0, 1.2f, 0), 0.24f, 0.2f, detail <= 2 ? 6 : 3, Bark, Bark);
        }
        var (rings, sides) = detail <= 2 ? (9, 8) : detail == Speck ? (2, 3) : detail is Far or Tiny ? (3, 4) : detail == MiddleShadow ? (4, 4) : (5, 6);
        var before = 0;
        for (var ring = 0; ring <= rings; ring++)
        {
            var part = (float)ring / rings;
            var radius = (detail is Shadow or MiddleShadow ? 0.84f : 1.02f) * Mathf.Pow(Mathf.Sin(Mathf.Pow(part, 0.62f) * Mathf.Pi * 0.96f), 0.8f) * (1 - (part * 0.25f));
            var first = 0;
            for (var i = 0; i <= sides; i++)
            {
                var turn = (Mathf.Tau * i / sides) + (ring * 0.35f);
                var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                var bump = 0.84f + (SoftNoise.Hash(i % sides, ring, 130) * 0.32f);
                var lit = Mathf.Clamp((part * 0.55f) + ((bump - 0.84f) * 1.6f), 0, 1);
                var point = (way * (ring == rings ? 0.02f : Mathf.Max(radius, 0.12f)) * bump) + new Vector3(0, 0.7f + (part * 9), 0);
                var place = sculpt.Add(point, way + new Vector3(0, (part * 0.7f) - 0.1f, 0), shade.Lerp(light, lit), part * 0.8f);
                first = i == 0 ? place : first;
            }
            for (var i = 0; ring > 0 && i < sides; i++)
            {
                sculpt.Face(before + i, before + i + 1, first + i);
                sculpt.Face(before + i + 1, first + i + 1, first + i);
            }
            before = first;
        }
    }
}
