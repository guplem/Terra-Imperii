namespace Terra.Play.Gaze;

/// <summary>Why a person looks at another one. A later one wins.</summary>
public enum Interest : byte
{
    None,

    /// <summary>Somebody who comes near.</summary>
    Passer,

    /// <summary>Somebody who talks, or who listens.</summary>
    Talker,

    /// <summary>The body that the player leads.</summary>
    Player,
}

/// <summary>Somebody near, from the body of the person who looks.</summary>
/// <param name="Id">The number of the other person.</param>
/// <param name="Interest">Why the person can look there.</param>
/// <param name="Metres">How far away.</param>
/// <param name="Side">The radians from the front of the body. More than 0 is to the left hand.</param>
/// <param name="LooksHere">The other one looks at this person now.</param>
public readonly record struct Somebody(int Id, Interest Interest, float Metres, float Side, bool LooksHere = false);

/// <summary>
/// Whom one person looks at, and for how long. Nobody stares: each look ends, and then the eyes go back to the way or to
/// the work. It is only a picture, so it can use the time of the screen.
/// </summary>
public sealed class Attention(float chance)
{
    /// <summary>Nobody turns the head for a person who is farther away.</summary>
    public const float Reach = 5.5f;

    // Radians. A look ends later than it begins, so a head does not turn there and back at the border. It also ends some
    // moments after the other one went by, because two walkers are beside each other only for a blink.
    private const float Begins = 1.15f;
    private const float Ends = 2.1f;
    private const float Farther = 1.2f;

    // A person looks only once at somebody who goes by.
    private const float Remembers = 14;

    private float _left;
    private float _rest = chance * 1.5f;
    private float _since = Remembers;
    private int _last;
    private uint _dice = (uint)(chance * (1 << 24)) | 1;

    /// <summary>The number of the person at whom this one looks, or 0.</summary>
    public int Target { get; private set; }

    /// <summary>Why, or None.</summary>
    public Interest Interest { get; private set; }

    /// <summary>`isBusy` is for a person at work, who looks up less and only for a moment.</summary>
    public void Follow(ReadOnlySpan<Somebody> near, float seconds, bool isBusy = false)
    {
        _since += seconds;
        if (Target != 0)
        {
            _left -= seconds;
            if (_left > 0 && StillThere(near))
            {
                return;
            }
            Rest(isBusy);
            return;
        }
        _rest -= seconds;
        if (Best(near) is not { } one || (_rest > 0 && !Answers(one)))
        {
            return;
        }
        (Target, Interest, _last) = (one.Id, one.Interest, one.Id);
        _left = (one.Interest, isBusy) switch
        {
            (Interest.Player, false) => Between(1.6f, 3.2f),
            (Interest.Talker, false) => Between(2.2f, 4.6f),
            (_, false) => Between(1.5f, 2.4f),
            _ => Between(0.8f, 1.2f),
        };
    }

    /// <summary>Forgets the look at once: the person sleeps, fights, or is out of the picture.</summary>
    public void Stop()
    {
        if (Target != 0)
        {
            Rest(false);
        }
    }

    // A person who is looked at looks back, when the last look was at another one.
    private bool Answers(Somebody one) => one.LooksHere && one.Id != _last;

    private void Rest(bool isBusy)
    {
        _rest = Interest switch
        {
            Interest.Talker => Between(0.8f, 2),
            Interest.Player => Between(1.6f, 3.6f),
            _ => Between(1.5f, 4.5f),
        };
        _rest *= isBusy ? 3 : 1;
        (Target, Interest, _since) = (0, Interest.None, 0);
    }

    private bool StillThere(ReadOnlySpan<Somebody> near)
    {
        foreach (var one in near)
        {
            if (one.Id == Target)
            {
                // The one who only went by can begin to talk, and the other way around.
                Interest = one.Interest;
                return one.Metres < Range(one.Interest) * Farther && MathF.Abs(one.Side) < Ends;
            }
        }
        return false;
    }

    private Somebody? Best(ReadOnlySpan<Somebody> near)
    {
        Somebody? best = null;
        foreach (var one in near)
        {
            var isKnown = one.Interest == Interest.Passer && one.Id == _last && _since < Remembers;
            if (isKnown || one.Interest == Interest.None || one.Metres > Range(one.Interest) || MathF.Abs(one.Side) > Begins)
            {
                continue;
            }
            if (best is not { } other || (one.Interest, -one.Metres).CompareTo((other.Interest, -other.Metres)) > 0)
            {
                best = one;
            }
        }
        return best;
    }

    private static float Range(Interest interest) => interest switch
    {
        // Two walkers come nearer by almost five metres in a second. From here, the head still follows when they pass.
        Interest.Passer => Reach,
        Interest.Talker => 5,
        _ => 5.5f,
    };

    // The same person makes the same choices in each game.
    private float Between(float low, float high)
    {
        _dice = (_dice * 1664525) + 1013904223;
        return low + ((high - low) * (_dice >> 8) / (1 << 24));
    }
}
