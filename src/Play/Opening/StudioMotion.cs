using System.Numerics;

namespace Terra.Play.Opening;

/// <summary>How large and how clear a part is. 1 is at rest.</summary>
public readonly record struct Placed(double Scale, double Alpha);

/// <summary>
/// The movement of the opening: where each part of the logo is at a time. It knows only the time, so a picture can come at any
/// moment. Each part flies to its place, arrives on its note, and then swings for a moment like the bar that was struck.
/// </summary>
public sealed class StudioMotion(StudioLogo logo)
{
    /// <summary>The logo stands still for so long after its last note, and then it goes away.</summary>
    public const double Hold = 1.5;

    public const double Fade = 0.55;

    /// <summary>The names of the pieces in the order of their notes.</summary>
    public static readonly string[] Pieces = ["brow", "left", "right", "band", "dome"];

    /// <summary>How many letters each note of the name brings: tri, u, ni, ty.</summary>
    public static readonly int[] Syllables = [3, 1, 2, 2];

    private static readonly int[] StudiosParts = [3, 4];

    // A letter of the name comes from this far below its place.
    private const double Rise = 440;
    private const double Largest = 1.3;

    private readonly StudioTimes _times = logo.Times;

    /// <summary>The seconds of all.</summary>
    public double Seconds { get; } = logo.Times.End[^1] + Hold + Fade;

    /// <summary>A piece of the symbol, which grows from the middle of the eye.</summary>
    public Placed Piece(int piece, double time)
    {
        var note = _times.Pieces[piece];
        return new(Mix(0.62, 1, Land(time, note, 0.15, 0.16)), Soft(Part(time, note - 0.13, 0.12)));
    }

    /// <summary>How open the eye is, and how much of its length is there.</summary>
    public (double Open, double Wide) Lid(double time)
    {
        var (shut, wake) = (_times.Blink[0], _times.Blink[1]);
        var first = Part(time, _times.Eye - 0.34, 0.34);
        var close = Math.Pow(Part(time, shut - 0.09, 0.09), 2);
        var look = time < shut ? 1 - (0.95 * close) : 0.05 + (0.95 * Math.Pow(Part(time, wake - 0.07, 0.07), 2)) + Ring(time - wake, 0.14);
        return ((Soft(first) + Ring(time - _times.Eye, 0.16)) * look, Mix(0.35, 1, 1 - Math.Pow(1 - Math.Min(1, first * 1.6), 3)));
    }

    /// <summary>How far a letter of the name is below its place. Before its time, it is all below the line.</summary>
    public double Drop(int letter, double time)
    {
        var (part, before) = Find(Syllables, letter);
        return Rise * (1 - Land(time, _times.Name[part] - (before * 0.022), 0.14, 0.07));
    }

    /// <summary>A letter of "Studios", which grows at its place.</summary>
    public Placed Small(int letter, double time)
    {
        var (part, before) = Find(StudiosParts, letter);
        var note = _times.End[part] - (before * 0.016);
        return new(Mix(0.3, 1, Land(time, note, 0.12, 0.16)), Soft(Part(time, note - 0.12, 0.09)));
    }

    /// <summary>What stands in the middle of the picture. The symbol makes room when the name comes.</summary>
    public (double X, double Y, double Zoom) Camera(double time)
    {
        var wake = _times.Blink[1];
        var way = Part(time, wake + 0.02, Math.Max(0.45, _times.Name[0] - wake + 0.1));
        way = way < 0.5 ? 4 * Math.Pow(way, 3) : 1 - (Math.Pow(2 - (2 * way), 3) / 2);
        var (from, to) = (logo.SymbolBox, logo.Box);

        // A very slow way forward keeps the picture alive while the logo stands.
        var push = Mix(0.985, 1.02, Part(time, 0, Seconds));
        return (Mix((from[0] + from[2]) / 2, (to[0] + to[2]) / 2, way), Mix((from[1] + from[3]) / 2, (to[1] + to[3]) / 2, way), Mix(Largest, 1, way) * push);
    }

    /// <summary>The whole logo feels the last note.</summary>
    public double Beat(double time) => 1 + Ring(time - _times.End[^1], 0.022);

    /// <summary>The part of some triangles that is over a line. Three points make one triangle.</summary>
    public static Vector2[] Above(Vector2[] triangles, float line)
    {
        List<Vector2> kept = [];
        List<Vector2> ring = [];
        for (var i = 0; i < triangles.Length; i += 3)
        {
            ring.Clear();
            for (var side = 0; side < 3; side++)
            {
                var (a, b) = (triangles[i + side], triangles[i + ((side + 1) % 3)]);
                if (a.Y <= line)
                {
                    ring.Add(a);
                }
                if (a.Y <= line != b.Y <= line)
                {
                    ring.Add(new(a.X + ((b.X - a.X) * (line - a.Y) / (b.Y - a.Y)), line));
                }
            }
            for (var corner = 2; corner < ring.Count; corner++)
            {
                kept.AddRange([ring[0], ring[corner - 1], ring[corner]]);
            }
        }
        return [.. kept];
    }

    internal static double Soft(double part) => part * part * (3 - (2 * part));

    internal static double Part(double time, double from, double seconds) => Math.Clamp((time - from) / seconds, 0, 1);

    private static double Mix(double a, double b, double part) => a + ((b - a) * part);

    private static double Ring(double time, double size) => time <= 0 ? 0 : size * Math.Exp(-time / 0.095) * Math.Sin(time * 2 * Math.PI / 0.25);

    // It arrives with speed, so the eye sees the stroke that the ear hears.
    private static double Land(double time, double note, double seconds, double over) => time >= note ? 1 + Ring(time - note, over) : Math.Pow(Part(time, note - seconds, seconds), 2);

    // The part of a letter, and how many letters of this part come after it.
    private static (int Part, int Before) Find(int[] counts, int letter)
    {
        var part = 0;
        while (letter >= counts[part])
        {
            letter -= counts[part++];
        }
        return (part, counts[part] - 1 - letter);
    }
}
