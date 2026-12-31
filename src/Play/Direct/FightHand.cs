using System.Numerics;
using Terra.Play.Fights;
using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;

namespace Terra.Play.Direct;

/// <summary>A blow of the body that the player leads.</summary>
/// <param name="Act">For the rules.</param>
/// <param name="From">The body steps here first, so that the weapon meets the other person. It is null for no step.</param>
public sealed record Blow(Act Act, Vector2? From);

/// <summary>
/// What the hands of the player do in a fight: a blow, a throw, the shield and a dodge. The player says only when and in
/// which direction. The game chooses the movement that fits the distance.
/// </summary>
public sealed class FightHand(World world, int person)
{
    /// <summary>In metres.</summary>
    private const float Danger = 7;
    private const float LongestStep = 0.45f;
    private const float Exact = 0.1f;

    /// <summary>The player must look about at the other person: 45 degrees to each side.</summary>
    private const float Wide = 0.707f;
    private const float WideThrow = 0.94f;

    /// <summary>The shield turns when the player looks more than about 25 degrees away from it.</summary>
    private const float Turned = 0.9f;
    private const int GuardTicks = 30;
    private const int Renew = 8;

    private readonly Entity _me = new(person);
    private int _blows;
    private long _lowered = -10;

    /// <summary>The left button is for a blow and not for work: a weapon is in the hand, or an enemy is near.</summary>
    public bool IsReady(Vector2 at) =>
        world.TryGet<Hands>(_me, out var hands) && (hands.Weapon != Good.None || Foes.Nearest(world, _me, at, Danger) is not null);

    /// <summary>In the middle of a blow or a dodge, the feet and the hands do nothing else.</summary>
    public bool IsBusy => Fighting.IsBusy(world, _me);

    public bool HasShield => world.TryGet<Hands>(_me, out var hands) && hands.HasShield;

    public bool HasSling => world.TryGet<Hands>(_me, out var hands) && hands.Weapon == Good.Sling;

    /// <summary>From 0 to 1.</summary>
    public float Breath => world.Has<Citizen>(_me) ? Fighting.Breath(world, _me) / (float)Fighting.FullBreath : 0;

    /// <summary>The next blow, or the text that says why there is none.</summary>
    /// <param name="at">The place of the body on the screen, in metres.</param>
    /// <param name="front">The side where the player looks.</param>
    public (Blow? Blow, string? Reason) Strike(Vector2 at, Vector2 front)
    {
        var weapon = Weapons.Of(world.Get<Hands>(_me));
        var (foe, hasStranger) = InFront(at, front, weapon);
        if (foe is null && hasStranger)
        {
            // The rules let this blow hurt nobody. Only the button "Attack" can begin a fight in peace.
            return (null, "order.no-enemy");
        }
        var place = foe is { } other ? PlaceOf(other) : at + (front * (weapon.IsThrown ? 20 : 1.5f));
        var apart = Vector2.Distance(at, place);
        // Two shields need more room than a cut from the side. Then the blow is a thrust or a cut from above.
        var room = foe is { } enemy && !weapon.IsThrown ? Elbows.Room(world, _me, enemy) : 0;
        var fitting = AttackTimes.Fitting(weapon, Math.Max((int)(apart * 1000), room));
        var attack = fitting[_blows % fitting.Length];
        Vector2? from = null;
        if (foe is not null && !weapon.IsThrown)
        {
            // With no exact step of the player, the weapon would stop before the body or go through it.
            var step = apart - (Math.Max(AttackTimes.Contact(weapon, attack), room) / 1000f);
            step = step < 0 ? Math.Min(0, step + (weapon.Slides / 1000f)) : step;
            from = Math.Abs(step) > Exact && Math.Abs(step) <= LongestStep && apart > 0.05f ? at + (Vector2.Normalize(place - at) * step) : null;
        }
        var act = Act.Strike(attack, Millimetres(place), foe ?? default);
        var reason = ActionRules.Check(world, _me, act, Millimetres(from ?? at));
        if (reason != Refusal.None)
        {
            return (null, $"refusal.{reason}");
        }
        _blows++;
        return (new(act, from), null);
    }

    /// <summary>The order that puts the shield up to this side, or null when it is up there already or cannot go up now.</summary>
    public Act? Guard(Vector2 at, Vector2 front)
    {
        var place = Millimetres(at + (front * 5));
        if (IsBusy || !HasShield)
        {
            return null;
        }
        if (world.TryGet<Doing>(_me, out var doing) && doing.Act.Deed == Deed.Guard && doing.Until - world.Now > Renew
            && Vector2.Dot(Vector2.Normalize(Metres(doing.Act.Place!) - at), front) > Turned)
        {
            return null;
        }
        var act = Act.Guard(place, GuardTicks);
        return ActionRules.Check(world, _me, act, Millimetres(at)) == Refusal.None ? act : null;
    }

    /// <summary>The order that takes the shield down, or null when it is down or on its way down.</summary>
    public Act? Lower()
    {
        if (!IsGuarding || world.Now - _lowered < 3)
        {
            return null;
        }
        _lowered = world.Now;
        return Act.Wait(1);
    }

    /// <summary>In a blow, behind the shield or in a dodge.</summary>
    public bool IsFighting => world.TryGet<Doing>(_me, out var doing) && doing.Act.Deed is Deed.Strike or Deed.Guard or Deed.Dodge;

    public bool IsGuarding => world.TryGet<Doing>(_me, out var doing) && doing.Act.Deed == Deed.Guard;

    /// <summary>A jump where the feet want to go, or back when they stand.</summary>
    public (Act? Act, Refusal Reason) Dodge(Vector2 at, Vector2 way, Vector2 front)
    {
        var side = way.LengthSquared() > 0.01f ? Vector2.Normalize(way) : -front;
        var act = Act.Dodge(Millimetres(at + (side * 5)));
        var reason = IsBusy ? Refusal.OutOfBreath : ActionRules.Check(world, _me, act, Millimetres(at));
        return reason == Refusal.None ? (act, reason) : (null, reason);
    }

    // The nearest open enemy, and if the weapon could also meet somebody who is none.
    private (Entity? Foe, bool HasStranger) InFront(Vector2 at, Vector2 front, Weapon weapon)
    {
        var most = weapon.IsThrown ? weapon.Reach / 1000f : (weapon.Reach / 1000f) + LongestStep;
        var wide = weapon.IsThrown ? WideThrow : Wide;
        var city = Ownership.Of(world, _me);
        var hasStranger = false;
        Entity? best = null;
        var least = float.MaxValue;
        foreach (var (other, citizen) in world.All<Citizen>())
        {
            var way = PlaceOf(other) - at;
            var apart = way.Length();
            if (Ownership.Of(world, other) == city || apart > most || apart < 0.01f || Vector2.Dot(way / apart, front) < wide || !Body.IsAdult(citizen, world.Now)
                || world.Has<Traveller>(other))
            {
                continue;
            }
            if (!Targets.IsEnemy(world, city, other))
            {
                // Behind a house, the player perhaps does not know that somebody is there.
                hasStranger |= CombatSystem.CanFly(world, world.Get<Position>(_me), world.Get<Position>(other), isLed: true);
            }
            else if (apart < least)
            {
                (best, least) = (other, apart);
            }
        }
        return (best, hasStranger);
    }

    private Vector2 PlaceOf(Entity other) => Metres(world.Get<Position>(other));

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private static Position Millimetres(Vector2 at) => new((int)MathF.Round(at.X * 1000), (int)MathF.Round(at.Y * 1000));
}
