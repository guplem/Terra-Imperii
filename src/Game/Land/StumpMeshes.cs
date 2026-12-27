using Godot;

namespace Terra.Game.Land;

/// <summary>What the axe leaves in the ground, and the wood that shows where the trunk broke. Both fit the trunk of the tree.</summary>
internal static class StumpMeshes
{
    /// <summary>The height of the cut, for a tree of the normal size. The shader of a tree that falls has the same number.</summary>
    public const float Cut = 0.62f;

    private const float Rough = 0.03f;
    private const float Slope = 0.03f;

    // The alpha is small, so the shader sees wood and not a leaf.
    private static readonly Color Fresh = new("e0bb84", 0.02f);
    private static readonly Color Year = new("c4965e", 0.02f);
    private static readonly Color Heart = new("a97a4a", 0.02f);

    // From the rim to the heart. Two rings at almost the same place make a line and not a soft change.
    private static readonly (float Share, Color Color)[] Rings =
    [
        (1, Heart), (0.93f, Heart), (0.91f, Fresh), (0.74f, Fresh), (0.70f, Year), (0.66f, Fresh), (0.50f, Fresh), (0.46f, Year),
        (0.42f, Fresh), (0.27f, Fresh), (0.23f, Year), (0.19f, Fresh), (0.10f, Heart), (0, Heart),
    ];

    public static ArrayMesh Stump(TreeShape shape) => StumpShape(shape).Build();

    /// <summary>The points and the faces of a stump. Its foot has as many sides as the cut, so it is the one of a near tree.</summary>
    public static Sculpt StumpShape(TreeShape shape)
    {
        var sculpt = TreeMeshes.Shape(shape, 0).Below(Cut);
        Break(sculpt, shape, 1);
        return sculpt;
    }

    /// <summary>The lower end of the trunk that falls.</summary>
    public static ArrayMesh Butt(TreeShape shape)
    {
        var sculpt = new Sculpt();
        Break(sculpt, shape, -1);
        return sculpt.Build();
    }

    // Both sides of the cut have the same hills, so they fit. The wood is light, with the rings of the years, and the axe
    // leaves it a little rough.
    private static void Break(Sculpt sculpt, TreeShape shape, int up)
    {
        var (aside, radius) = TreeMeshes.TrunkAt(shape, Cut);
        var middle = new Vector3(aside.X, Cut, aside.Y);
        var sides = TreeMeshes.SidesOf(shape);
        var side = Vector3.Up * up;
        int Wood(int ring, int i)
        {
            // The rim is the rim of the trunk, corner for corner.
            var way = Vector3.Forward.Rotated(Vector3.Up, Mathf.Tau * i / sides);
            var rough = ring == 0 ? 0 : (SoftNoise.Hash((i % sides) + (ring * sides), (int)shape, 170) - 0.4f) * Rough;
            var point = middle + (way * radius * Rings[ring].Share) + (Vector3.Up * (rough + (Rings[ring].Share * radius * way.X * Slope)));
            return sculpt.Add(point, side + (way * up * rough * 6), Rings[ring].Color);
        }
        for (var ring = 0; ring < Rings.Length - 1; ring++)
        {
            for (var i = 0; i < sides; i++)
            {
                var (a, b, c, d) = (Wood(ring, i), Wood(ring, i + 1), Wood(ring + 1, i), Wood(ring + 1, i + 1));
                sculpt.Face(a, b, c);
                sculpt.Face(b, d, c);
            }
        }
    }
}
