using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>
/// The tools as they lie on a rack, from code. Each one is flat, so that the next one can lie on it. The same forms are in
/// the hand, in art/people/bodies/tools.py: a gray head for stone, and one pale board for wood.
/// </summary>
internal static class ToolMeshes
{
    /// <summary>All tools need the same room, so any of them can lie on any rack.</summary>
    public static readonly Vector3 Room = new(1.02f, 0.06f, 0.37f);

    private const float High = 0.028f;

    private static readonly Color Handle = new("a67548");
    private static readonly Color Pale = new("cfa268");
    private static readonly Color Cord = new("e2cd9a");
    private static readonly Color Flint = new("8f887c");
    private static readonly Color Edge = new("c9c3b4");
    private static readonly Color Iron = new("3f4147");
    private static readonly Color Honed = new("8b929b");

    /// <summary>A handle with a broad stone at one side.</summary>
    public static void Axe(Sculpt sculpt) => Axe(sculpt, Flint, Edge);

    public static void IronAxe(Sculpt sculpt) => Axe(sculpt, Iron, Honed);

    private static void Axe(Sculpt sculpt, Color dark, Color light)
    {
        Stick(sculpt, new(-0.46f, 0.1f), new(0.44f, 0.1f));
        Flat(sculpt, dark, light, [new(0.25f, 0.14f), new(0.2f, -0.13f), new(0.32f, -0.17f), new(0.45f, -0.13f), new(0.4f, 0.14f)]);
        Bind(sculpt, new(0.325f, 0.1f));
    }

    /// <summary>A handle with a long stone across it, and a point at each end.</summary>
    public static void Pick(Sculpt sculpt) => Pick(sculpt, Edge, Flint);

    public static void IronPick(Sculpt sculpt) => Pick(sculpt, Honed, Iron);

    private static void Pick(Sculpt sculpt, Color dark, Color light)
    {
        Stick(sculpt, new(-0.46f, 0), new(0.46f, 0));
        Flat(sculpt, dark, light, [new(0.43f, 0), new(0.4f, 0.1f), new(0.27f, 0.18f), new(0.31f, 0.07f), new(0.3f, 0), new(0.31f, -0.07f), new(0.27f, -0.18f), new(0.4f, -0.1f)]);
        Bind(sculpt, new(0.38f, 0));
    }

    /// <summary>One board: a handle and a leaf.</summary>
    public static void Spade(Sculpt sculpt) => Spade(sculpt, Pale, Pale.Lightened(0.15f));

    public static void IronSpade(Sculpt sculpt) => Spade(sculpt, Iron, Honed);

    private static void Spade(Sculpt sculpt, Color dark, Color light)
    {
        Stick(sculpt, new(-0.48f, 0), new(0.16f, 0));
        Stick(sculpt, new(-0.48f, -0.08f), new(-0.48f, 0.08f));
        Flat(sculpt, dark, light, [new(0.12f, 0.03f), new(0.12f, -0.03f), new(0.2f, -0.11f), new(0.38f, -0.11f), new(0.48f, -0.04f), new(0.48f, 0.04f), new(0.38f, 0.11f), new(0.2f, 0.11f)]);
    }

    public static void WoodField(Sculpt sculpt) => Field(sculpt, Pale, Pale.Lightened(0.15f), null);

    public static void StoneField(Sculpt sculpt) => Field(sculpt, Flint, Edge, Edge);

    public static void IronField(Sculpt sculpt) => Field(sculpt, Iron, Honed, Honed);

    // A hoe, and the sickle beside it.
    private static void Field(Sculpt sculpt, Color dark, Color light, Color? teeth)
    {
        Stick(sculpt, new(-0.48f, 0.13f), new(0.44f, 0.13f));
        Flat(sculpt, dark, light, [new(0.37f, 0.14f), new(0.34f, -0.05f), new(0.47f, -0.05f), new(0.46f, 0.14f)]);
        Bind(sculpt, new(0.41f, 0.13f));
        Stick(sculpt, new(-0.45f, -0.06f), new(-0.22f, -0.06f));
        Vector2 At(int i, float wide) => new Vector2(-0.07f, -0.05f) + (Vector2.FromAngle(Mathf.DegToRad(185 + (i * 33))) * new Vector2(0.16f, 0.115f) * wide);
        for (var i = 0; i < 6; i++)
        {
            Flat(sculpt, Pale, Pale, [At(i, 1), At(i + 1, 1), At(i + 1, 0.76f), At(i, 0.76f)]);
            if (teeth is { } stone)
            {
                Flat(sculpt, stone, stone, [At(i, 0.78f), At(i + 1, 0.78f), At(i + 1, 0.52f)]);
            }
        }
    }

    private static void Stick(Sculpt sculpt, Vector2 from, Vector2 to) =>
        sculpt.Tube(new(from.X, High, from.Y), new(to.X, High, to.Y), 0.022f, 0.022f, 6, Handle.Darkened(0.15f), Handle);

    private static void Bind(Sculpt sculpt, Vector2 at) =>
        sculpt.Tube(new(at.X - 0.035f, High, at.Y), new(at.X + 0.035f, High, at.Y), 0.029f, 0.029f, 6, Cord, Cord);

    // A thin plate with two sides and an edge. X goes along the tool, and Y is Z of the ground.
    private static void Flat(Sculpt sculpt, Color dark, Color light, Vector2[] outline)
    {
        const float thick = 0.013f;
        var middle = outline.Aggregate(Vector2.Zero, (sum, point) => sum + point) / outline.Length;
        foreach (var side in (float[])[-1, 1])
        {
            var heart = sculpt.Add(new(middle.X, High + (side * thick), middle.Y), Vector3.Up * side, dark);
            int[] ring = [.. outline.Select(point => sculpt.Add(new(point.X, High + (side * thick), point.Y), Vector3.Up * side, light))];
            for (var i = 0; i < ring.Length; i++)
            {
                Facing(sculpt, Vector3.Up * side, heart, ring[i], ring[(i + 1) % ring.Length]);
            }
        }
        for (var i = 0; i < outline.Length; i++)
        {
            var (from, to) = (outline[i], outline[(i + 1) % outline.Length]);
            var way = new Vector2(to.Y - from.Y, from.X - to.X).Normalized();
            way = way.Dot(((from + to) / 2) - middle) < 0 ? -way : way;
            var away = new Vector3(way.X, 0, way.Y);
            int Corner(Vector2 point, float side) => sculpt.Add(new(point.X, High + (side * thick), point.Y), away, dark);
            var (a, b, c, d) = (Corner(from, -1), Corner(to, -1), Corner(to, 1), Corner(from, 1));
            Facing(sculpt, away, a, b, c);
            Facing(sculpt, away, a, c, d);
        }
    }

    // The card draws only the front, so the order of the corners follows the side.
    private static void Facing(Sculpt sculpt, Vector3 way, int a, int b, int c)
    {
        var (one, two, three) = (sculpt.Points[a], sculpt.Points[b], sculpt.Points[c]);
        if ((two - one).Cross(three - one).Dot(way) < 0)
        {
            sculpt.Face(a, b, c);
        }
        else
        {
            sculpt.Face(a, c, b);
        }
    }
}
