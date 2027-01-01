using Godot;
using Terra.Game.Land;

namespace Terra.Game.Goods;

/// <summary>
/// The signs of the tools and of the thin arms. A real handle is a line of one pixel on a button, so here it is thick and
/// short, and the head is large. Stone is gray, and a tool of wood is pale all over.
/// </summary>
internal static partial class GoodSigns
{
    private const float Thick = 0.05f;

    private static readonly Color Grip = new("8a5429");
    private static readonly Color Pale = new("d9a45c");
    private static readonly Color PaleEdge = new("f0cf94");
    private static readonly Color Flint = new("6f7680");
    private static readonly Color FlintEdge = new("c3cad2");
    private static readonly Color Cord = new("f0dcae");
    private static readonly Color Iron = new("35373d");
    private static readonly Color IronEdge = new("8b929b");

    // From the lower left to the upper right.
    private static readonly Transform3D Leaning = new(new Basis(Vector3.Back, -0.62f), new(-0.3f, 0, 0));

    /// <summary>One axe with a broad head of stone.</summary>
    public static void StoneAxe(Sculpt sculpt) => Axe(sculpt, Flint, FlintEdge);

    public static void IronAxe(Sculpt sculpt) => Axe(sculpt, Iron, IronEdge);

    private static void Axe(Sculpt sculpt, Color dark, Color light)
    {
        Lean(sculpt, -0.02f, 0, 1.02f, Grip);
        Head(sculpt, 0.05f, 0.08f, dark, light, [new(-0.06f, 0.82f), new(-0.02f, 0.68f), new(0.2f, 0.62f), new(0.42f, 0.5f), new(0.5f, 0.76f), new(0.42f, 1.02f), new(0.2f, 0.92f), new(-0.02f, 0.94f)]);
        Tie(sculpt, 0.72f, 0.9f);
    }

    /// <summary>A long head with two points across the handle.</summary>
    public static void StonePick(Sculpt sculpt) => Pick(sculpt, Flint, FlintEdge);

    public static void IronPick(Sculpt sculpt) => Pick(sculpt, Iron, IronEdge);

    private static void Pick(Sculpt sculpt, Color dark, Color light)
    {
        Bar(sculpt, new(0, 0, 0), new(0, 0.98f, 0), Thick, Grip);
        Plate(sculpt, 0.05f, 0.1f, dark, light, [new(0, 0.72f), new(0.24f, 0.68f), new(0.56f, 0.46f), new(0.4f, 0.76f), new(0.18f, 0.92f), new(0, 0.95f)]);
        Plate(sculpt, 0.05f, 0.1f, dark, light, [new(0, 0.72f), new(-0.24f, 0.68f), new(-0.56f, 0.46f), new(-0.4f, 0.76f), new(-0.18f, 0.92f), new(0, 0.95f)]);
        foreach (var side in (float[])[-1, 1])
        {
            Bar(sculpt, new(-0.09f * side, 0.7f, 0.08f), new(0.09f * side, 0.96f, 0.08f), 0.026f, Cord);
        }
    }

    /// <summary>A leaf of pale wood, with its broad end down.</summary>
    public static void WoodSpade(Sculpt sculpt) => Spade(sculpt, Pale, PaleEdge);

    public static void IronSpade(Sculpt sculpt) => Spade(sculpt, Iron, IronEdge);

    private static void Spade(Sculpt sculpt, Color dark, Color light)
    {
        Lean(sculpt, 0, 0.4f, 1.12f, Grip.Lightened(0.1f));
        Bar(sculpt, Leaning * new Vector3(-0.14f, 1.12f, 0), Leaning * new Vector3(0.14f, 1.12f, 0), Thick, Grip.Lightened(0.1f));
        Head(sculpt, 0.05f, 0.08f, dark, light, [new(0, 0.58f), new(-0.19f, 0.5f), new(-0.21f, 0.2f), new(-0.1f, 0), new(0, -0.05f), new(0.1f, 0), new(0.21f, 0.2f), new(0.19f, 0.5f)]);
        Bar(sculpt, Leaning * new Vector3(0, 0.1f, 0.07f), Leaning * new Vector3(0, 0.5f, 0.07f), 0.022f, Pale.Darkened(0.25f));
    }

    /// <summary>A hoe and a sickle across each other, all of pale wood.</summary>
    public static void WoodFieldTools(Sculpt sculpt) => FieldTools(sculpt, Pale, PaleEdge, null);

    /// <summary>The same two, with gray stone at the edges.</summary>
    public static void StoneFieldTools(Sculpt sculpt) => FieldTools(sculpt, Flint, FlintEdge, FlintEdge);

    public static void IronFieldTools(Sculpt sculpt) => FieldTools(sculpt, Iron, IronEdge, IronEdge);

    /// <summary>A stone axe and a wooden mallet across each other: tools of all kinds, and not only the axe.</summary>
    public static void CrossedTools(Sculpt sculpt)
    {
        Bar(sculpt, new(0.33f, 0, 0), new(-0.27f, 0.8f, 0), 0.045f, Grip);
        Block(sculpt, new Transform3D(Front * new Basis(Vector3.Back, 0.64f), Front * new Vector3(-0.27f, 0.8f, 0)), new(0.2f, 0.11f, 0.1f), Pale);
        Bar(sculpt, new(-0.33f, 0, 0.1f), new(0.31f, 0.86f, 0.1f), 0.045f, Grip.Lightened(0.15f));
        Plate(sculpt, 0.12f, 0.06f, Flint, FlintEdge, [new(0.16f, 0.78f), new(0.29f, 0.62f), new(0.5f, 0.5f), new(0.52f, 0.68f), new(0.44f, 0.86f), new(0.3f, 0.98f)]);
    }

    /// <summary>One spear for the hunt. The arms of the soldiers are two of them, so nobody takes one for the other.</summary>
    public static void OneSpear(Sculpt sculpt, bool isStone)
    {
        Lean(sculpt, -0.1f, 0, 0.86f, isStone ? Grip : Pale);
        Vector2[] head = isStone ? [new(0, 0.7f), new(0.17f, 0.84f), new(0.12f, 1.0f), new(0, 1.26f), new(-0.12f, 1.0f), new(-0.17f, 0.84f)]
            : [new(-0.055f, 0.8f), new(0.055f, 0.8f), new(0.05f, 0.95f), new(0, 1.22f), new(-0.05f, 0.95f)];
        Head(sculpt, 0.05f, 0.08f, isStone ? Flint : Grip.Darkened(0.35f), isStone ? FlintEdge : Pale, head);
        Tie(sculpt, isStone ? 0.7f : 0.28f, isStone ? 0.84f : 0.46f);
    }

    /// <summary>Two spears across each other. One alone was a thin line.</summary>
    public static void Spears(Sculpt sculpt)
    {
        foreach (var side in (float[])[-1, 1])
        {
            var (near, turn) = (side * 0.05f, new Basis(Vector3.Back, side * 0.6f));
            Vector3 At(float across, float up) => turn * new Vector3(across, up - 0.45f, 0);
            Bar(sculpt, At(0, -0.1f) with { Z = near }, At(0, 0.72f) with { Z = near }, 0.042f, Grip.Lightened(side > 0 ? 0.15f : 0));
            Bar(sculpt, At(0, 0.68f) with { Z = near }, At(0, 0.75f) with { Z = near }, 0.062f, new("b07a2e"));
            Vector2 Flat(float across, float up) => new(At(across, up).X, At(across, up).Y);
            Plate(sculpt, near + 0.03f, 0.06f, new("5f6974"), new("dfe5ea"), [Flat(0, 0.74f), Flat(0.12f, 0.88f), Flat(0, 1.16f), Flat(-0.12f, 0.88f)]);
        }
    }

    /// <summary>Two poles across each other, with points black from the fire and no metal.</summary>
    public static void HardenedSpears(Sculpt sculpt)
    {
        foreach (var side in (float[])[-1, 1])
        {
            var (near, turn) = (side * 0.05f, new Basis(Vector3.Back, side * 0.6f));
            Vector3 At(float up) => (turn * new Vector3(0, up - 0.45f, 0)) with { Z = near };
            Bar(sculpt, At(-0.1f), At(0.84f), 0.05f, Pale.Darkened(side > 0 ? 0 : 0.12f));
            Bar(sculpt, At(0.3f), At(0.46f), 0.066f, Grip);
            Vector2 Flat(float across, float up) => new((turn * new Vector3(across, up - 0.45f, 0)).X, (turn * new Vector3(across, up - 0.45f, 0)).Y);
            Plate(sculpt, near, 0.09f, Grip.Darkened(0.6f), Grip.Darkened(0.35f), [Flat(-0.06f, 0.82f), Flat(0.06f, 0.82f), Flat(0.05f, 0.95f), Flat(0, 1.16f), Flat(-0.05f, 0.95f)]);
        }
    }

    /// <summary>A short broad sword with its point up.</summary>
    public static void Sword(Sculpt sculpt)
    {
        var bronze = new Color("c08a3c");
        Lean(sculpt, 0, 0.02f, 0.3f, Grip);
        Head(sculpt, 0.05f, 0.08f, new("6b7681"), new("e6ebef"), [new(-0.1f, 0.3f), new(0.1f, 0.3f), new(0.1f, 0.94f), new(0, 1.16f), new(-0.1f, 0.94f)]);
        Bar(sculpt, Leaning * new Vector3(-0.21f, 0.31f, 0.02f), Leaning * new Vector3(0.21f, 0.31f, 0.02f), 0.05f, bronze);
        Bar(sculpt, Leaning * new Vector3(-0.05f, 0, 0), Leaning * new Vector3(0.05f, 0, 0), 0.075f, bronze);
    }

    /// <summary>The pocket holds a stone, and its two cords go away to one side. With the cords above it, it looked like a basket.</summary>
    public static void Sling(Sculpt sculpt)
    {
        var (leather, stone) = (new Color("9a5a30"), new Color("aeb4ba"));
        foreach (var (color, cord) in ((Color, Vector2[])[])
            [(leather.Lightened(0.1f), [new(-0.42f, 0.36f), new(-0.3f, 0.66f), new(0, 0.86f), new(0.42f, 0.96f)]), (leather, [new(-0.02f, 0.08f), new(0.2f, 0.26f), new(0.36f, 0.5f), new(0.44f, 0.86f)])])
        {
            for (var i = 1; i < cord.Length; i++)
            {
                Bar(sculpt, new(cord[i - 1].X, cord[i - 1].Y, 0), new(cord[i].X, cord[i].Y, 0), 0.036f, color);
            }
        }
        Bar(sculpt, new(0.38f, 0.98f, 0), new(0.48f, 0.8f, 0), 0.07f, leather.Darkened(0.25f));
        sculpt.Lump(Front * new Vector3(-0.2f, 0.26f, 0.02f), new(0.21f, 0.2f, 0.18f), 2, 0.03f, 5, (_, normal) => (stone.Darkened(0.35f).Lerp(stone.Lightened(0.35f), Mathf.Clamp(0.5f + (normal.Y * 0.6f), 0, 1)), normal, 0));
        Plate(sculpt, 0.24f, 0.4f, leather.Darkened(0.15f), leather.Lightened(0.15f), [new(-0.5f, 0.34f), new(-0.46f, 0.1f), new(-0.26f, -0.04f), new(-0.02f, 0), new(0.06f, 0.12f), new(-0.18f, 0.12f), new(-0.34f, 0.24f), new(-0.38f, 0.4f)]);
    }

    private static void FieldTools(Sculpt sculpt, Color dark, Color light, Color? teeth)
    {
        // The hoe goes to the upper left, behind the sickle.
        Bar(sculpt, new(0.36f, 0, 0), new(-0.3f, 0.98f, 0), Thick * 0.9f, Grip);
        Plate(sculpt, 0.05f, 0.08f, dark, light, [new(-0.24f, 0.99f), new(-0.37f, 0.93f), new(-0.56f, 0.56f), new(-0.34f, 0.5f), new(-0.2f, 0.88f)]);

        // The sickle stands at the right.
        Bar(sculpt, new(-0.3f, 0, 0.1f), new(-0.08f, 0.3f, 0.1f), Thick * 1.1f, Grip.Lightened(0.15f));
        Vector2 At(int i, float wide) => new Vector2(0.2f, 0.56f) + (Vector2.FromAngle(Mathf.DegToRad(222 - (i * 33))) * wide);
        for (var i = 0; i < 7; i++)
        {
            var (from, to) = (1 - (i * 0.07f), 1 - ((i + 1) * 0.07f));
            Plate(sculpt, 0.14f, 0.06f, Pale, PaleEdge, [At(i, 0.4f), At(i + 1, 0.4f), At(i + 1, 0.4f - (0.13f * to)), At(i, 0.4f - (0.13f * from))]);
            if (teeth is { } stone && i is > 0 and < 6)
            {
                Plate(sculpt, 0.15f, 0.06f, stone, stone, [At(i, 0.29f), At(i + 1, 0.29f), At(i + 1, 0.17f)]);
            }
        }
    }

    // A handle through the whole sign. `aside` moves it to the side.
    private static void Lean(Sculpt sculpt, float aside, float from, float to, Color color) =>
        Bar(sculpt, Leaning * new Vector3(aside, from, 0), Leaning * new Vector3(aside, to, 0), Thick, color);

    private static void Head(Sculpt sculpt, float front, float thick, Color dark, Color light, Vector2[] outline) =>
        Plate(sculpt, front, thick, dark, light, [.. outline.Select(point => Leaning * new Vector3(point.X, point.Y, 0)).Select(point => new Vector2(point.X, point.Y))]);

    private static void Tie(Sculpt sculpt, float low, float high)
    {
        foreach (var (from, to) in ((float, float)[])[(low, high), (high, low)])
        {
            Bar(sculpt, Leaning * new Vector3(-0.1f, from, 0.08f), Leaning * new Vector3(0.06f, to, 0.08f), 0.026f, Cord);
        }
    }
}
