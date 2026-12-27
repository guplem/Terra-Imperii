using System.Numerics;

namespace Terra.Play.Life;

/// <summary>How a bird holds itself in one moment of its flight. Angles are radians.</summary>
/// <param name="Place">Where its feet are.</param>
/// <param name="Way">Where it looks, over the ground.</param>
/// <param name="Pitch">How far its body points up.</param>
/// <param name="Roll">How far it leans to the right.</param>
/// <param name="Fold">1 when the wings are closed.</param>
/// <param name="Flare">1 when the legs hang down and the tail is open, to start or to land.</param>
/// <param name="Beat">1 when the wings beat, and 0 when it glides.</param>
public readonly record struct BirdPose(Vector3 Place, Vector3 Way, float Pitch, float Roll, float Fold, float Flare, float Beat);

/// <summary>
/// One flight of one bird from a seat to another one. It goes up steeply, turns in a wide curve, glides in between, and
/// brakes with open wings before it lands. X is east, Y is up and Z is south.
/// </summary>
public sealed class BirdFlight
{
    /// <summary>The wings close this fast after the feet touch the seat.</summary>
    public const float FoldSeconds = 0.28f;

    private const int Parts = 48;
    private const float StartSeconds = 0.7f;
    private const float BrakeSeconds = 1.5f;
    private const float Gravity = 9.8f;
    private const float SteepestUp = 0.9f;
    private const float SteepestDown = -0.45f;

    private readonly Vector3[] _curve;
    private readonly float[] _far = new float[Parts + 1];
    private readonly float _speed;
    private readonly float _rhythm;

    /// <param name="from">The place of its feet now.</param>
    /// <param name="to">The place where it lands.</param>
    /// <param name="side">How far the curve goes to the right (above zero) or to the left, in metres.</param>
    /// <param name="high">How far above both ends the curve goes, in metres.</param>
    /// <param name="speed">In metres in a second.</param>
    /// <param name="rhythm">Any number. Birds with other numbers beat and glide at other moments.</param>
    public BirdFlight(Vector3 from, Vector3 to, float side, float high, float speed, float rhythm)
    {
        var way = Flat(to - from);
        var across = new Vector3(-way.Z, 0, way.X) * side;
        var reach = MathF.Min(Vector3.Distance(from, to) * 0.3f, 14);
        _curve =
        [
            from,
            from + (way * reach * 0.4f) + (across * 0.4f) + new Vector3(0, high, 0),
            to - (way * reach) + across + new Vector3(0, high * 0.8f, 0),
            to,
        ];
        for (var i = 1; i <= Parts; i++)
        {
            _far[i] = _far[i - 1] + Vector3.Distance(At((i - 1f) / Parts), At((float)i / Parts));
        }
        _speed = Math.Clamp(_far[Parts] / ((StartSeconds + BrakeSeconds) * 0.5f), 0.1f, speed);
        _rhythm = rhythm;
        Seconds = (_far[Parts] / _speed) + ((StartSeconds + BrakeSeconds) / 2);
    }

    /// <summary>The time in the air.</summary>
    public float Seconds { get; }

    public BirdPose Pose(float time)
    {
        time = Math.Clamp(time, 0, Seconds + FoldSeconds);
        var part = PartAt(FarAt(MathF.Min(time, Seconds)));
        var way = Tangent(part);
        var left = Seconds - time;
        var land = Smooth(1.0f, 0.25f, left);
        var pitch = MathF.Atan2(way.Y, MathF.Sqrt((way.X * way.X) + (way.Z * way.Z)));
        pitch = float.Lerp(Math.Clamp(pitch, SteepestDown, SteepestUp), 0.75f, land) * Smooth(-FoldSeconds, 0, left) * Smooth(0, StartSeconds / 2, time);
        var fold = MathF.Max(Smooth(0.14f, 0, time), Smooth(0, -FoldSeconds, left));
        var flare = MathF.Max(Smooth(0.6f, 0.2f, time), Smooth(1.1f, 0.5f, left));
        var isOpen = Smooth(0.8f, 1.6f, time) * Smooth(1.0f, 1.6f, left);

        // Some quick beats, then a glide. Between the beats it falls a little, and the beats carry it up again.
        var wave = MathF.Sin((time * 2.3f) + _rhythm);
        var beat = 1 - (Smooth(0.1f, 0.45f, wave) * isOpen);
        var place = At(part) + new Vector3(0, 0.35f * MathF.Cos((time * 2.3f) + _rhythm) * isOpen, 0);
        return new(place, Flat(way), pitch, Lean(part) * isOpen, fold, flare, beat);
    }

    // How far along the curve: faster at first, then at one speed, then slower until it stands.
    private float FarAt(float time)
    {
        var left = Seconds - time;
        return time < StartSeconds && left > BrakeSeconds ? _speed * time * time / (2 * StartSeconds)
            : left < BrakeSeconds ? _far[Parts] - (_speed * left * left / (2 * BrakeSeconds))
            : _speed * (time - (StartSeconds / 2));
    }

    private float PartAt(float far)
    {
        var i = Array.BinarySearch(_far, far);
        i = Math.Clamp(i < 0 ? ~i - 1 : i, 0, Parts - 1);
        return Math.Clamp((i + ((far - _far[i]) / MathF.Max(_far[i + 1] - _far[i], 1e-5f))) / Parts, 0, 1);
    }

    // A bird leans into a turn as much as its speed needs.
    private float Lean(float part)
    {
        const float step = 0.04f;
        var (a, b) = (Flat(Tangent(MathF.Max(part - step, 0))), Flat(Tangent(MathF.Min(part + step, 1))));
        var turn = MathF.Asin(Math.Clamp((a.X * b.Z) - (a.Z * b.X), -1, 1));
        var seconds = 2 * step * _far[Parts] / _speed;
        return Math.Clamp(MathF.Atan(_speed * turn / seconds / Gravity), -0.8f, 0.8f);
    }

    private Vector3 At(float part)
    {
        var one = 1 - part;
        return (_curve[0] * one * one * one) + (_curve[1] * 3 * one * one * part) + (_curve[2] * 3 * one * part * part) + (_curve[3] * part * part * part);
    }

    private Vector3 Tangent(float part)
    {
        var one = 1 - part;
        return ((_curve[1] - _curve[0]) * one * one) + ((_curve[2] - _curve[1]) * 2 * one * part) + ((_curve[3] - _curve[2]) * part * part);
    }

    private static Vector3 Flat(Vector3 way)
    {
        way.Y = 0;
        return way.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(way);
    }

    // From 0 to 1 while the value goes from `from` to `to`. `from` can be the larger one.
    private static float Smooth(float from, float to, float value)
    {
        var part = Math.Clamp((value - from) / (to - from), 0, 1);
        return part * part * (3 - (2 * part));
    }
}
