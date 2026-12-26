using Godot;
using Terra.Game.Goods;
using Terra.Game.Land;

namespace Terra.Game.Transport;

/// <summary>
/// The hand cart, from code: a bed of boards, two poles for the person between them, and two legs that hold the bed level
/// while nobody pulls. Each wheel is its own mesh, because it turns.
/// </summary>
internal static class CartMesh
{
    public const float Radius = 0.45f;

    /// <summary>The hands of the people hold the poles here. `POLE` in `art/people/moves/daily.py` has the same place.</summary>
    public static readonly Vector3 Hand = new(0.30f, 0.80f, 1.36f);

    private const int Sides = 14;
    private static readonly Color Pale = new("c79a62");
    private static readonly Color Wood = new("a87545");
    private static readonly Color Dark = new("77512f");
    private static readonly Color Rope = new("d8c59a");

    public static ArrayMesh Body()
    {
        var half = CartLoad.Hand.Wide / 2;
        var back = CartLoad.Hand.Middle - (CartLoad.Hand.Long / 2);
        var front = CartLoad.Hand.Middle + (CartLoad.Hand.Long / 2);
        var floor = CartLoad.Hand.Floor;
        var sculpt = new Sculpt();
        for (var i = 0; i < 5; i++)
        {
            // The boards have small gaps and two colors, so the eye sees boards and no plate.
            var (from, to) = (-half + (i * CartLoad.Hand.Wide / 5) + 0.005f, -half + ((i + 1) * CartLoad.Hand.Wide / 5) - 0.005f);
            Box(sculpt, new(from, floor - 0.045f, back), new(to, floor, front), i % 2 == 0 ? Pale : Pale.Darkened(0.07f));
        }
        foreach (var side in (float[])[-1, 1])
        {
            foreach (var (low, high) in ((float, float)[])[(0.02f, 0.13f), (0.17f, 0.27f)])
            {
                Box(sculpt, Low(side, half + 0.008f, half + 0.038f, floor + low, back), High(side, half + 0.008f, half + 0.038f, floor + high, front), Wood);
            }
            foreach (var at in (float[])[back + 0.07f, front - 0.07f])
            {
                Box(sculpt, Low(side, half + 0.042f, half + 0.085f, floor - 0.14f, at - 0.03f), High(side, half + 0.042f, half + 0.085f, floor + 0.36f, at + 0.03f), Dark);
            }

            // The long beam below the bed goes on as the pole.
            Vector3[] pole = [new(side * 0.36f, floor - 0.09f, back), new(side * 0.36f, floor - 0.09f, 0.3f), new(side * 0.32f, 0.76f, 1.02f), Hand with { X = side * Hand.X }, new(side * 0.29f, 0.8f, 1.62f)];
            for (var i = 0; i + 1 < pole.Length; i++)
            {
                sculpt.Tube(pole[i], pole[i + 1], 0.036f, i == pole.Length - 2 ? 0.028f : 0.036f, 7, Wood, Wood.Lightened(0.06f));
            }
            GoodMeshes.Disc(sculpt, pole[^1], (pole[^1] - pole[^2]).Normalized(), 0.028f, 7, Pale, Pale);
            GoodMeshes.Disc(sculpt, pole[0], Vector3.Forward, 0.036f, 7, Pale, Pale);
            sculpt.Tube(new(side * 0.33f, 0.7f, 0.9f), new(side * 0.325f, 0.727f, 0.955f), 0.046f, 0.046f, 7, Rope, Rope.Darkened(0.1f));

            // The leg stays over the ground on the way.
            sculpt.Tube(new(side * 0.36f, floor - 0.1f, 0.5f), new(side * 0.36f, 0.03f, 0.54f), 0.03f, 0.026f, 6, Dark, Dark);
        }
        foreach (var z in (float[])[back + 0.015f, front - 0.045f])
        {
            Box(sculpt, new(-half, floor + 0.02f, z), new(half, floor + 0.12f, z + 0.03f), Wood.Darkened(0.05f));
        }
        sculpt.Tube(new(-CartPose.Track - 0.07f, Radius, 0), new(CartPose.Track + 0.07f, Radius, 0), 0.038f, 0.038f, 8, Dark, Dark);
        foreach (var side in (float[])[-1, 1])
        {
            GoodMeshes.Disc(sculpt, new(side * (CartPose.Track + 0.07f), Radius, 0), Vector3.Right * side, 0.038f, 8, Pale, Dark);
            Box(sculpt, new((side * 0.36f) - 0.04f, Radius, -0.07f), new((side * 0.36f) + 0.04f, floor - 0.1f, 0.07f), Dark);
        }
        return sculpt.Build();
    }

    /// <summary>A wheel around zero. It turns around X.</summary>
    public static ArrayMesh Wheel()
    {
        const float inner = Radius - 0.075f;
        const float half = 0.035f;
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
            var color = i % 2 == 0 ? Wood : Wood.Darkened(0.06f);
            var edge = Vector3.Right * half;
            Four((a * Radius) - edge, (b * Radius) - edge, (b * Radius) + edge, (a * Radius) + edge, middle, Dark);
            Four((a * inner) - edge, (b * inner) - edge, (b * inner) + edge, (a * inner) + edge, -middle, color.Darkened(0.15f));
            Four((a * inner) + edge, (b * inner) + edge, (b * Radius) + edge, (a * Radius) + edge, Vector3.Right, color);
            Four((a * inner) - edge, (b * inner) - edge, (b * Radius) - edge, (a * Radius) - edge, Vector3.Left, color);
        }
        for (var i = 0; i < 7; i++)
        {
            var way = Way(i / 7f);
            sculpt.Tube(way * 0.06f, way * (inner + 0.01f), 0.026f, 0.022f, 5, Pale, Pale);
        }
        sculpt.Tube(new(-0.065f, 0, 0), new(0.065f, 0, 0), 0.085f, 0.085f, 9, Dark, Dark);
        GoodMeshes.Disc(sculpt, new(0.065f, 0, 0), Vector3.Right, 0.085f, 9, Wood, Dark);
        GoodMeshes.Disc(sculpt, new(-0.065f, 0, 0), Vector3.Left, 0.085f, 9, Wood, Dark);
        return sculpt.Build();
    }

    private static Vector3 Low(float side, float near, float far, float y, float z) => new(Mathf.Min(side * near, side * far), y, z);

    private static Vector3 High(float side, float near, float far, float y, float z) => new(Mathf.Max(side * near, side * far), y, z);

    // People look below a cart from the ground, so it needs its lower side too.
    internal static void Box(Sculpt sculpt, Vector3 low, Vector3 high, Color color)
    {
        Buildings.Masonry.BoxOf(sculpt, low, high, color);
        var under = color.Darkened(0.25f);
        var (a, b, c, d) = (
            sculpt.Add(low, Vector3.Down, under), sculpt.Add(new(high.X, low.Y, low.Z), Vector3.Down, under),
            sculpt.Add(new(high.X, low.Y, high.Z), Vector3.Down, under), sculpt.Add(new(low.X, low.Y, high.Z), Vector3.Down, under));
        sculpt.Face(a, b, c);
        sculpt.Face(a, c, d);
    }
}
