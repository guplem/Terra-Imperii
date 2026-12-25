using Godot;
using Terra.Sim.Wilds;

namespace Terra.Game.Land;

/// <summary>
/// The shapes of the things that people gather, from code. Each source has a part that always stays, and some parts with the
/// goods. The hands take one of these parts after the other.
/// </summary>
internal static class WildMeshes
{
    // The shader makes a blade with this mark golden in autumn.
    private const float BladeMark = 0.06f;

    private static readonly Color Straw = new("e3c277");
    private static readonly Color OldStraw = new("a98a4b");

    /// <summary>The bush of the berries. It is rounder and darker than the other bushes, so it is easy to find.</summary>
    public static Sculpt Bush()
    {
        var sculpt = new Sculpt();
        var (shade, light) = (new Color("2f5030"), new Color("6f9a4c"));
        (Vector3 Center, float Radius, int Detail)[] balls =
            [(new(0, 0.6f, 0), 0.72f, 1), (new(0.55f, 0.42f, 0.3f), 0.5f, 1), (new(-0.5f, 0.45f, 0.3f), 0.52f, 1), (new(0.05f, 0.42f, -0.58f), 0.5f, 1)];
        for (var i = 0; i < balls.Length; i++)
        {
            sculpt.Lump(balls[i].Center, new Vector3(1, 0.9f, 1) * balls[i].Radius, balls[i].Detail, 0.14f, 40 + i, (point, normal) =>
            {
                var glow = Mathf.Clamp((point.Y * 0.55f) + (normal.Y * 0.3f), 0, 1);
                return (shade.Lerp(light, glow), normal + new Vector3(0, 0.25f, 0), point.Y * 0.3f);
            });
        }
        return sculpt;
    }

    /// <summary>The same bush with leaves of its own, for a player who stands beside it.</summary>
    public static ArrayMesh LeafyBush()
    {
        var sculpt = Bush();
        var (shade, light) = (new Color("3b6233"), new Color("9cc163"));
        var (points, normals) = (sculpt.Points.ToArray(), sculpt.Normals.ToArray());
        for (var i = 0; i < points.Length; i++)
        {
            var (at, outside) = (points[i], normals[i]);
            if (at.Y < 0.12f)
            {
                continue;
            }
            for (var leaf = 0; leaf < 2; leaf++)
            {
                float Any(int layer) => SoftNoise.Hash(i, leaf, 460 + layer) - 0.5f;
                var way = (outside + new Vector3(Any(0) * 1.6f, 0.35f + (Any(1) * 0.8f), Any(2) * 1.6f)).Normalized();
                var side = way.Cross(new Vector3(Any(3), 1, Any(4))).Normalized() * 0.075f;
                var (root, length) = (at + new Vector3(Any(5), Any(6), Any(7)) * 0.16f, 0.2f + (Any(1) * 0.08f));
                var tone = shade.Lerp(light, Mathf.Clamp((at.Y * 0.6f) + 0.1f + (Any(0) * 0.4f), 0, 1));
                var normal = outside + new Vector3(0, 0.4f, 0);
                var foot = sculpt.Add(root - (way * 0.03f), normal, tone.Darkened(0.2f), at.Y * 0.3f);
                var (left, right) = (sculpt.Add(root + (way * length * 0.5f) + side, normal, tone, at.Y * 0.4f), sculpt.Add(root + (way * length * 0.5f) - side, normal, tone, at.Y * 0.4f));
                var top = sculpt.Add(root + (way * length), normal, tone.Lightened(0.12f), at.Y * 0.5f);
                sculpt.Face(foot, left, right);
                sculpt.Face(left, right, top);
            }
        }
        return sculpt.Build();
    }

    /// <summary>One part of the berries. They sit on the leaves of the bush, and the copy gives them their color.</summary>
    /// <param name="bush">The bush that carries them.</param>
    /// <param name="part">The number of the part.</param>
    /// <param name="parts">How many parts there are.</param>
    /// <param name="isFar">From far, a few large ones look the same and cost less.</param>
    public static ArrayMesh Berries(Sculpt bush, int part, int parts, bool isFar) =>
        Fruits(bush.Points, bush.Normals, part, parts, isFar ? 9 : 20, isFar ? 0.13f : 0.055f, point => point.Y > 0.3f, isFar ? 0.45f : 1.1f, !isFar);

    /// <summary>One part of the fruits of a tree, and some that lie below it.</summary>
    /// <param name="crown">The mesh of the tree.</param>
    /// <param name="part">The number of the part.</param>
    /// <param name="parts">How many parts there are.</param>
    /// <param name="isFar">From far, a few large ones look the same and cost less.</param>
    public static ArrayMesh Apples(ArrayMesh crown, int part, int parts, bool isFar)
    {
        var arrays = crown.SurfaceGetArrays(0);
        var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var colors = arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        Vector3[] leaves = [.. points.Where((_, i) => colors[i].A > 0.5f)];
        Vector3[] ways = [.. normals.Where((_, i) => colors[i].A > 0.5f)];
        var top = leaves.Max(point => point.Y);
        var sculpt = new Sculpt();
        AddFruits(sculpt, leaves, ways, part, parts, isFar ? 8 : 16, isFar ? 0.17f : 0.12f, point => point.Y < top * 0.86f, 0.25f, !isFar);
        for (var i = 0; i < (isFar ? 0 : 3); i++)
        {
            var turn = ((part * 3) + i) * 2.4f;
            var away = 0.9f + (SoftNoise.Hash(part, i, 402) * 0.9f);
            Fruit(sculpt, new(Mathf.Cos(turn) * away, 0.17f, Mathf.Sin(turn) * away), 0.1f, Vector3.Up, true);
        }
        return sculpt.Build();
    }

    private static ArrayMesh Fruits(IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> normals, int part, int parts, int count, float size, Func<Vector3, bool> isGood, float outwards, bool isRound)
    {
        var sculpt = new Sculpt();
        AddFruits(sculpt, points, normals, part, parts, count, size, isGood, outwards, isRound);
        return sculpt.Build();
    }

    // Each part takes fruits from all sides, so a bush with one part left has no bare half.
    private static void AddFruits(Sculpt sculpt, IReadOnlyList<Vector3> points, IReadOnlyList<Vector3> normals, int part, int parts, int count, float size, Func<Vector3, bool> isGood, float outwards, bool isRound)
    {
        int[] good = [.. Enumerable.Range(0, points.Count).Where(i => isGood(points[i])).OrderBy(i => SoftNoise.Hash(i, 0, 400))];
        List<Vector3> set = [];
        for (var i = part; i < good.Length && set.Count < count; i += parts)
        {
            // A leaf has more than one point at the same place.
            var at = points[good[i]];
            if (set.TrueForAll(other => other.DistanceTo(at) > size * 1.6f))
            {
                set.Add(at);
                Fruit(sculpt, at + (normals[good[i]].Normalized() * size * outwards), size * (0.85f + (SoftNoise.Hash(i, part, 401) * 0.3f)), normals[good[i]], isRound);
            }
        }
    }

    // The copy gives the color, so the points hold only light and dark. From far, eight faces are enough.
    private static void Fruit(Sculpt sculpt, Vector3 at, float size, Vector3 outside, bool isRound)
    {
        static float Tone(float up) => 0.72f + (0.28f * Mathf.Clamp(up + 0.6f, 0, 1));
        if (isRound)
        {
            sculpt.Lump(at, Vector3.One * size, 0, 0, 0, (_, normal) => (new Color(Tone(normal.Y), Tone(normal.Y), Tone(normal.Y), 0), normal, 0));
            return;
        }
        Vector3[] ways = [Vector3.Up, Vector3.Right, Vector3.Back, Vector3.Left, Vector3.Forward, Vector3.Down];
        var first = -1;
        foreach (var way in ways)
        {
            var tone = Tone(way.Y);
            var point = sculpt.Add(at + (way * size), way + (outside * 0.4f), new Color(tone, tone, tone, 0));
            first = first < 0 ? point : first;
        }
        for (var i = 0; i < 4; i++)
        {
            var next = (i + 1) % 4;
            sculpt.Face(first, first + 1 + i, first + 1 + next);
            sculpt.Face(first + 5, first + 1 + i, first + 1 + next);
        }
    }

    /// <summary>Short stalks that stay after somebody took the high ones.</summary>
    public static ArrayMesh Stubble(bool isWet)
    {
        var sculpt = new Sculpt { LeafMark = BladeMark };
        for (var i = 0; i < 26; i++)
        {
            var (way, away) = (Around(i), Mathf.Sqrt((i + 0.5f) / 26) * 0.85f);
            var root = (way * away) - new Vector3(0, isWet ? 0.4f : 0.05f, 0);
            var top = (way * away * 1.04f) + new Vector3(0, 0.17f + (SoftNoise.Hash(i, 0, 410) * 0.1f), 0);
            Blade(sculpt, root, top, 0.05f, OldStraw, Straw);
        }
        return sculpt.Build();
    }

    /// <summary>One side of a group of high dry grass. The ears are heavy, so the tops bend.</summary>
    public static ArrayMesh Grass(int part, int parts)
    {
        var sculpt = new Sculpt { LeafMark = BladeMark };
        const int all = 72;
        for (var i = part; i < all; i += parts)
        {
            var (way, away) = (Around(i), Mathf.Sqrt((i + 0.5f) / all) * 0.85f);
            var tall = 1.05f + (SoftNoise.Hash(i, 0, 411) * 0.4f) - (away * 0.25f);
            var root = (way * away) - new Vector3(0, 0.05f, 0);
            var top = (way * (away + 0.22f)) + new Vector3(0, tall, 0);
            Blade(sculpt, root, top, 0.06f, OldStraw, Straw);
            if (i % 3 == 0)
            {
                sculpt.Tube(top - new Vector3(0, 0.12f, 0), top + (way * 0.06f) + new Vector3(0, 0.07f, 0), 0.035f, 0.012f, 4, Straw.Darkened(0.12f), Straw.Lightened(0.15f), 1);
            }
        }
        return sculpt.Build();
    }

    /// <summary>One side of a group of reeds in the shallow water.</summary>
    public static ArrayMesh Reeds(int part, int parts)
    {
        var sculpt = new Sculpt { LeafMark = BladeMark };
        var (dark, green, head) = (new Color("5f7533"), new Color("c4c06a"), new Color("8a5a34"));
        const int all = 44;
        for (var i = part; i < all; i += parts)
        {
            var (way, away) = (Around(i), Mathf.Sqrt((i + 0.5f) / all) * 0.9f);
            var tall = 1.5f + (SoftNoise.Hash(i, 0, 412) * 0.7f);
            var root = (way * away) - new Vector3(0, 0.4f, 0);
            var top = (way * (away + 0.16f)) + new Vector3(0, tall, 0);
            Blade(sculpt, root, top, 0.085f, dark, green);
            if (i % 4 < 2)
            {
                sculpt.Tube(top - new Vector3(0, 0.22f, 0), top + new Vector3(0, 0.1f, 0), 0.05f, 0.04f, 5, head, head.Lightened(0.1f), 1);
            }
        }
        return sculpt.Build();
    }

    /// <summary>The small leaves that stay, and the empty nest between them.</summary>
    public static ArrayMesh Nest()
    {
        var sculpt = new Sculpt();
        const int sides = 9;
        var (dark, light) = (new Color("7a5a34", 0), new Color("b28d52", 0));
        for (var i = 0; i < sides; i++)
        {
            Vector3 At(int step, float wide, float high) => (Vector3.Right.Rotated(Vector3.Up, Mathf.Tau * step / sides) * wide) + new Vector3(0, high, 0);
            sculpt.Tube(At(i, 0.2f, 0.07f), At(i + 1, 0.2f, 0.07f), 0.065f, 0.065f, 5, i % 2 == 0 ? light : dark, light);
        }
        for (var i = 0; i < 7; i++)
        {
            Rosette(sculpt, Around(i) * (0.55f + (SoftNoise.Hash(i, 0, 420) * 0.4f)), 0.16f, 4, i, false);
        }
        return sculpt.Build();
    }

    /// <summary>Wide leaves with a root that somebody can pull out. The first part also has the eggs.</summary>
    public static ArrayMesh Greens(int part, int parts)
    {
        var sculpt = new Sculpt();
        for (var i = part; i < 3 * parts; i += parts)
        {
            var at = Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / (3 * parts)) * (i % 2 == 0 ? 0.55f : 0.85f);
            Rosette(sculpt, at, 0.4f, 7, i, true);
        }
        for (var i = 0; i < (part == 0 ? 3 : 0); i++)
        {
            var egg = new Color("f3ead6", 0);
            sculpt.Lump((Vector3.Right.Rotated(Vector3.Up, i * Mathf.Tau / 3) * 0.075f) + new Vector3(0, 0.1f, 0), new(0.065f, 0.08f, 0.065f), 1, 0, i, (_, normal) => (egg, normal, 0));
        }
        return sculpt.Build();
    }

    /// <summary>Some small stones of one part, each one as large as a hand can hold.</summary>
    public static ArrayMesh Stones(int part, int parts)
    {
        var sculpt = new Sculpt();
        var (shade, light) = (new Color("857c6f", 0), new Color("d8cfba", 0));
        for (var i = part; i < 5 * parts; i += parts)
        {
            var size = 0.095f + (SoftNoise.Hash(i, 0, 430) * 0.075f);
            var at = Around(i) * (0.15f + (0.75f * Mathf.Sqrt((i + 0.5f) / (5 * parts))));
            sculpt.Lump(at + new Vector3(0, size * 0.45f, 0), new(size * 1.25f, size * 0.8f, size), 0, 0.22f, 60 + i, (point, normal) =>
                (shade.Lerp(light, Mathf.Clamp(0.35f + (normal.Y * 0.65f), 0, 1)), normal, 0));
        }
        return sculpt.Build();
    }

    /// <summary>The number of parts with goods.</summary>
    public static int Parts(WildType type) => type == WildType.Greens ? 3 : 4;

    // Each next one stands far from the one before, so the group has no rows.
    private static Vector3 Around(int number) => Vector3.Right.Rotated(Vector3.Up, number * 2.4f);

    private static void Rosette(Sculpt sculpt, Vector3 at, float size, int leaves, int seed, bool hasFlower)
    {
        var (dark, green) = (new Color("4f7a2c"), new Color("a5cb58"));
        for (var i = 0; i < leaves; i++)
        {
            var way = Vector3.Right.Rotated(Vector3.Up, (i * Mathf.Tau / leaves) + seed);
            var high = size * (0.55f + (SoftNoise.Hash(i, seed, 421) * 0.35f));
            Blade(sculpt, at, at + (way * size) + new Vector3(0, high, 0), size * 0.42f, dark, green);
        }
        if (hasFlower)
        {
            var top = at + new Vector3(0, size * 1.05f, 0);
            sculpt.Tube(at, top, 0.012f, 0.012f, 3, dark, green, 0.3f);
            sculpt.Lump(top, Vector3.One * 0.05f, 0, 0, seed, (_, normal) => (new Color("fff3c4", 0), normal, 0.3f));
        }
    }

    private static void Blade(Sculpt sculpt, Vector3 root, Vector3 top, float width, Color low, Color high)
    {
        var way = (top - root).Normalized();
        var side = way.Cross(new Vector3(root.Z + 0.1f, 0.2f, 0.3f - root.X)).Normalized() * width;
        var normal = Vector3.Up + (way * 0.3f);
        var middle = root.Lerp(top, 0.55f) + new Vector3(0, 0.08f * (top.Y - root.Y), 0);
        var (a, b) = (sculpt.Add(root - (side * 0.5f), normal, low), sculpt.Add(root + (side * 0.5f), normal, low));
        var (c, d) = (sculpt.Add(middle - (side * 0.5f), normal, low.Lerp(high, 0.6f), 0.4f), sculpt.Add(middle + (side * 0.5f), normal, low.Lerp(high, 0.6f), 0.4f));
        var end = sculpt.Add(top, normal, high, 1);
        sculpt.Face(a, b, c);
        sculpt.Face(b, d, c);
        sculpt.Face(c, d, end);
    }
}
