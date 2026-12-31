using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>
/// The automatic fighter. It only chooses: each blow, shield and dodge is an <see cref="Act"/> with the same rules as for a
/// player. It runs before the plan, and it stops all other work of a soldier who sees an enemy.
/// </summary>
public sealed class FightSystem(Ways ways) : ISystem
{
    private const int Sight = 15_000;
    private const int SlingSight = 26_000;

    /// <summary>A sling throws farther than this, but almost never hits there.</summary>
    private const int GoodThrow = 16_000;

    /// <summary>A soldier with a place, a way or a friend to protect does not go farther away from it.</summary>
    private const int Leash = 20_000;
    private const int SelfDefence = 4_000;

    /// <summary>Everybody who fights sees a slinger from here, and goes there. Nobody waits under the stones.</summary>
    private const int Stones = 33_000;

    /// <summary>Nearer than this, the feet go straight and need no search for a way.</summary>
    private const int Straight = 8_000;

    /// <summary>A friend who already fights the same enemy makes this enemy look so much farther.</summary>
    private const int Crowd = 1_500;

    /// <summary>The screen moves a striker by up to this way, so that the weapon meets the body.</summary>
    private const int Slack = 150;
    private const int StepsBack = 6;
    private const int JustNow = 5 * World.TicksPerSecond;
    private const int Elbow = 1_000;

    /// <summary>From the water to the middle of the body of a soldier who waits for a swimmer.</summary>
    private const int Edge = 300;
    private const int Group = 8_000;

    /// <summary>The ticks from the start of a blow until the other person sees it.</summary>
    private const int Reaction = 3;
    private const int GuardTicks = 6;

    /// <summary>A fighter keeps some breath for a dodge.</summary>
    private const int Reserve = 220;

    /// <summary>Between two blows, a fighter looks for the right moment.</summary>
    private const int MostPause = 9;

    /// <param name="Fights">Nobody attacks somebody who only works, except by an order.</param>
    // The side is the open ground from which a soldier walks straight to the body, or null behind walls.
    private sealed record Body(Entity Entity, Position At, Position? Side, bool IsLed, int City, bool Fights);

    public void Tick(World world)
    {
        foreach (var (person, flight) in world.All<Flight>())
        {
            Fear.Step(world, ways, person, flight);
        }
        var duties = world.All<Duty>();
        if (duties.Count == 0)
        {
            return;
        }
        List<(Entity Person, Duty Duty)> soldiers = [];
        foreach (var (person, duty) in duties)
        {
            if (world.Has<Leaving>(person))
            {
                Leave(world, person);
                continue;
            }
            if (Duties.IsOver(world, person, duty))
            {
                Duties.Hold(world, person);
                if (!Fighting.IsBusy(world, person))
                {
                    world.Remove<Doing>(person);
                }
            }
            soldiers.Add((person, world.Get<Duty>(person)));
        }
        // In peace, soldiers cost nothing more.
        if (world.All<War>().Count == 0 && world.All<Aggressor>().Count == 0 && soldiers.All(item => item.Duty.Kind != DutyKind.Attack))
        {
            return;
        }
        Alarm.Spread(world);
        var bodies = Bodies(world);
        var chosen = new Dictionary<int, int>();
        foreach (var (person, duty) in soldiers)
        {
            if (!Fighting.IsBusy(world, person))
            {
                Think(world, person, duty, bodies, chosen);
            }
        }
    }

    /// <summary>
    /// A building protects everybody inside. Somebody whom the player leads, or who fights, is only safe behind real walls: a
    /// roof on posts hides nobody.
    /// </summary>
    internal static bool IsIndoors(World world, Entity person, Position at)
    {
        if (world.Has<Controlled>(person) || world.Has<Duty>(person))
        {
            return Stride.OpenSide(world, at) == null;
        }
        foreach (var (_, building) in world.All<Building>())
        {
            if (!building.Kind.Open && building.Holds(at))
            {
                return true;
            }
        }
        return false;
    }

    private static void Leave(World world, Entity person)
    {
        world.Remove<Duty>(person);
        if (!Fighting.IsBusy(world, person))
        {
            world.Remove<Doing>(person);
        }
    }

    // The adults who stand outside, and the led ones behind a door: a weapon can still go through it. Somebody who runs away is no danger and no target.
    private static List<Body> Bodies(World world)
    {
        List<Body> all = [];
        foreach (var (person, _) in world.All<Needs>())
        {
            var at = world.Get<Position>(person);
            if (Citizens.Body.IsAdult(world.Get<Citizen>(person), world.Now) && !world.Has<Flight>(person)
                && (!IsIndoors(world, person, at) || world.Has<Controlled>(person)))
            {
                var isKnown = world.Has<Controlled>(person) || world.Has<Duty>(person);
                all.Add(new(person, at, isKnown ? Stride.OpenSide(world, at) : at, world.Has<Controlled>(person), Ownership.Of(world, person), world.Has<Duty>(person) || world.Has<Fighter>(person)
                    || world.Has<Controlled>(person) || world.Get<Hands>(person).Weapon != Good.None));
            }
        }
        return all;
    }

    private void Think(World world, Entity person, Duty duty, List<Body> bodies, Dictionary<int, int> chosen)
    {
        if (bodies.Find(body => body.Entity == person) is not { } me)
        {
            return;
        }
        var weapon = Weapons.Of(world.Get<Hands>(person));
        if (Choose(world, me, duty, weapon, bodies, chosen) is not { } foe)
        {
            // The stones can come over water. Nobody must stay there until the end.
            if (world.TryGet<Wound>(person, out var wound) && world.Now - wound.Since < JustNow && Fear.IsAfraid(world, person, 1, 0))
            {
                Fear.Run(world, person);
            }
            return;
        }
        chosen[foe.Entity.Id] = chosen.GetValueOrDefault(foe.Entity.Id) + 1;
        var friends = bodies.Count(body => body.City == me.City && body.Fights && body.Side != null && Reach.Near(body.At, me.At, Group));
        var enemies = bodies.Count(body => body.Fights && body.Side != null && Reach.Near(body.At, me.At, Group) && Targets.IsEnemy(world, me.City, body.Entity));
        if (Fear.IsAfraid(world, person, friends, enemies))
        {
            Fear.Run(world, person);
            return;
        }
        world.Remove<Errand>(person);
        var doing = world.TryGet<Doing>(person, out var now) ? now : null;
        if (ways.IsDeep(world, Cell.Of(me.At)))
        {
            // The hands are busy with the swim, so the fight begins on the other bank.
            if (doing is not { Act.Deed: Deed.Walk })
            {
                ActionRules.Start(world, person, Act.WalkTo(foe.At));
            }
            return;
        }
        // Nobody fights with a log or a loaf in the hands.
        var hands = world.Get<Hands>(person);
        if (hands.Load != Good.None && hands.Weapon == Good.None)
        {
            var drop = Act.Drop(hands.Load, hands.Amount);
            if (doing?.Act != drop)
            {
                ActionRules.Start(world, person, drop);
            }
            return;
        }
        if (foe.At == me.At)
        {
            // A blow needs a direction.
            ActionRules.Start(world, person, Act.StrideTo(me.At with { X = me.At.X + (person.Id > foe.Entity.Id ? Elbow : -Elbow) }));
            return;
        }
        // A blow that comes is more important than all others.
        if (Answer(world, me, bodies) || doing is { Act.Deed: Deed.Guard })
        {
            return;
        }
        var (apart, room) = (Aim.Apart(me.At, foe.At), Elbows.Room(world, person, foe.Entity));
        // Too near, a weapon has no room. Most of the time the fighter strikes all the same: with a step back each time, a
        // shorter weapon would only walk after a longer one, for ever.
        var isTooNear = !weapon.IsThrown && apart < Math.Max(AttackTimes.Nearest(weapon), room) - Slack && world.Random.Next(StepsBack) == 0;
        if (isTooNear || apart > (weapon.IsThrown ? GoodThrow : AttackTimes.Farthest(weapon) + Slack) || !IsFree(world, weapon, me.At, foe))
        {
            Approach(world, me, foe, weapon, apart, doing, bodies);
        }
        else if (Fighting.Breath(world, person) >= Math.Min(weapon.Effort + Reserve, Fighting.MostBreath(world, person)) && world.Random.Next(MostPause) == 0)
        {
            var attack = AttackTimes.Fitting(weapon, Math.Max(apart, room)) is var fitting ? fitting[world.Random.Next(fitting.Length)] : default;
            ActionRules.Start(world, person, Act.Strike(attack, foe.At, foe.Entity));
        }
        else if (doing is not { Act.Deed: Deed.Wait } || doing.Until > world.Now + 1)
        {
            ActionRules.Start(world, person, Act.Wait(1));
        }
    }

    private bool IsFree(World world, Weapon weapon, Position from, Body foe) =>
        weapon.IsThrown ? CombatSystem.CanFly(world, from, foe.At, foe.IsLed) : Targets.CanHit(world, ways, from, foe.At, foe.IsLed);

    private Body? Choose(World world, Body me, Duty duty, Weapon weapon, List<Body> bodies, Dictionary<int, int> chosen)
    {
        var sight = weapon.IsThrown ? SlingSight : Sight;
        // A place holds its soldiers, and so do a way and a friend in danger.
        var leash = Leash + (weapon.IsThrown ? GoodThrow : 0);
        var post = duty.Kind == DutyKind.Defend ? duty.Route[0].Center
            : duty.Kind == DutyKind.Patrol ? OnTheWay(duty, me.At)
            : duty.Kind == DutyKind.Escort && world.TryGet<Position>(new(duty.Target), out var charge) ? charge
            : me.At;
        Body? best = null;
        var least = int.MaxValue;
        foreach (var body in bodies)
        {
            var isTarget = duty.Kind == DutyKind.Attack && body.Entity.Id == duty.Target;
            var range = isTarget ? sight : duty.Kind is DutyKind.Attack or DutyKind.Follow ? SelfDefence : sight;
            var danger = body.Fights && Weapons.Of(world.Get<Hands>(body.Entity)).IsThrown ? Stones : SelfDefence;
            if (body.City == me.City || (!Reach.Near(me.At, body.At, danger) && (!Reach.Near(me.At, body.At, range) || !Reach.Near(post, body.At, leash)))
                || (!isTarget && (!body.Fights || !Targets.IsEnemy(world, me.City, body.Entity))))
            {
                continue;
            }
            var score = Aim.Apart(me.At, body.At) + (Crowd * chosen.GetValueOrDefault(body.Entity.Id)) - (isTarget ? sight : 0);
            var canMeet = body.Side is { } side ? CanCome(world, Cell.Of(me.At), Cell.Of(side))
                : Reach.Near(me.At, body.At, weapon.Reach) && IsFree(world, weapon, me.At, body);
            if (score < least && canMeet)
            {
                (best, least) = (body, score);
            }
        }
        return best;
    }

    // No way on foot ends in deep water, but the banks around a swimmer are places to attack and to wait.
    private bool CanCome(World world, Cell here, Cell foe) => ways.IsDeep(world, foe) && !ways.IsDeep(world, here)
        ? ways.CanReach(world, foe, here)
        : ways.CanComeTo(world, here, foe);

    // The soldier goes to the bank, stands at the edge and faces the swimmer.
    private void WaitAtTheWater(World world, Body me, Body foe, Doing? doing, List<Body> bodies)
    {
        var bank = Bank(world, me, foe, bodies) ?? Cell.Of(me.At);
        if (bank != Cell.Of(me.At))
        {
            if (doing is not { Act: { Deed: Deed.Walk, Place: { } old } } || !Reach.Near(old, bank.Center, Straight / 2))
            {
                ActionRules.Start(world, me.Entity, Act.WalkTo(bank.Center));
            }
            return;
        }
        const int most = (Land.CellSize / 2) - Edge;
        var middle = bank.Center;
        var stand = new Position(Math.Clamp(foe.At.X, middle.X - most, middle.X + most), Math.Clamp(foe.At.Z, middle.Z - most, middle.Z + most));
        if (!Reach.Near(me.At, stand, Edge))
        {
            ActionRules.Start(world, me.Entity, Act.StrideTo(stand));
        }
        else if (doing is not { Act.Deed: Deed.Wait } || doing.Until > world.Now + 1)
        {
            ActionRules.Start(world, me.Entity, Act.Wait(1));
        }
    }

    // The bank where the soldier meets a swimmer. Two friends do not wait in one place.
    private Cell? Bank(World world, Body me, Body foe, List<Body> bodies)
    {
        var here = Cell.Of(me.At);
        return ways.OutOfWater(world, Cell.Of(foe.At))
            .Where(place => ways.CanReach(world, here, place.To)
                && !bodies.Any(body => body.City == me.City && body.Entity.Id < me.Entity.Id && Cell.Of(body.At) == place.To))
            .OrderBy(place => (long)ways.About(world, here, place.To) + (place.Length * SwimRules.Cost / CostMap.Flat))
            .Select(place => (Cell?)place.To).FirstOrDefault();
    }

    // The place of the patrol that is nearest to the soldier.
    private static Position OnTheWay(Duty duty, Position at)
    {
        var from = duty.Route[(duty.Leg + duty.Route.Count - 1) % duty.Route.Count].Center;
        var to = duty.Route[duty.Leg].Center;
        var aim = Aim.From(from, to);
        return aim.Ahead(from, Math.Clamp(CombatSystem.Along(at, aim, from), 0, Aim.Apart(from, to)));
    }

    // One chance for each blow. A trained and quick person sees it more often.
    private static bool Answer(World world, Body me, List<Body> bodies)
    {
        foreach (var body in bodies)
        {
            if (body.City == me.City || !world.TryGet<Doing>(body.Entity, out var doing) || doing.Act.Deed != Deed.Strike
                || world.Now - doing.Since != Reaction || Weapons.Of(world.Get<Hands>(body.Entity)) is not { IsThrown: false } weapon
                || !Reach.Near(me.At, body.At, weapon.Reach + 300) || Aim.From(body.At, doing.Act.Place!).Along(Aim.From(body.At, me.At)) < 700)
            {
                continue;
            }
            var chance = 15 + (Fighting.Level(world, me.Entity) / 20) + (world.Get<Citizen>(me.Entity).Speed / 5);
            if (world.Random.Next(100) >= chance)
            {
                continue;
            }
            if (ActionRules.Start(world, me.Entity, Act.Guard(body.At, GuardTicks)) == Refusal.None)
            {
                return true;
            }
            // Away from the weapon, and a little to one side.
            var back = Aim.From(body.At, me.At);
            var side = world.Random.Next(2) == 0 ? back.Side : back.Side.Back;
            var to = side.Ahead(back.Ahead(me.At, 5_000), 2_500);
            if (ActionRules.Start(world, me.Entity, Act.Dodge(to)) == Refusal.None)
            {
                return true;
            }
        }
        return false;
    }

    private void Approach(World world, Body me, Body foe, Weapon weapon, int apart, Doing? doing, List<Body> bodies)
    {
        if (ways.IsDeep(world, Cell.Of(foe.At)))
        {
            WaitAtTheWater(world, me, foe, doing, bodies);
            return;
        }
        // To a led body, the soldier goes in over the open side of a building too. At that side, the last step is always straight.
        var goal = foe.Side ?? foe.At;
        var isStraight = foe.IsLed
            ? (Stride.IsClear(world, me.At, foe.At) && Targets.IsClear(world, ways, me.At, foe.At, true)) || Reach.Near(me.At, goal, Edge)
            : Targets.IsClear(world, ways, me.At, foe.At);
        if (apart > Straight || !isStraight)
        {
            // The enemy moves, but the way to the old place is good enough for a moment.
            if (doing is not { Act: { Deed: Deed.Walk, Place: { } old } } || !Reach.Near(old, goal, foe.IsLed ? Edge : Straight / 2))
            {
                ActionRules.Start(world, me.Entity, Act.WalkTo(goal));
            }
            return;
        }
        var stand = Aim.From(foe.At, me.At).Ahead(foe.At, weapon.IsThrown ? Straight - 400 : Math.Max(AttackTimes.Stand(weapon), Elbows.Room(world, me.Entity, foe.Entity)));
        // No two friends stand in one place: the one with the higher number goes around.
        if (bodies.Any(body => body.City == me.City && body.Entity.Id < me.Entity.Id && Reach.Near(body.At, me.At, Elbow)))
        {
            var side = Aim.From(me.At, foe.At).Side;
            stand = (me.Entity.Id % 2 == 0 ? side : side.Back).Ahead(stand, 3 * Elbow);
        }
        ActionRules.Start(world, me.Entity, Act.StrideTo(stand) with { Target = foe.IsLed ? foe.Entity.Id : 0 });
    }
}
