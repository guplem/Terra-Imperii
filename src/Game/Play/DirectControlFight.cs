using Godot;
using Terra.Play.Direct;
using Terra.Sim.Actions;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Game.Play;

/// <summary>The fight of the body that the player leads: the left button strikes, the right one holds the shield, and a key jumps aside.</summary>
internal sealed partial class DirectControl
{
    // The rules need a moment to begin a blow. A step before that would cancel it.
    private const float SecondsToBegin = 0.25f;

    private FightHand? _fight;
    private bool _wantsShield;
    private float _toBegin;
    private long _lastWound;

    /// <summary>The left button strikes now, and does not work.</summary>
    public bool IsInFight { get; private set; }

    /// <summary>The hands of a fight, or null when the player leads nobody.</summary>
    public FightHand? FightHand => _lead is null ? null : _fight;

    // The feet stand during a blow and behind the shield.
    private bool Stands => _fight is { } fight && (_toBegin > 0 || fight.IsBusy || (_wantsShield && fight.HasShield));

    private void BeginFight(int person) =>
        (_fight, _wantsShield, _toBegin, IsInFight, _lastWound) = (new(play.World, person), false, 0, false, play.World.Now);

    /// <summary>A blow or a throw. It is false when there is no fight, and then the button works.</summary>
    private bool Strike()
    {
        if (_fight is not { } fight || _lead?.Puppet is not { } puppet || !IsInFight)
        {
            return false;
        }
        if (_toBegin > 0 || fight.IsBusy || puppet.IsWaiting || play.Clock.IsPaused)
        {
            return true;
        }
        var (blow, reason) = fight.Strike(Exact(Place), Exact(_camera.Front));
        if (blow is not null)
        {
            puppet.Do(blow.Act, blow.From);
            _toBegin = SecondsToBegin;
        }
        else if (reason is "refusal.OutOfBreath" or "order.no-enemy")
        {
            play.Say(play.Texts[reason]);
        }
        return true;
    }

    private void Dodge()
    {
        if (_fight is { } fight && _lead?.Puppet is { IsWaiting: false } puppet && _toBegin <= 0 && !play.Clock.IsPaused
            && fight.Dodge(Exact(Place), Exact(Wish()), Exact(_camera.Front)).Act is { } act)
        {
            puppet.Do(act);
            _toBegin = SecondsToBegin;
        }
    }

    // The shield goes down in `KeepFight`: after a short tap, the rules raise it only when the button is already up.
    private void Shield(bool isUp) => _wantsShield = isUp;

    // In each picture, before the body moves.
    private void KeepFight(Puppet puppet, float seconds)
    {
        if (_fight is not { } fight)
        {
            return;
        }
        IsInFight = fight.IsReady(Exact(Place));

        // A blow waits until the rules have the body at its place.
        _toBegin = puppet.IsWaiting ? _toBegin : _toBegin - seconds;
        if (_wantsShield && _toBegin <= 0 && !puppet.IsWaiting && fight.Guard(Exact(Place), Exact(_camera.Front)) is { } guard)
        {
            puppet.Do(guard);
        }
        else if (!_wantsShield && _toBegin <= 0 && !puppet.IsWaiting && fight.Lower() is { } lower)
        {
            play.Clock.Give(new Perform(Person, lower));
        }
        if (play.World.TryGet<Wound>(new(puppet.Person), out var wound) && wound.Since > _lastWound)
        {
            _lastWound = wound.Since;
            _camera.Kick();
        }
    }

    private static System.Numerics.Vector2 Exact(Vector2 at) => new(at.X, at.Y);
}
