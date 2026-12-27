using System.Numerics;

namespace Terra.Play.Herding;

/// <summary>One sheep of the picture.</summary>
public sealed class Sheep
{
    /// <summary>The farthest place from the middle of the flock.</summary>
    private const float Widest = 3.6f;

    // Where it was, and the seconds since then: a short look for one that stops, and a long one for one that goes to and fro.
    private (Vector2 At, float Seconds) _near;
    private (Vector2 At, float Seconds) _far;

    public Vector2 At { get; internal set; }

    /// <summary>The way that it looks.</summary>
    public Vector2 Ahead { get; internal set; } = Vector2.UnitY;

    /// <summary>In metres of a second.</summary>
    public float Speed { get; internal set; }

    /// <summary>The head is down, to eat or to drink.</summary>
    public bool Eats { get; internal set; }

    internal Vector2 Place { get; set; }

    internal float Lag { get; set; }

    internal float Wait { get; set; }

    /// <summary>Where it was before this step.</summary>
    internal Vector2 From { get; set; }

    /// <summary>The seconds that it waits, because it found no way.</summary>
    internal float Stays { get; set; }

    /// <summary>The seconds that it can pass close to the others.</summary>
    internal float Squeezes { get; set; }

    /// <summary>It wants to go to another place.</summary>
    public bool Goes { get; internal set; }

    /// <summary>It lies down in the yard.</summary>
    public bool Rests { get; internal set; }

    /// <summary>The picture says it: an animal that lies or eats does not go before it stands.</summary>
    public bool MayGo { get; set; } = true;

    /// <summary>The number of the point on the way of the flock where it goes, or -1.</summary>
    internal int Point { get; set; } = -1;

    internal static Vector2 Held(Vector2 place) => place.Length() > Widest ? place * (Widest / place.Length()) : place;

    /// <summary>Two that want the same place would push each other for ever, in the middle of a step.</summary>
    /// <param name="middle">The middle of the flock.</param>
    /// <param name="isNear">It is near its place on the grass, so it can take the one where it stands.</param>
    /// <param name="step">The seconds since the last look.</param>
    internal void Look(Vector2 middle, bool isNear, float step)
    {
        (Stays, Squeezes) = (MathF.Max(0, Stays - step), MathF.Max(0, Squeezes - step));
        if (!Goes || !MayGo)
        {
            _near = _far = (At, 0);
            return;
        }
        if (IsHeld(ref _far, 2, 0.8f, step))
        {
            Squeezes = 5;
        }
        if (IsHeld(ref _near, 0.35f, 0.08f, step))
        {
            (Stays, Squeezes, Speed) = (isNear ? 1.5f : 0.6f, 5, 0);
            Place = isNear ? Held(At - middle) : Place;
        }
    }

    private bool IsHeld(ref (Vector2 At, float Seconds) mark, float seconds, float metres, float step)
    {
        mark.Seconds += step;
        if (mark.Seconds < seconds)
        {
            return false;
        }
        var isHeld = Vector2.Distance(mark.At, At) < metres;
        mark = (At, 0);
        return isHeld;
    }
}
