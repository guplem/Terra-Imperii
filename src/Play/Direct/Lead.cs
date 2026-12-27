using Terra.Play.Stories;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Orders;

namespace Terra.Play.Direct;

/// <summary>
/// The time in which the player is one of the people, from the first order to the last one. The clock runs at the normal
/// speed, and afterwards it does what it did before.
/// </summary>
public sealed class Lead
{
    private readonly GameClock _clock;
    private readonly Texts _texts;
    private readonly (int Speed, bool IsPaused) _before;

    public Lead(GameClock clock, Texts texts, int person)
    {
        (_clock, _texts, _before) = (clock, texts, (clock.Speed, clock.IsPaused));
        (Puppet, Work) = (new(clock.Shown, person), new(clock.Shown, texts, person));
        Name = PersonWords.Name(clock.Shown, texts, person);
        (clock.Speed, clock.IsPaused) = (1, false);
        clock.Give(new TakeControl(person));
    }

    public Puppet Puppet { get; }

    public Handwork Work { get; }

    public string Name { get; }

    /// <summary>The person died or went away.</summary>
    public bool IsOver => !_clock.Shown.Has<Citizen>(new(Puppet.Person));

    /// <summary>Gives the body back. The answer is the message for the player.</summary>
    public string End()
    {
        var isOver = IsOver;
        if (!isOver)
        {
            _clock.Give(new ReleaseControl(Puppet.Person));
        }
        (_clock.Speed, _clock.IsPaused) = _before;
        return isOver && Death() is { } death ? _texts["control.died", death] : _texts[isOver ? "control.gone" : "control.left", Name];
    }

    // Who went away for ever has no grave.
    private string? Death() => _clock.Shown.All<Grave>().Where(item => item.Component.Name.Id == Puppet.Person)
        .Select(item => StoryWords.EndOf(_clock.Shown, _texts, item.Entity.Id)).LastOrDefault();
}
