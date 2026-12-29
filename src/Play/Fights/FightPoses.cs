using System.Numerics;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Play.Fights;

/// <summary>
/// Finds the movement of each fighter from what the rules know. A weapon that meets somebody stops at the body and goes
/// back on its own way, so it never goes through. It remembers a few things of each fighter from picture to picture.
/// </summary>
public sealed class FightPoses(World world)
{
    /// <summary>From the hit of the rules until the weapon of the animation touches the body.</summary>
    private const float Touch = 90;

    // Seconds.
    private const float Raise = 0.3f;
    private const float Lower = 0.4f;
    private const float OnShield = 0.5f;
    private const float Light = 0.6f;
    private const float Heavy = 1.3f;
    private const float Pause = 0.9f;

    /// <summary>In metres. The feet slide by this at most, slowly, in the middle of a blow.</summary>
    private const float MostLean = 0.2f;

    /// <summary>A raised shield is so far before the middle of its body.</summary>
    private const float ShieldAhead = 0.4f;

    /// <summary>The first pictures of the movement have the arm straight, and the blade would be behind the shield.</summary>
    private const float BlockedFrom = 0.08f;
    private const float MostLeanBack = 0.3f;

    /// <summary>The room between two bodies for a weapon that waits and a raised shield.</summary>
    private const float ReadyRoom = 1.2f;
    private const float Alert = 14;
    private const float Still = 0.05f;
    private const float Fast = 1.6f;
    private const float Tick = 1f / World.TicksPerSecond;

    private static readonly FightMove[] Exercises = [FightMove.CutRight, FightMove.CutDown, FightMove.CutLeft, FightMove.Thrust];

    private readonly Dictionary<int, Past> _past = [];

    private enum Outcome : byte
    {
        Air,
        Body,
        Shield,
    }

    /// <summary>The people who are gone need no memory.</summary>
    public void Forget()
    {
        foreach (var gone in _past.Keys.Where(id => !world.Has<Citizen>(new(id))).ToArray())
        {
            _past.Remove(gone);
        }
    }

    /// <summary>The movement, or null for a person who does something else.</summary>
    /// <param name="person">The person.</param>
    /// <param name="tick">The time of the picture, in ticks and parts of a tick.</param>
    /// <param name="at">The place of the body, in metres. Y is south.</param>
    /// <param name="speed">Its movement, in metres of a second.</param>
    public FightPose? Of(Entity person, double tick, Vector2 at, Vector2 speed)
    {
        var doing = world.TryGet<Doing>(person, out var now) ? now : null;
        var isMoving = speed.Length() > Still;
        if (doing?.Act.Deed == Deed.Train)
        {
            return Practice((float)(tick - doing.Since) * Tick, world.Get<Hands>(person));
        }
        if (world.Has<Flight>(person))
        {
            return isMoving ? new(FightMove.Run) : Wounded(person, tick, doing);
        }
        var isFighter = world.Has<Fighter>(person);
        if (!isFighter && !world.Has<Duty>(person) && !world.Has<Controlled>(person) && !world.Has<Wound>(person) && doing?.Act.Deed != Deed.Guard)
        {
            return null;
        }
        // Who is in bed stays there, and work looks like work until the fight begins.
        if (doing?.Act.Deed is Deed.Eat or Deed.Drink or Deed.Sleep || (!isFighter && doing?.Act.Deed is >= Deed.Chop))
        {
            return null;
        }
        var past = _past.TryGetValue(person.Id, out var known) ? known : _past[person.Id] = new();
        switch (doing?.Act.Deed)
        {
            case Deed.Strike:
                return Strike(person, past, doing, tick, at);
            case Deed.Guard:
                return Guard(person, past, doing, tick, at);
            case Deed.Dodge:
                return Dodge(person, doing, tick, at);
        }
        if (!isMoving && Wounded(person, tick, doing) is { } wounded)
        {
            return wounded;
        }
        var enemy = Foes.Nearest(world, person, at, Alert);
        var foe = enemy is { } near ? Metres(world.Get<Position>(near)) : (Vector2?)null;
        if (foe is null && !isFighter)
        {
            return null;
        }
        var face = foe is { } place ? place - at : (Vector2?)null;
        if (!isMoving)
        {
            var since = (float)(tick - past.GuardSeen) * Tick;
            return past.GuardSeen > 0 && since is >= 0 and < Lower ? new(FightMove.LowerShield, since / Lower, face)
                : new(FightMove.Ready, null, face, Back());
        }
        return Way(face, speed);

        // The point of the weapon must not be inside a raised shield while nobody strikes.
        float Back() => enemy is { } other && world.Get<Hands>(person).Weapon != Good.None && IsBehindShield(other, at)
            ? -Math.Clamp(ReadyRoom - face!.Value.Length(), 0, MostLeanBack) : 0;
    }

    // To the enemy, a fighter runs. To the side or back, the eyes stay on the enemy.
    private static FightPose? Way(Vector2? face, Vector2 speed)
    {
        if (face is not { } front || front.LengthSquared() < 0.01f)
        {
            return null;
        }
        var move = Side(front, speed, FightMove.StepFront);
        return move == FightMove.StepFront && speed.Length() > Fast ? new(FightMove.Run) : new(move, null, face);
    }

    private FightPose Strike(Entity person, Past past, Doing doing, double tick, Vector2 at)
    {
        var attack = (Attack)doing.Act.Amount;
        var times = AttackTimes.Of(attack);
        var weapon = Weapons.Of(world.Get<Hands>(person));
        var hitTick = doing.Since + ((times.WindUp + (long)(1000 * Tick) - 1) / (long)(1000 * Tick));
        if (past.Blow != doing.Since)
        {
            (past.Blow, past.Outcome, past.Lean, past.Slip) = (doing.Since, null, 0, 0);
        }
        var time = (float)(tick - doing.Since) * 1000 * Tick;
        var target = new Entity(doing.Act.Target);
        var isThere = world.TryGet<Position>(target, out var place);
        if (past.Outcome is null && isThere && !weapon.IsThrown)
        {
            // Until the hit, both can still move.
            var before = IsBehindShield(target, at) ? ShieldAhead : 0;
            var miss = Vector2.Distance(Metres(place!), at) - before - (AttackTimes.Contact(weapon, attack) / 1000f);
            past.Slip = Math.Clamp(-miss, 0, weapon.Slides / 1000f);
            past.Lean = miss + past.Slip < 0.6f ? Math.Clamp(miss + past.Slip, before > 0 ? -MostLeanBack : -MostLean, MostLean) : 0;
        }
        // A side cut is at the edge of a shield before the rules decide. The shield is up already, so the answer is known.
        if (past.Outcome is null && !weapon.IsThrown && time >= times.WindUp + TouchOf(MoveOf(attack), true) && IsBehindShield(target, at))
        {
            past.Outcome = Outcome.Shield;
        }
        if (past.Outcome is null && world.Now > hitTick)
        {
            past.Outcome = weapon.IsThrown ? Outcome.Air : Met(person, target, hitTick, at, weapon);
        }
        // A cut comes to a shield a little earlier than to the body behind it.
        var contact = times.WindUp + TouchOf(MoveOf(attack), past.Outcome == Outcome.Shield);
        var share = Math.Clamp(time < contact ? time / contact : (times.Total - time) / (times.Total - contact), 0, 1);
        var smooth = share * share * (3 - (2 * share));
        var face = Metres(isThere ? place! : doing.Act.Place!) - at;
        var move = MoveOf(attack);
        FightPose Pose(FightMove which, float progress) => new(which, Math.Clamp(progress, 0, 1), face, past.Lean * smooth, past.Slip * smooth);
        if (time <= contact || past.Outcome is null or Outcome.Air)
        {
            return Pose(move, time / times.Total);
        }
        // After a shield the body stays back, so that the point does not go into it on the way to the next blow.
        return past.Outcome == Outcome.Shield
            ? Pose(FightMove.Blocked, BlockedFrom + ((1 - BlockedFrom) * (time - contact) / (times.Total - contact))) with { Lean = past.Lean }
            : Pose(move, share * contact / times.Total);
    }

    // The rules say it by what they changed in the tick of the hit.
    private Outcome Met(Entity person, Entity target, long hitTick, Vector2 at, Weapon weapon)
    {
        if (target != default && !world.Has<Citizen>(target))
        {
            return Outcome.Body;
        }
        foreach (var (other, fighter) in world.All<Fighter>())
        {
            if (other != person && fighter.At == hitTick && world.TryGet<Doing>(other, out var doing) && doing.Act.Deed == Deed.Guard && IsHere(other))
            {
                return Outcome.Shield;
            }
        }
        return world.All<Wound>().Any(item => item.Component.Since == hitTick && IsHere(item.Entity)) ? Outcome.Body : Outcome.Air;

        bool IsHere(Entity other) => target != default ? other == target : Vector2.Distance(Metres(world.Get<Position>(other)), at) * 1000 <= weapon.Reach;
    }

    // A cut from above has the longest way to the body. A cut from the side meets the edge of a shield first.
    private static float TouchOf(FightMove move, bool isShield) => move switch
    {
        FightMove.CutDown => isShield ? 60 : 115,
        FightMove.CutRight or FightMove.CutLeft => isShield ? -20 : Touch,
        _ => isShield ? 60 : Touch,
    };

    private bool IsBehindShield(Entity target, Vector2 at) => world.TryGet<Doing>(target, out var doing) && doing.Act.Deed == Deed.Guard
        && Metres(world.Get<Position>(target)) is var place && Vector2.Dot(Metres(doing.Act.Place!) - place, at - place) > 0;

    private FightPose Guard(Entity person, Past past, Doing doing, double tick, Vector2 at)
    {
        // The automatic fighter and the player hold the shield with many short orders. The arm goes up only one time.
        if (past.GuardSeen == 0 || tick - past.GuardSeen > 3 || tick < past.GuardSeen)
        {
            past.GuardFrom = doing.Since;
        }
        past.GuardSeen = Math.Max(tick, 0.001);
        var face = Metres(doing.Act.Place!) - at;
        if (world.TryGet<Fighter>(person, out var fighter) && fighter.At > past.GuardFrom && (float)(tick - fighter.At) * Tick is >= 0 and < OnShield and var hit)
        {
            return new(FightMove.ShieldHit, hit / OnShield, face);
        }
        var up = (float)(tick - past.GuardFrom) * Tick;
        return up < Raise ? new(FightMove.RaiseShield, Math.Max(0, up / Raise), face) : new(FightMove.HoldShield, null, face);
    }

    private FightPose Dodge(Entity person, Doing doing, double tick, Vector2 at)
    {
        var way = Metres(doing.Act.Place!) - at;
        var face = FoeNear(person, at) is { } foe ? foe - at : way;
        return new(Side(face, way, FightMove.DodgeFront), Math.Clamp((float)(tick - doing.Since) * 1000 * Tick / AttackTimes.DodgeMilliseconds, 0, 1), face);
    }

    private FightPose? Wounded(Entity person, double tick, Doing? doing)
    {
        if (!world.TryGet<Wound>(person, out var wound) || (doing != null && doing.Act.Deed != Deed.Wait))
        {
            return null;
        }
        var time = ((float)(tick - wound.Since) * Tick) - (Touch / 1000);
        // Only a heavy wound keeps the body busy from its own tick on.
        var isHeavy = world.TryGet<Fighter>(person, out var fighter) && fighter.At == wound.Since && fighter.BusyUntil > wound.Since;
        var lasts = isHeavy ? Heavy : Light;
        return time >= 0 && time < lasts ? new(isHeavy ? FightMove.HeavyWound : FightMove.LightWound, time / lasts) : null;
    }

    // A long weapon needs more time for a blow. With empty hands, it is the sword of wood of the place.
    private static FightPose Practice(float seconds, Hands hands)
    {
        var blow = AttackTimes.Of(hands.Weapon == Good.None ? Attack.CutRight : Weapons.Of(hands).Attacks[0]).Total / 1000f;
        var turn = Math.Max(0, seconds) / (Pause + blow);
        var time = (turn - MathF.Floor(turn)) * (Pause + blow);
        return time < Pause ? new(FightMove.Ready) : new(Exercises[(int)turn % Exercises.Length], (time - Pause) / blow);
    }

    private Vector2? FoeNear(Entity person, Vector2 at) => Foes.Nearest(world, person, at, Alert) is { } foe ? Metres(world.Get<Position>(foe)) : null;

    // The four movements of one kind have the order front, back, left, right.
    private static FightMove Side(Vector2 face, Vector2 way, FightMove front)
    {
        var (ahead, left) = ((face.X * way.X) + (face.Y * way.Y), (face.Y * way.X) - (face.X * way.Y));
        return (FightMove)((int)front + (Math.Abs(ahead) >= Math.Abs(left) ? (ahead >= 0 ? 0 : 1) : left >= 0 ? 2 : 3));
    }

    private static FightMove MoveOf(Attack attack) => attack switch
    {
        Attack.CutRight or Attack.CutRightSpear => FightMove.CutRight,
        Attack.CutLeft or Attack.CutLeftSpear => FightMove.CutLeft,
        Attack.Thrust or Attack.ThrustSpear => FightMove.Thrust,
        // The arm of a slinger goes over the head too.
        _ => FightMove.CutDown,
    };

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);

    private sealed class Past
    {
        public long Blow { get; set; } = -1;

        public Outcome? Outcome { get; set; }

        public float Lean { get; set; }

        public float Slip { get; set; }

        public long GuardFrom { get; set; }

        public double GuardSeen { get; set; }
    }
}
