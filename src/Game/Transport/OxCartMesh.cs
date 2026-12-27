using Godot;
using Terra.Game.Goods;
using Terra.Game.Land;

namespace Terra.Game.Transport;

/// <summary>
/// The ox cart of the Romans, from code: a heavy bed on two wheels of thick boards, and one pole between the oxen to the
/// yoke on their necks. Two props hold the bed level while the oxen are away.
/// </summary>
internal static class OxCartMesh
{
    public const float Radius = 0.52f;
    public const float Track = 0.78f;

    /// <summary>From the middle of the pair to the middle of one ox.</summary>
    public const float Pair = 0.49f;

    // The top of the neck of an ox, before the withers: see `art/animals/kinds/cattle.py`.
    private const float Neck = 2.4f + 0.64f;
    private const float NeckHigh = 1.23f;
    private const int Sides = 16;

    public static readonly Bed Bed = new(2.2f, 1.14f, 0.74f, 0, 0.9f, new(4, 1, 3, HasPosts: true));

    private static readonly Color Pale = new("c0935c");
    private static readonly Color Wood = new("9c6b3e");
    private static readonly Color Dark = new("6b4829");
    private static readonly Color Iron = new("5a5552");
    private static readonly Color Rope = new("d8c59a");

    public static ArrayMesh Body()
    {
        var (half, back, front, floor) = (Bed.Wide / 2, -Bed.Long / 2, Bed.Long / 2, Bed.Floor);
        var sculpt = new Sculpt();
        for (var i = 0; i < 6; i++)
        {
            var (from, to) = (-half + (i * Bed.Wide / 6) + 0.006f, -half + ((i + 1) * Bed.Wide / 6) - 0.006f);
            CartMesh.Box(sculpt, new(from, floor - 0.05f, back - (i % 3 * 0.02f)), new(to, floor, front), i % 2 == 0 ? Pale : Pale.Darkened(0.08f));
        }
        foreach (var side in (float[])[-1, 1])
        {
            var (near, far) = (side * (half + 0.01f), side * (half + 0.05f));
            foreach (var (low, high) in ((float, float)[])[(0.0f, 0.17f), (0.22f, 0.36f)])
            {
                CartMesh.Box(sculpt, new(Mathf.Min(near, far), floor + low, back), new(Mathf.Max(near, far), floor + high, front), low == 0 ? Wood : Wood.Lightened(0.05f));
            }
            for (var i = 0; i < 4; i++)
            {
                var z = Mathf.Lerp(back + 0.1f, front - 0.1f, i / 3f);
                sculpt.Tube(new(side * (half + 0.075f), floor - 0.1f, z), new(side * (half + 0.11f), floor + 0.52f, z), 0.03f, 0.024f, 5, Dark, Pale);
            }
            CartMesh.Box(sculpt, new((side * 0.4f) - 0.05f, floor - 0.15f, back), new((side * 0.4f) + 0.05f, floor - 0.05f, front), Dark);
            CartMesh.Box(sculpt, new((side * 0.4f) - 0.06f, Radius - 0.02f, -0.12f), new((side * 0.4f) + 0.06f, floor - 0.12f, 0.12f), Dark);

            // The prop stays over the ground on the way.
            sculpt.Tube(new(side * 0.38f, floor - 0.1f, front - 0.12f), new(side * 0.38f, 0.05f, front - 0.04f), 0.036f, 0.03f, 6, Dark, Dark);
        }
        foreach (var z in (float[])[back + 0.02f, front - 0.06f])
        {
            CartMesh.Box(sculpt, new(-half, floor + 0.02f, z), new(half, floor + (z < 0 ? 0.16f : 0.3f), z + 0.04f), Wood.Darkened(0.05f));
        }
        sculpt.Tube(new(-Track - 0.14f, Radius, 0), new(Track + 0.14f, Radius, 0), 0.055f, 0.055f, 8, Dark, Dark);
        foreach (var side in (float[])[-1, 1])
        {
            GoodMeshes.Disc(sculpt, new(side * (Track + 0.14f), Radius, 0), Vector3.Right * side, 0.055f, 8, Pale, Dark);
        }

        // One thick pole, from below the bed up to the yoke. It rises only between the oxen.
        Vector3[] pole = [new(0, floor - 0.11f, -0.6f), new(0, floor - 0.1f, front), new(0, 0.86f, 2.0f), new(0, NeckHigh + 0.0f, Neck - 0.05f), new(0, NeckHigh + 0.07f, Neck + 0.24f)];
        for (var i = 0; i + 1 < pole.Length; i++)
        {
            sculpt.Tube(pole[i], pole[i + 1], 0.055f - (i * 0.005f), 0.05f - (i * 0.005f), 7, Wood, Wood.Lightened(0.05f));
        }
        GoodMeshes.Disc(sculpt, pole[^1], (pole[^1] - pole[^2]).Normalized(), 0.035f, 7, Pale, Pale);
        Yoke(sculpt);
        return sculpt.Build();
    }

    // The beam goes up over each neck, and a bow of bent wood holds the neck from below.
    private static void Yoke(Sculpt sculpt)
    {
        const int steps = 12;
        const float half = 0.86f;
        static Vector3 Beam(float x) => new(x, NeckHigh + 0.055f + (0.045f * Mathf.Cos((Mathf.Abs(x) - Pair) / Pair * Mathf.Pi)), Neck);
        for (var i = 0; i < steps; i++)
        {
            sculpt.Tube(Beam(Mathf.Lerp(-half, half, i / (float)steps)), Beam(Mathf.Lerp(-half, half, (i + 1) / (float)steps)), 0.05f, 0.05f, 6, Wood, Wood);
        }
        foreach (var side in (float[])[-1, 1])
        {
            GoodMeshes.Disc(sculpt, Beam(side * half), Vector3.Right * side, 0.05f, 6, Pale, Pale);
            const int turns = 8;
            Vector3 Bow(int i)
            {
                var angle = Mathf.Pi * i / turns;
                return new((side * Pair) + (Mathf.Cos(angle) * 0.29f), NeckHigh + 0.03f - (Mathf.Sin(angle) * 0.60f), Neck + (Mathf.Sin(angle) * 0.07f));
            }
            for (var i = 0; i < turns; i++)
            {
                sculpt.Tube(Bow(i), Bow(i + 1), 0.02f, 0.02f, 5, Dark, Dark);
            }
        }
        sculpt.Tube(new(-0.07f, NeckHigh + 0.02f, Neck), new(0.07f, NeckHigh + 0.02f, Neck), 0.08f, 0.08f, 7, Rope, Rope.Darkened(0.1f));
    }

    /// <summary>A wheel of three thick boards around zero, with two bars across them. It turns around X.</summary>
    public static ArrayMesh Wheel()
    {
        const float half = 0.045f;
        var sculpt = new Sculpt();
        static Vector3 Way(float share) => new(0, Mathf.Cos(share * Mathf.Tau), Mathf.Sin(share * Mathf.Tau));
        void Four(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 away, Color color)
        {
            var (p, q, r, s) = (sculpt.Add(a, away, color), sculpt.Add(b, away, color), sculpt.Add(c, away, color), sculpt.Add(d, away, color));
            sculpt.Face(p, q, r);
            sculpt.Face(p, r, s);
        }
        for (var i = 0; i < Sides; i++)
        {
            var (a, b, middle) = (Way((float)i / Sides), Way((float)(i + 1) / Sides), Way((i + 0.5f) / Sides));
            var edge = Vector3.Right * half;
            Four((a * Radius) - edge, (b * Radius) - edge, (b * Radius) + edge, (a * Radius) + edge, middle, Iron);

            // Three boards of other colors, so everybody sees the wheel turn.
            var board = Mathf.Abs(middle.Z) < 0.36f ? Pale : middle.Z > 0 ? Wood : Wood.Darkened(0.1f);
            foreach (var side in (float[])[-1, 1])
            {
                var out_ = Vector3.Right * side;
                var (p, q, r) = (sculpt.Add(out_ * half, out_, board), sculpt.Add((a * Radius) + (out_ * half), out_, board), sculpt.Add((b * Radius) + (out_ * half), out_, board));
                sculpt.Face(p, q, r);
            }
        }
        foreach (var side in (float[])[-1, 1])
        {
            foreach (var y in (float[])[-0.24f, 0.24f])
            {
                CartMesh.Box(sculpt, new((side * 0.06f) - 0.02f, y - 0.04f, -0.42f), new((side * 0.06f) + 0.02f, y + 0.04f, 0.42f), Dark);
            }
            GoodMeshes.Disc(sculpt, new(side * 0.1f, 0, 0), Vector3.Right * side, 0.1f, 9, Dark, Dark);
        }
        sculpt.Tube(new(-0.1f, 0, 0), new(0.1f, 0, 0), 0.1f, 0.1f, 9, Dark, Dark);
        return sculpt.Build();
    }
}
