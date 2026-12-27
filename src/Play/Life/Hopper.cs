using System.Numerics;

namespace Terra.Play.Life;

/// <summary>
/// A small bird that stands on the ground or on a tree. It picks at the ground, looks around, and hops with both feet.
/// X is east and Y is south.
/// </summary>
/// <param name="chance">A random number from 0 to 1.</param>
public sealed class Hopper(Func<float> chance)
{
    /// <summary>The length of one hop, in metres.</summary>
    public const float Hop = 0.24f;

    /// <summary>After so many seconds of <see cref="Stop"/>, it stands still.</summary>
    public const float StopSeconds = 0.36f;

    private const float HopSeconds = 0.17f;
    private const float RestSeconds = 0.09f;
    private const float PeckSeconds = 0.34f;

    private Vector2 _from;
    private Vector2 _to;
    private float _headingFrom;
    private float _headingTo;
    private float _time;
    private float _wait;
    private int _hops;
    private int _pecks;

    public Vector2 At { get; private set; }

    /// <summary>In radians. 0 is east and a quarter of a turn is south.</summary>
    public float Heading { get; private set; }

    /// <summary>The height of its feet above the ground, in shares of the highest point of a hop.</summary>
    public float Lift { get; private set; }

    /// <summary>1 when the beak touches the ground.</summary>
    public float Peck { get; private set; }

    /// <summary>It lands here.</summary>
    public void Land(Vector2 at, float heading)
    {
        (At, Heading, Lift, Peck, _hops, _pecks, _time) = (at, heading, 0, 0, 0, 0, 0);
        (_from, _to, _headingFrom, _headingTo) = (at, at, heading, heading);
        _wait = 0.4f + (chance() * 1.5f);
    }

    /// <param name="seconds">The time since the last call.</param>
    /// <param name="home">The middle of the ground of the flock.</param>
    /// <param name="wide">How far from the middle it goes. 0 for a bird on a tree: it only turns.</param>
    /// <param name="room">Its radius.</param>
    /// <param name="taken">What stands on the ground, and the other birds.</param>
    public void Live(float seconds, Vector2 home, float wide, float room, IReadOnlyList<Round> taken)
    {
        if (IsBusy(seconds))
        {
            if (_hops > 0 && _time > HopSeconds + RestSeconds && --_hops > 0)
            {
                Spring(0, wide > 0, room, taken);
            }
            return;
        }
        _wait -= seconds;
        if (_wait > 0)
        {
            return;
        }
        _wait = wide > 0 ? 0.25f + (chance() * 1.6f) : 1.5f + (chance() * 7);
        _time = 0;
        if (wide > 0 && chance() < 0.5f)
        {
            _pecks = 1 + (int)(chance() * 3);
            return;
        }
        _hops = wide > 0 ? 1 + (int)(chance() * 4) : 1;
        var turn = (chance() - 0.5f) * 2.4f;
        var away = home - At;
        if (wide > 0 && away.LengthSquared() > wide * wide)
        {
            turn = Math.Clamp(MathF.IEEERemainder(MathF.Atan2(away.Y, away.X) - Heading, MathF.Tau), -1.6f, 1.6f);
        }
        Spring(turn, wide > 0, room, taken);
    }

    /// <summary>It heard something: it ends its hop or its bite, and begins nothing new.</summary>
    public void Stop(float seconds)
    {
        if (IsBusy(seconds) && _time > HopSeconds)
        {
            _hops = 0;
        }
        _pecks = Math.Min(_pecks, 1);
    }

    // Moves it in its hop or its bite.
    private bool IsBusy(float seconds)
    {
        _time += seconds;
        if (_hops > 0)
        {
            var part = Math.Clamp(_time / HopSeconds, 0, 1);
            (At, Heading, Lift) = (Vector2.Lerp(_from, _to, part), float.Lerp(_headingFrom, _headingTo, part), 4 * part * (1 - part));
            return true;
        }
        if (_pecks == 0)
        {
            return false;
        }
        Peck = MathF.Pow(MathF.Max(MathF.Sin(MathF.PI * Math.Clamp(_time / PeckSeconds, 0, 1)), 0), 0.7f);
        if (_time > PeckSeconds)
        {
            (_time, Peck) = (0, 0);
            _pecks--;
        }
        return true;
    }

    private void Spring(float turn, bool goes, float room, IReadOnlyList<Round> taken)
    {
        (_time, _from, _to, _headingFrom, _headingTo) = (0, At, At, Heading, Heading + turn);
        if (!goes)
        {
            return;
        }
        var goal = At + (new Vector2(MathF.Cos(_headingTo), MathF.Sin(_headingTo)) * Hop);
        foreach (var round in taken)
        {
            // Something is there. A bird that is already too near may only go away from it.
            if (Vector2.Distance(goal, round.Middle) < MathF.Min(round.Radius + room, Vector2.Distance(At, round.Middle)))
            {
                _hops = 1;
                return;
            }
        }
        _to = goal;
    }
}
