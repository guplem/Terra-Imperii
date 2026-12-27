namespace Terra.Play.Orders;

/// <summary>What the player could click now. A new place on bare ground is the same question, but it needs a new answer.</summary>
/// <param name="Target">The thing below the pointer, or 0.</param>
/// <param name="Cell">The cell of the ground, for an answer that depends on it.</param>
/// <param name="Selection">The version of the selection.</param>
/// <param name="Way">What a click means now, such as an attack.</param>
public readonly record struct Question(int Target, Sim.Terrain.Cell Cell, int Selection, int Way)
{
    /// <summary>The words can stay on the screen while only the ground moves below the pointer.</summary>
    internal bool IsSameThing(Question other) => (Target, Selection, Way) == (other.Target, other.Selection, other.Way);
}

/// <summary>
/// Decides when the words of a right click come, and how often the rules must answer. An answer reads all trees and goods,
/// so it comes at most five times in a second. The words wait a moment, so nothing flickers while the pointer passes.
/// </summary>
public sealed class Preview<T>
    where T : class
{
    /// <summary>The pointer rests for this time, in seconds, before the words come.</summary>
    public const double Rest = 0.15;

    /// <summary>In a crowd, one thing after another passes below the pointer. Then the words wait longer, so they do not flicker.</summary>
    public const double RestInCrowd = 0.4;

    /// <summary>Two changes of the thing in this time are a crowd.</summary>
    public const double Crowd = 1.2;

    /// <summary>The least time between two answers.</summary>
    public const double Pause = 0.2;

    /// <summary>The city goes on below a pointer that stands still, so the same question needs a new answer now and then.</summary>
    public const double Old = 1;

    private Question? _question;
    private Question _answered;
    private double _since;
    private double _before = double.NegativeInfinity;
    private double _rest = Rest;
    private double _asked = double.NegativeInfinity;
    private bool _isUsed;

    /// <summary>The words of this moment, or null.</summary>
    public T? Shown { get; private set; }

    /// <summary>One picture of the game.</summary>
    /// <param name="question">What is below the pointer, or null when a click has nothing to do with people.</param>
    /// <param name="now">The time in seconds.</param>
    /// <param name="ask">The rules. It is the same function as for the click.</param>
    public T? Look(Question? question, double now, Func<T?> ask)
    {
        // Bare ground is one large thing, so after a click there another cell is new.
        if (question is not { } next || _question is not { } before || !next.IsSameThing(before) || (_isUsed && next.Target == 0 && next.Cell != before.Cell))
        {
            if (question is not null)
            {
                _rest = now - _before < Crowd ? RestInCrowd : Rest;
                _before = _since;
            }
            (_question, _since, _isUsed, Shown) = (question, question is null && _question is null ? _since : now, false, null);
            return null;
        }
        _question = next;
        if (_isUsed || now - _since < _rest)
        {
            return null;
        }
        var isOld = Shown is null || _answered != next || now - _asked >= Old;
        if (isOld && now - _asked >= Pause)
        {
            (Shown, _answered, _asked) = (ask(), next, now);
        }
        return Shown;
    }

    /// <summary>The player clicked. The answer of the click speaks now, until the pointer goes to another thing.</summary>
    public void Use() => (_isUsed, Shown) = (true, null);
}
