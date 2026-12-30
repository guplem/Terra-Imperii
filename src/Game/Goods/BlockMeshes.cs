using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>The cut stones of a large building. They have flat sides and sharp lines, so nobody takes them for the small round stones.</summary>
internal static class BlockMeshes
{
    private const float Bevel = 0.025f;

    // The stone of the rock in the quarry. A more pale one looks like paper in the sun.
    private static readonly Color Pale = new("b2986c");
    private static readonly Vector3 Size = new(0.5f, 0.29f, 0.33f);

    public static Vector3 Room { get; } = Size + new Vector3(0.05f, 0.005f, 0.05f);

    public static void Block(Sculpt sculpt) => Cut(sculpt, Transform3D.Identity, Size);

    /// <summary>For a small button: two blocks and a third one on them.</summary>
    public static void Sign(Sculpt sculpt)
    {
        var size = new Vector3(0.52f, 0.34f, 0.42f);
        Cut(sculpt, new(Basis.Identity, new(-0.28f, 0, 0)), size);
        Cut(sculpt, new(Basis.Identity, new(0.29f, 0, 0.03f)), size);
        Cut(sculpt, new(new Basis(Vector3.Up, 0.18f), new(0.02f, 0.345f, 0)), size);
    }

    // A box on the ground. Its edges are broken, so the light finds each of them.
    private static void Cut(Sculpt sculpt, Transform3D at, Vector3 size)
    {
        var half = size / 2;
        var middle = new Vector3(0, half.Y, 0);
        Vector3 Corner(int side, Vector3 way, float up, float across, float inset)
        {
            var (u, v) = side switch { 0 => (Vector3.Up, Vector3.Back), 1 => (Vector3.Back, Vector3.Right), _ => (Vector3.Right, Vector3.Up) };
            return at * (middle + ((way + (u * up) + (v * across)) * half) - ((u * up) + (v * across)) * inset);
        }
        for (var side = 0; side < 3; side++)
        {
            foreach (var sign in (float[])[-1, 1])
            {
                var way = (side switch { 0 => Vector3.Right, 1 => Vector3.Up, _ => Vector3.Back }) * sign;
                var color = side == 1 ? Pale.Lightened(0.12f) : side == 0 ? Pale.Darkened(0.1f) : Pale;
                Vector3[] face = [Corner(side, way, -1, -1, Bevel), Corner(side, way, 1, -1, Bevel), Corner(side, way, 1, 1, Bevel), Corner(side, way, -1, 1, Bevel)];
                Quad(sculpt, face, at.Basis * way, color);
            }
        }
        Edges(sculpt, at, half, middle);
    }

    // The narrow faces between two sides, and the small triangles at the eight corners.
    private static void Edges(Sculpt sculpt, Transform3D at, Vector3 half, Vector3 middle)
    {
        var edge = Pale.Lightened(0.18f);
        Vector3 On(int axis, Vector3 sign)
        {
            var place = (half - (Vector3.One * Bevel)) * sign;
            place[axis] = half[axis] * sign[axis];
            return at * (middle + place);
        }
        for (var axis = 0; axis < 3; axis++)
        {
            var (a, b) = ((axis + 1) % 3, (axis + 2) % 3);
            foreach (var (x, y) in ((float, float)[])[(-1, -1), (-1, 1), (1, -1), (1, 1)])
            {
                var (low, high) = (Vector3.Zero, Vector3.Zero);
                (low[axis], low[a], low[b]) = (-1, x, y);
                (high[axis], high[a], high[b]) = (1, x, y);
                var way = Vector3.Zero;
                (way[a], way[b]) = (x, y);
                Quad(sculpt, [On(a, low), On(b, low), On(b, high), On(a, high)], at.Basis * way.Normalized(), edge);
            }
        }
        for (var i = 0; i < 8; i++)
        {
            var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            Flat(sculpt, On(0, sign), On(1, sign), On(2, sign), at.Basis * sign, edge);
        }
    }

    private static void Quad(Sculpt sculpt, Vector3[] face, Vector3 way, Color color)
    {
        Flat(sculpt, face[0], face[1], face[2], way, color);
        Flat(sculpt, face[0], face[2], face[3], way, color);
    }

    private static void Flat(Sculpt sculpt, Vector3 a, Vector3 b, Vector3 c, Vector3 way, Color color) =>
        sculpt.Face(sculpt.Add(a, way, color), sculpt.Add(b, way, color), sculpt.Add(c, way, color));
}
