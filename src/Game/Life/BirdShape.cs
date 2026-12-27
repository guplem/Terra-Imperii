using Godot;

namespace Terra.Game.Life;

/// <summary>What makes a thrush different from a gull. Lengths are metres.</summary>
/// <param name="Length">From the beak to the end of the tail.</param>
/// <param name="Span">From one end of the open wings to the other one.</param>
/// <param name="Chord">How wide a wing is at the body.</param>
/// <param name="Slim">0 for a round wing, and 1 for a pointed one that bends back.</param>
internal sealed record BirdKind(float Length, float Span, float Chord, float Slim)
{
    public required Color Back { get; init; }

    public required Color Belly { get; init; }

    public required Color Feathers { get; init; }

    public required Color Tip { get; init; }

    public required Color Tail { get; init; }

    public required Color Beak { get; init; }

    public required Color Legs { get; init; }

    /// <summary>A thrush, a little larger than a real one, so that a player sees it.</summary>
    public static BirdKind Thrush => new(0.42f, 0.74f, 0.16f, 0)
    {
        Back = new("80634b"),
        Belly = new("ecca9c"),
        Feathers = new("67503c"),
        Tip = new("3d3126"),
        Tail = new("5a4534"),
        Beak = new("e8a33c"),
        Legs = new("c98a4a"),
    };

    public static BirdKind Gull => new(0.78f, 1.75f, 0.25f, 1)
    {
        Back = new("c3cad2"),
        Belly = new("ffffff"),
        Feathers = new("b4bcc6"),
        Tip = new("34383f"),
        Tail = new("ffffff"),
        Beak = new("f0b030"),
        Legs = new("e8a860"),
    };

    // The parts of the body are shares of the length.

    /// <summary>The distance from the middle of the body to the shoulder.</summary>
    public float Shoulder => 0.075f * Length;

    /// <summary>The length of one open wing.</summary>
    public float Wing => (Span / 2) - Shoulder;

    /// <summary>The body turns up around this place when it stands.</summary>
    public Vector3 Hip => new Vector3(0, -0.075f, 0.04f) * Length;

    /// <summary>The height of the middle of the body when it stands.</summary>
    public float Stands => 0.25f * Length;
}

/// <summary>The mesh of a bird. `bird.gdshader` moves it, and its marks are here.</summary>
internal static class BirdShape
{
    private const float Wing = 1;
    private const float Leg = 2;
    private const float Tail = 3;
    private const float Head = 4;

    /// <summary>The part of a wing up to its wrist, where it bends.</summary>
    public const float Wrist = 0.42f;

    private static readonly Ring[] Body =
    [
        new(-0.385f, 0.080f, 0.006f, 0.006f, 0.006f), new(-0.375f, 0.082f, 0.036f, 0.034f, 0.032f), new(-0.335f, 0.088f, 0.062f, 0.058f, 0.054f),
        new(-0.285f, 0.084f, 0.070f, 0.064f, 0.064f), new(-0.225f, 0.062f, 0.076f, 0.070f, 0.080f), new(-0.140f, 0.030f, 0.105f, 0.086f, 0.108f),
        new(-0.040f, 0.008f, 0.120f, 0.096f, 0.122f), new(0.070f, 0.002f, 0.106f, 0.088f, 0.102f), new(0.170f, 0.010f, 0.070f, 0.062f, 0.060f),
        new(0.250f, 0.018f, 0.036f, 0.026f, 0.026f), new(0.290f, 0.020f, 0.006f, 0.006f, 0.006f),
    ];

    // The open wing from the shoulder to its end: the part of its length, its front edge and its back edge in chords.
    private static readonly (float Reach, float Front, float Back)[] Open =
    [
        (0, -0.46f, 0.50f), (0.20f, -0.60f, 0.42f), (Wrist, -0.76f, 0.36f), (0.62f, -0.62f, 0.36f), (0.80f, -0.42f, 0.34f), (0.93f, -0.14f, 0.32f), (1, 0.12f, 0.26f),
    ];

    private static readonly float[] Chords = [0, 0.3f, 0.65f, 1];

    public static ArrayMesh Build(BirdKind kind)
    {
        var shape = new Shape();
        var size = kind.Length;
        Color Paint(Vector3 at, float up) => kind.Belly.Lerp(kind.Back, Mathf.SmoothStep(-0.25f, 0.35f, up + (at.Z < -0.2f * size ? 0.25f : 0)));
        var rings = Body.Select(ring => new Ring(ring.Z * size, ring.Y * size, ring.Wide * size, ring.Up * size, ring.Down * size)).ToArray();

        // The head has its own mark, so that it can pick. The shader moves the neck only a little.
        shape.Mark = Head;
        shape.Body(rings, 10, 1, Paint);
        shape.Body([.. ((Ring[])[new(-0.36f, 0.078f, 0.022f, 0.020f, 0.018f), new(-0.42f, 0.074f, 0.013f, 0.012f, 0.010f), new(-0.475f, 0.066f, 0.001f, 0.001f, 0.001f)])
            .Select(ring => new Ring(ring.Z * size, ring.Y * size, ring.Wide * size, ring.Up * size, ring.Down * size))], 5, 1, (_, _) => kind.Beak);
        for (var side = -1; side <= 1; side += 2)
        {
            Eye(shape, new Vector3(side * 0.058f, 0.100f, -0.330f) * size, side, 0.016f * size);
        }
        shape.Mark = Tail;
        MakeTail(shape, kind);
        for (var side = -1; side <= 1; side += 2)
        {
            shape.Mark = Wing;
            MakeWing(shape, kind, rings, side);
            shape.Mark = Leg;
            MakeLeg(shape, kind, side);
        }
        return shape.Build();
    }

    private static void Eye(Shape shape, Vector3 at, int side, float wide)
    {
        var out_ = new Vector3(side, 0.15f, -0.25f).Normalized();
        var (up, along) = (Vector3.Up * wide, new Vector3(0.25f * side, 0, 1).Normalized() * wide);
        var dark = new Color("17120f");
        var middle = shape.Add(at + (out_ * wide * 0.7f), dark);
        int[] rim = [shape.Add(at + up, dark), shape.Add(at + along, dark), shape.Add(at - up, dark), shape.Add(at - along, dark)];
        for (var i = 0; i < 4; i++)
        {
            shape.Face(middle, rim[i], rim[(i + 1) % 4], out_);
        }
    }

    // Closed in the flight, and a fan when the bird starts or lands.
    private static void MakeTail(Shape shape, BirdKind kind)
    {
        const int feathers = 6;
        var size = kind.Length;
        var points = new int[3, feathers + 1];
        for (var j = 0; j <= feathers; j++)
        {
            var side = (j / (feathers / 2f)) - 1;
            for (var i = 0; i < 3; i++)
            {
                var back = i / 2f;
                var arch = 0.012f * (1 - (side * side));
                Vector3 At(float narrow, float wide) => new Vector3(side * Mathf.Lerp(narrow, wide, back), 0.022f + arch - (0.01f * back), Mathf.Lerp(0.19f, 0.525f - (0.05f * side * side * (wide / 0.1f)), back)) * size;
                points[i, j] = shape.Add(At(0.030f, 0.055f), kind.Tail.Lerp(kind.Tip, kind.Slim > 0 ? 0 : back * 0.6f), At(0.034f, 0.150f));
            }
        }
        for (var j = 0; j < feathers; j++)
        {
            shape.Quad(points[0, j], points[1, j], points[1, j + 1], points[0, j + 1], Vector3.Up);
            shape.Quad(points[1, j], points[2, j], points[2, j + 1], points[1, j + 1], Vector3.Up);
        }
    }

    private static void MakeWing(Shape shape, BirdKind kind, Ring[] rings, int side)
    {
        var points = new int[Open.Length, Chords.Length];
        for (var i = 0; i < Open.Length; i++)
        {
            var (reach, front, back) = Open[i];
            var outer = Mathf.Max(reach - Wrist, 0) / (1 - Wrist);
            var (middle, half) = ((front + back) / 2, (back - front) / 2);
            (middle, half) = (middle + (kind.Slim * outer * 0.75f), half * (1 - (kind.Slim * outer * 0.55f)));
            for (var j = 0; j < Chords.Length; j++)
            {
                var chord = Chords[j];
                var arch = Mathf.Sin(chord * Mathf.Pi) * 0.09f * (1 - reach);
                var open = new Vector3(
                    side * (kind.Shoulder + (reach * kind.Wing)),
                    (0.045f * kind.Length) + (arch * kind.Chord),
                    ((middle + (half * ((chord * 2) - 1))) * kind.Chord) - (0.05f * kind.Length));
                var color = kind.Back.Lerp(kind.Feathers, Mathf.SmoothStep(0.25f, 0.6f, chord)).Lerp(kind.Tip, Mathf.SmoothStep(0.62f, 0.95f, reach) * (kind.Slim > 0 ? 1 : 0.4f + (chord * 0.6f)));
                points[i, j] = shape.Add(open, color, Closed(kind, rings, side, reach, chord), reach);
            }
        }
        for (var i = 0; i < Open.Length - 1; i++)
        {
            for (var j = 0; j < Chords.Length - 1; j++)
            {
                shape.Quad(points[i, j], points[i + 1, j], points[i + 1, j + 1], points[i, j + 1], Vector3.Up);
            }
        }
    }

    // The closed wing lies on the side of the body, with its front edge below and its end over the tail.
    private static Vector3 Closed(BirdKind kind, Ring[] rings, int side, float reach, float chord)
    {
        var size = kind.Length;
        var z = Mathf.Lerp(-0.165f, 0.40f + (0.06f * kind.Slim), reach) * size;
        var high = 0.115f * (1 - (reach * reach * 0.85f)) * Mathf.SmoothStep(-0.35f, 0.25f, reach) * size;
        var top = Mathf.Lerp(0.070f, 0.045f, reach) * size;
        var y = top - ((1 - chord) * high);
        var at = 0f;
        while (at < rings.Length - 1 && Shape.Between(rings, at).Z < z)
        {
            at += 0.1f;
        }
        var ring = Shape.Between(rings, Mathf.Min(at, rings.Length - 1.001f));
        var up = (y - ring.Y) / Mathf.Max(y > ring.Y ? ring.Up : ring.Down, 0.001f);
        var x = ring.Wide * Mathf.Sqrt(Mathf.Max(1 - (up * up), 0));
        return new(side * (Mathf.Max(x, 0.028f * size) + (0.012f * size)), y, z);
    }

    private static void MakeLeg(Shape shape, BirdKind kind, int side)
    {
        var size = kind.Length;
        Vector3 Hidden(Vector3 at) => new Vector3(side * 0.035f, -0.085f, 0.10f) + new Vector3(at.X * 0.3f, at.Z * 0.2f, -at.Y * 0.35f) is var place ? place * size : default;
        var hip = new Vector3(side * 0.045f, -0.085f, 0.045f);
        var foot = new Vector3(side * 0.052f, -0.245f, 0.005f);
        int Point(Vector3 at) => shape.Add(Hidden(at - hip), kind.Legs, at * size);
        const float thick = 0.011f;
        var ring = new int[2, 3];
        for (var j = 0; j < 3; j++)
        {
            var turn = Mathf.Tau * j / 3;
            var out_ = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)) * thick;
            (ring[0, j], ring[1, j]) = (Point(hip + (out_ * 1.5f)), Point(foot + out_));
        }
        for (var j = 0; j < 3; j++)
        {
            var turn = Mathf.Tau * (j + 0.5f) / 3;
            shape.Quad(ring[0, j], ring[1, j], ring[1, (j + 1) % 3], ring[0, (j + 1) % 3], new(Mathf.Sin(turn), 0, Mathf.Cos(turn)));
        }
        foreach (var turn in (float[])[-0.5f, 0, 0.5f, Mathf.Pi])
        {
            // Three toes to the front and one to the back.
            var way = new Vector3(Mathf.Sin(turn), 0, -Mathf.Cos(turn));
            var across = new Vector3(way.Z, 0, -way.X) * thick;
            shape.Face(Point(foot + across), Point(foot - across), Point(foot + (way * 0.085f) + new Vector3(0, -0.003f, 0)), Vector3.Up);
        }
    }
}
