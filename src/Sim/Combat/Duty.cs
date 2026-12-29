using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>A military job. The first ones have a place as their target, and the others an entity.</summary>
public enum DutyKind : byte
{
    /// <summary>Hold a place.</summary>
    Defend,

    /// <summary>Walk from point to point, and begin again.</summary>
    Patrol,

    /// <summary>Go to a point, and then hold it.</summary>
    Advance,

    /// <summary>Fight a person of another city until this person falls, runs away or is lost.</summary>
    Attack,

    /// <summary>Stay near a person or a building, and fight only what comes very near.</summary>
    Follow,

    /// <summary>Stay near a person or a building, and fight each enemy around it.</summary>
    Escort,
}

/// <summary>The military job of a person. The person has no other job, but still eats, drinks and sleeps.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Target">The number of the person or the building, or 0 for a place.</param>
/// <param name="Route">The points of the way. For a place, it is one point.</param>
/// <param name="Leg">The next point of a patrol.</param>
/// <param name="Since">The tick of the order.</param>
/// <param name="Seen">The tick when the target was last in sight, or 0 when it never was.</param>
public sealed record Duty(DutyKind Kind, int Target, CellList Route, int Leg, long Since, long Seen);

/// <summary>Gives military jobs, and turns them into small actions when no enemy is near.</summary>
internal static class Duties
{
    public const int MostPoints = 12;

    /// <summary>In sight, in millimetres.</summary>
    private const int Sight = 60_000;

    /// <summary>A person of another city who is out of sight for this time is lost.</summary>
    private const int Lost = 20 * World.TicksPerSecond;

    /// <summary>A target that nobody ever saw is not worth more than a day.</summary>
    private const int Search = Calendar.TicksPerDay;

    /// <summary>Everybody looks for the target at another tick.</summary>
    private const int WatchEvery = 10;
    private const int Beside = 4_000;

    /// <summary>The millimetres of a slow person in a tick, on a way that is not straight.</summary>
    private const int SlowStep = 120;
    private const int Rest = 20;

    public static bool HasPlace(DutyKind kind) => kind < DutyKind.Attack;

    /// <summary>The form of the order. See <see cref="OrderCheck"/>.</summary>
    public static bool IsWell(StartDuty order) => Enum.IsDefined(order.Kind) && order.Route != null && (HasPlace(order.Kind)
        ? order.Target == 0 && (order.Kind == DutyKind.Patrol ? order.Route.Count is >= 2 and <= MostPoints : order.Route.Count == 1)
        : order.Target != 0 && order.Route.Count == 0);

    /// <summary>Gives the job.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">The person.</param>
    /// <param name="order">The order.</param>
    /// <param name="ways">The ways, for an order that needs an answer. The computer sends its people without one: who finds no way waits.</param>
    public static Refusal Start(World world, Entity person, StartDuty order, Ways? ways = null)
    {
        if (!world.TryGet<Citizen>(person, out var citizen))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        var refusal = Target(world, person, order);
        refusal = refusal == Refusal.None && ways != null ? DutyWay.Check(world, ways, order) : refusal;
        if (refusal != Refusal.None)
        {
            return refusal;
        }
        OrderSystem.Stop(world, person);
        world.Remove<Job>(person);
        world.Set(person, new Duty(order.Kind, order.Target, order.Route, 0, world.Now, 0));
        return Refusal.None;
    }

    private static Refusal Target(World world, Entity person, StartDuty order)
    {
        if (HasPlace(order.Kind))
        {
            var land = Placement.TheLand(world);
            return order.Route.Any(cell => !land.Has(cell)) ? Refusal.OutsideTheMap : Refusal.None;
        }
        var target = new Entity(order.Target);
        if (!world.Has<Position>(target))
        {
            return Refusal.Gone;
        }
        if (Sights.IsHidden(world, Ownership.Of(world, person), order.Target))
        {
            return Refusal.NotSeen;
        }
        // Nobody fights a wall: no rule says yet what a weapon does to it.
        return order.Kind == DutyKind.Attack ? Targets.Check(world, person, target)
            : target != person && (world.Has<Citizen>(target) || world.Has<Building>(target)) ? Refusal.None
            : Refusal.WrongPlace;
    }

    public static Refusal End(World world, Entity person)
    {
        if (!world.Has<Duty>(person))
        {
            return Refusal.NoJobs;
        }
        OrderSystem.Stop(world, person);
        return Refusal.None;
    }

    /// <summary>
    /// The soldier defends the place where the body is now. With no job, the soldier would be a civilian, and run from the
    /// other enemies.
    /// </summary>
    internal static void Hold(World world, Entity person) =>
        world.Set(person, new Duty(DutyKind.Defend, 0, new([Cell.Of(world.Get<Position>(person))]), 0, world.Now, 0));

    /// <summary>
    /// The quarrel is over. Who attacked holds the own place now, and a stone in the air falls. Else the city
    /// would begin a new quarrel with no order of the player.
    /// </summary>
    public static void StopAttacks(World world, int city, int other)
    {
        foreach (var (person, duty) in Ownership.All<Duty>(world, city))
        {
            if (duty.Kind == DutyKind.Attack && Ownership.Of(world, new(duty.Target)) == other)
            {
                Hold(world, person);
                // Else the way to the enemy goes on.
                world.Remove<Doing>(person);
            }
        }
        foreach (var (stone, shot) in world.All<Shot>())
        {
            if (shot.City == city)
            {
                world.Destroy(stone);
            }
        }
    }

    /// <summary>The order ends when its target is dead, gone or lost, or when an attacked person runs away.</summary>
    public static bool IsOver(World world, Entity person, Duty duty)
    {
        if (duty.Target == 0 || (world.Now + person.Id) % WatchEvery != 0)
        {
            return false;
        }
        var target = new Entity(duty.Target);
        if (!world.TryGet<Position>(target, out var place) || (duty.Kind == DutyKind.Attack && world.Has<Flight>(target)))
        {
            return true;
        }
        // Everybody knows where the own people and the buildings are.
        if (Ownership.Of(world, target) == Ownership.Of(world, person) || world.Has<Building>(target))
        {
            return false;
        }
        var isHidden = duty.Kind == DutyKind.Attack && FightSystem.IsIndoors(world, place);
        if (Vision.Of(world).HasFog)
        {
            return IsLost(world, person, duty, !isHidden && Sights.Of(world, Ownership.Of(world, person), target) == View.Seen);
        }
        // Who eats, sleeps or fetches a weapon does not look for anybody.
        var isBack = !world.Has<Errand>(person) && !IsAtArms(world, person);
        if (Sees() || (duty.Seen > 0 && !isBack))
        {
            // The time begins after the way back.
            world.Set(person, duty with { Seen = world.Now + (isBack ? 0 : Aim.Apart(world.Get<Position>(person), place) / SlowStep) });
            return false;
        }
        return duty.Seen > 0 ? world.Now - duty.Seen > Lost : world.Now - duty.Since > Search;

        bool Sees() => !isHidden && Reach.Near(world.Get<Position>(person), place, Sight);
    }

    // With fog, the whole city looks for the stranger, and not only the soldier. So a soldier who sleeps gets no more time,
    // and nobody searches for a day: the city saw the stranger when it gave the order.
    private static bool IsLost(World world, Entity person, Duty duty, bool isSeen)
    {
        if (isSeen)
        {
            world.Set(person, duty with { Seen = world.Now });
        }
        return !isSeen && world.Now - Math.Max(duty.Seen, duty.Since) > Lost;
    }

    private static bool IsAtArms(World world, Entity person) => world.TryGet<Doing>(person, out var doing)
        && world.TryGet<Building>(new(doing.Act.Target), out var building) && building.Role == Role.Training;

    /// <summary>The next action of a soldier with no enemy near, or null for a person with no military job.</summary>
    public static Act? Next(World world, Ways ways, Entity person)
    {
        if (!world.TryGet<Duty>(person, out var duty))
        {
            return null;
        }
        if (Arm(world, ways, person) is { } act)
        {
            return act;
        }
        var at = world.Get<Position>(person);
        if (duty.Target != 0)
        {
            var target = new Entity(duty.Target);
            var isThere = !world.TryGet<Position>(target, out var place) || Reach.At(world, at, target)
                || (duty.Kind != DutyKind.Attack && !world.Has<Building>(target) && Reach.Near(at, place, Beside));
            return isThere || !ways.CanComeTo(world, Cell.Of(at), Reach.Goal(world, target)) ? Act.Wait(Rest) : Act.WalkTo(target);
        }
        var post = Post(world, ways, duty.Route[duty.Leg], person);
        if (Reach.Near(at, post, Land.CellSize) || (duty.Kind == DutyKind.Defend && IsAlone(world, person, at, duty.Route[0])))
        {
            if (duty.Kind == DutyKind.Patrol)
            {
                world.Set(person, duty with { Leg = (duty.Leg + 1) % duty.Route.Count });
                return Act.Wait(1);
            }
            if (duty.Kind == DutyKind.Advance)
            {
                world.Set(person, duty with { Kind = DutyKind.Defend });
            }
            return Act.Wait(Rest);
        }
        // A bridge can go away after the order. Then the soldier waits, because only a way on foot leads back to the food.
        if (ways.CanReach(world, Cell.Of(at), Cell.Of(post)))
        {
            return Act.WalkTo(post);
        }
        if (duty.Kind == DutyKind.Patrol)
        {
            // Water or a new house is there. The other points still count.
            world.Set(person, duty with { Leg = (duty.Leg + 1) % duty.Route.Count });
        }
        return Act.Wait(Rest);
    }

    // Who holds the own place does not go to the place of a group. After a fight, this way went through the beaten enemy.
    private static bool IsAlone(World world, Entity person, Position at, Cell point) => Reach.Near(at, point.Center, Land.CellSize)
        && !world.All<Duty>().Any(item => item.Entity.Id < person.Id && Reach.Near(world.Get<Position>(item.Entity), at, Land.CellSize / 2));

    /// <summary>
    /// Each soldier has an own place around the point, so that a group does not stand in one spot. A place in a wall gives
    /// the point itself.
    /// </summary>
    internal static Position Post(World world, Ways ways, Cell point, Entity person)
    {
        var cell = new Cell(point.C + (person.Id * 7 % 5) - 2, point.R + (person.Id * 3 / 5 % 5) - 2);
        var land = Placement.TheLand(world);
        return land.Has(cell) && ways.Cost(world, cell) > 0 && ways.CanReach(world, point, cell)
            ? cell.Center
            : point.Center;
    }

    // First the weapon and then the shield: the best that is free, and of two equal ones the nearest. A city with none fights
    // with what it has.
    private static Act? Arm(World world, Ways ways, Entity person)
    {
        var hands = world.Get<Hands>(person);
        if (hands.Load != Good.None && hands.Weapon == Good.None)
        {
            return Act.Drop(hands.Load, hands.Amount);
        }
        if (hands.Weapon != Good.None && hands.HasShield)
        {
            return null;
        }
        var at = Cell.Of(world.Get<Position>(person));
        var (best, nearest, good) = (default(Entity), (Rank: int.MaxValue, Way: int.MaxValue), Good.None);
        foreach (var (ground, stock) in Ownership.All<Stock>(world, Ownership.Of(world, person)))
        {
            if (world.Get<Building>(ground).Role != Role.Training || !Storage.IsReady(world, ground))
            {
                continue;
            }
            var found = hands.Weapon == Good.None ? GoodKinds.Weapons.FirstOrDefault(arm => stock.Held[arm] > 0) : Good.None;
            found = found == Good.None && !hands.HasShield ? GoodKinds.Shields.FirstOrDefault(arm => stock.Held[arm] > 0) : found;
            if (found == Good.None)
            {
                continue;
            }
            var way = ways.Distance(world, at, Reach.Goal(world, ground));
            var rank = GoodKinds.IsShield(found) ? GoodKinds.Weapons.Length : GoodKinds.Weapons.IndexOf(found);
            if (way < int.MaxValue && (rank, way).CompareTo(nearest) < 0)
            {
                (best, nearest, good) = (ground, (rank, way), found);
            }
        }
        if (best == default)
        {
            return null;
        }
        // The tool leaves the hand for the shield, and the workers find it on the ground.
        return GoodKinds.IsShield(good) && hands.HasTool ? Act.Drop(hands.Tool, 1)
            : ErrandSteps.GoTo(world, ways, person, best) ?? Act.Take(best, good, 1);
    }
}
