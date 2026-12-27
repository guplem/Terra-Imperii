using Godot;

namespace Terra.Game.Land;

/// <summary>
/// An oak or an ash in winter: a trunk, limbs that open to the places of the leaves, and thin twigs. It has a quarter of
/// the triangles of the tree with leaves. The shader lets the limbs grow inside the leaves, before the leaves go away.
/// </summary>
internal static class BareTrees
{
    /// <summary>So many details have limbs.</summary>
    public const int Details = 3;

    /// <summary>The mark of a limb for the shader of the plants.</summary>
    public const float Limb = 0.16f;

    // The alpha is small, so the shader sees wood. It is not 0, so the point takes the mark.
    private static readonly Color Dark = new("5f4a3c", 0.05f);
    private static readonly Color Pale = new("8f7a68", 0.05f);

    /// <summary>Loses its leaves in winter.</summary>
    public static bool Is(TreeShape shape) => shape is TreeShape.Oak or TreeShape.Ash;

    /// <summary>
    /// The shapes that a near tree shows at a strength of the winter: the whole crown, the crown that loses its leaves,
    /// and the limbs. Only the second one leaves points out, because that is slow on Intel Arc.
    /// </summary>
    public static (bool Crown, bool Thinning, bool Limbs) Shown(float winter) =>
        (winter <= 0.005f, winter is > 0.005f and < 0.995f, winter > 0.005f);

    /// <param name="shape">The kind of the tree.</param>
    /// <param name="detail">
    /// The same numbers as in <see cref="TreeMeshes"/>. Detail 1 leaves out some twigs of detail 0. After the last one, the
    /// thin crown of the normal tree is enough.
    /// </param>
    public static ArrayMesh Make(TreeShape shape, int detail)
    {
        var sculpt = new Sculpt { LeafMark = Limb };
        TreeMeshes.Stem(sculpt, shape, detail);
        var (foot, wide, high, thick, limbs) = shape == TreeShape.Oak ? (2.7f, 3.0f, 7.6f, 0.21f, 7) : (2.6f, 1.75f, 8.3f, 0.15f, 7);
        for (var i = 0; i < limbs; i++)
        {
            float Any(int layer) => SoftNoise.Hash(i, (int)shape, layer);
            var part = (i + 0.5f) / limbs;
            var turn = (i * 2.4f) + (Any(160) * 0.6f);
            var out1 = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            var root = new Vector3(0, Mathf.Lerp(foot, foot + 0.9f, part), 0);

            // The low limbs go to the side and the last ones go up.
            var end = (out1 * wide * Mathf.Lerp(0.95f, 0.25f, part * part)) + new Vector3(0, Mathf.Lerp(foot + 2.2f, high, part) + (Any(161) * 0.4f), 0);
            var bend = root.Lerp(end, 0.45f) + (out1 * wide * 0.14f) - new Vector3(0, 0.25f, 0);
            var sides = detail <= 1 ? 4 : 3;
            sculpt.Tube(root, bend, thick, thick * 0.62f, sides, Dark, Dark, 0.05f);
            sculpt.Tube(bend, end, thick * 0.62f, thick * 0.16f, sides, Dark, Pale, 0.4f);
            Branches(sculpt, detail, i, bend, end, thick);
        }
        return sculpt.Build();
    }

    // Branches leave each limb on both sides. They bend up to the light, and each one ends in a few twigs.
    private static void Branches(Sculpt sculpt, int detail, int limb, Vector3 from, Vector3 to, float thick)
    {
        var count = detail <= 1 ? 6 : 4;
        var along = (to - from).Normalized();
        var side = along.Cross(Vector3.Up).Normalized();
        for (var i = 0; i < count; i++)
        {
            float Any(int layer) => SoftNoise.Hash((limb * 16) + i, detail <= 1 ? 0 : 1, layer);
            var root = from.Lerp(to, 0.1f + (0.85f * i / count));
            var out1 = (side * (i % 2 == 0 ? 1 : -1)) + (along * 0.7f) + (along.Cross(side) * (Any(162) - 0.5f) * 1.6f);
            var way = (out1.Normalized() + new Vector3(0, 0.35f, 0)).Normalized();
            var tip = root + (way * (1.25f + (Any(163) * 0.7f)) * (1 - (0.35f * i / count)));
            Twig(sculpt, root, tip, thick * 0.42f);
            for (var twig = 0; twig < (detail == 0 ? 5 : detail == 1 ? 3 : 2); twig++)
            {
                var start = root.Lerp(tip, 0.3f + (twig * 0.15f));
                var turn = way.Cross(Vector3.Up).Normalized().Rotated(way, (twig * 2.6f) + (Any(164) * 3));
                Twig(sculpt, start, start + ((way + (turn * 0.75f) + new Vector3(0, 0.3f, 0)).Normalized() * (0.5f + (SoftNoise.Hash(twig, i + (limb * 8), 165) * 0.45f))), thick * 0.2f);
            }
        }
    }

    // Two crossed blades, so that it has a width from each side.
    private static void Twig(Sculpt sculpt, Vector3 root, Vector3 tip, float width)
    {
        var along = (tip - root).Normalized();
        var side = along.Cross(Vector3.Up).Normalized() * width;
        foreach (var way in (Vector3[])[side, side.Rotated(along, Mathf.Pi / 2)])
        {
            var normal = way.Cross(along) + (Vector3.Up * width);
            var (a, b) = (sculpt.Add(root - way, normal, Dark, 0.4f), sculpt.Add(root + way, normal, Dark, 0.4f));
            sculpt.Face(a, b, sculpt.Add(tip, normal, Pale, 0.9f));
        }
    }
}
