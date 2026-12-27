using System.Numerics;

namespace Terra.Play.Build;

/// <summary>
/// The key that turns the building in the hand. A tap turns it by an eighth of a circle. While the key stays down, the
/// building stands still and its front looks to the pointer. All places are in metres: X is east and Y is south.
/// </summary>
public sealed class TurnHand
{
    /// <summary>One tap. Eight sides reach each street, and two taps are a quarter turn.</summary>
    public const int Tap = 45;

    private const float HoldSeconds = 0.2f;

    // Nearer than this to its middle, a pointer does not say a direction.
    private const float Dead = 1.2f;

    // In degrees. The front goes to a good angle from here, and a further movement leaves it.
    private const int Magnet = 4;

    private float? _down;
    private int _before;
    private Vector2 _gap;
    private Vector2 _last;

    /// <summary>The angle of the front, from 0 to 359: 0 is south, and 90 is west.</summary>
    public int Degrees { get; set; }

    /// <summary>The key is down for some time, so the building stands still.</summary>
    public bool IsHolding => _down >= HoldSeconds;

    /// <summary>The key goes down. The building turns at once, because a tap must not feel slow.</summary>
    /// <param name="step">The degrees of a tap. A negative one turns it back.</param>
    public void Press(int step)
    {
        _before = Degrees;
        Turn(step);
        _down = 0;
    }

    /// <summary>One tap with no hold, such as a wheel. An angle between two steps goes to the next one.</summary>
    public void Turn(int step)
    {
        var size = Math.Abs(step);
        var next = step > 0 ? ((Degrees / size) + 1) * size : ((Degrees + size - 1) / size * size) - size;
        Degrees = Whole(next);
    }

    /// <summary>The key goes up. The building stays where it is until the pointer moves again.</summary>
    /// <param name="mouse">The place of the mouse on the land.</param>
    /// <param name="middle">The middle of the building.</param>
    public void LetGo(Vector2 mouse, Vector2 middle)
    {
        if (IsHolding)
        {
            (_gap, _last) = (middle - mouse, mouse);
        }
        _down = null;
    }

    /// <summary>Forgets the key and the distance to the pointer, but not the angle.</summary>
    public void End() => (_down, _gap) = (null, Vector2.Zero);

    /// <summary>The time of one picture. It turns the building to the pointer while the key is down.</summary>
    /// <param name="seconds">The seconds since the last picture.</param>
    /// <param name="mouse">The place of the mouse on the land.</param>
    /// <param name="middle">The middle of the building.</param>
    /// <param name="around">The angles of the houses near it.</param>
    public void Follow(float seconds, Vector2 mouse, Vector2 middle, IEnumerable<int> around)
    {
        var wasHolding = IsHolding;
        _down += seconds;
        if (IsHolding && !wasHolding)
        {
            // It was no tap.
            Degrees = _before;
        }
        if (!IsHolding || Vector2.Distance(mouse, middle) < Dead)
        {
            return;
        }
        var way = mouse - middle;
        var wanted = MathF.Atan2(-way.X, way.Y) * 180 / MathF.PI;
        Degrees = Whole((int)MathF.Round(wanted));
        foreach (var good in around.SelectMany(angle => Enumerable.Range(0, 4).Select(side => angle + (side * 90))).Concat(Enumerable.Range(0, 8).Select(i => i * Tap)))
        {
            if (Math.Abs(MathF.IEEERemainder(wanted - good, 360)) <= Magnet)
            {
                Degrees = Whole(good);
                return;
            }
        }
    }

    /// <summary>Where the building goes for this pointer. After a hold, it comes back to the pointer with its next movements.</summary>
    public Vector2 PlaceFor(Vector2 mouse)
    {
        if (_gap != Vector2.Zero)
        {
            var (length, moved) = (_gap.Length(), Vector2.Distance(mouse, _last));
            _gap = length <= moved ? Vector2.Zero : _gap * ((length - moved) / length);
        }
        _last = mouse;
        return mouse + _gap;
    }

    private static int Whole(int degrees) => ((degrees % 360) + 360) % 360;
}
