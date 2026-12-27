namespace Terra.Play.Hearing;

/// <summary>How far the music goes down while a call for the player sounds, such as a horn. All values are in decibels.</summary>
public sealed class MusicDip
{
    /// <summary>The music is almost silent, because the fanfare has its own melody.</summary>
    public const float Fanfare = -32;

    /// <summary>The ear hears this as about half as loud.</summary>
    public const float Horn = -10;

    private const float SecondsDown = 0.5f;
    private const float SecondsBack = 3;

    private readonly List<(double End, float Depth)> _calls = [];
    private double _now;
    private float _level;
    private float _aim;
    private float _speed;

    /// <summary>A call still sounds.</summary>
    public bool IsUnderCall => _calls.Count > 0;

    /// <summary>A call begins to sound now. A soft one needs less room, and a silent one none.</summary>
    /// <param name="seconds">The length of the call.</param>
    /// <param name="depth">How far the music goes down for a call at its full loudness.</param>
    /// <param name="loud">The choice of the player for the sounds, from 0 to 100.</param>
    public void Call(double seconds, float depth, int loud = SoundChoice.Most)
    {
        if (loud > 0)
        {
            _calls.Add((_now + seconds, depth * loud / SoundChoice.Most));
        }
    }

    /// <summary>All calls stopped, for example because another city comes.</summary>
    public void EndCalls() => _calls.Clear();

    /// <summary>Lets the time go on, and gives the change of the loudness: 0 with no call.</summary>
    public float Update(double seconds)
    {
        _now += seconds;
        _calls.RemoveAll(call => call.End <= _now);
        var aim = _calls.Count == 0 ? 0 : _calls.Min(call => call.Depth);
        if (aim != _aim)
        {
            _aim = aim;
            _speed = MathF.Abs(aim - _level) / (aim < _level ? SecondsDown : SecondsBack);
        }
        var step = _speed * (float)seconds;
        _level = _level > aim ? MathF.Max(aim, _level - step) : MathF.Min(aim, _level + step);
        return _level;
    }
}
