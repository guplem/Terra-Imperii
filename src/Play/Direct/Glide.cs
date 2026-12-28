using System.Numerics;

namespace Terra.Play.Direct;

/// <summary>
/// The way of the camera to a target that walks. The camera learns the speed of the target, so it does not stay behind a
/// fast one. It starts and stops softly. The result does not depend on the time between two pictures, or the target would shake.
/// </summary>
public sealed class Glide
{
    // In parts of the rest for each second. At the highest speed, a person who turns around stays 0.6 m from the middle at most.
    private const float Nearer = 17;
    private const float Learns = 12;

    private Vector2 _target;
    private Vector2 _speed;

    /// <summary>Where the camera looks now.</summary>
    public Vector2 Shown { get; private set; }

    public void Begin(Vector2 shown, Vector2 target) => (Shown, _target, _speed) = (shown, target, Vector2.Zero);

    /// <summary>The target is at another place now, and it did not walk there.</summary>
    public void Move(Vector2 target) => _target = target;

    /// <summary>The next picture, some seconds after the last one.</summary>
    public Vector2 Follow(Vector2 target, float seconds)
    {
        if (seconds <= 0)
        {
            return Shown;
        }

        // The exact answer of: rest' = change - Nearer * rest, and change' = -Learns * change.
        var (near, learned) = (MathF.Exp(-Nearer * seconds), MathF.Exp(-Learns * seconds));
        var speed = (target - _target) / seconds;
        var change = speed - _speed;
        var rest = ((_target - Shown) * near) + (change * ((learned - near) / (Nearer - Learns)));
        (_target, _speed) = (target, speed - (change * learned));
        return Shown = target - rest;
    }
}
