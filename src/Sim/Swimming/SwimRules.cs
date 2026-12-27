using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Swimming;

/// <summary>A part of the walk to the goal goes straight through deep water.</summary>
/// <param name="Goal">The end of the whole walk.</param>
/// <param name="From">The cell on the first bank, or the cell in the water where this swim began.</param>
/// <param name="To">The cell on the other bank.</param>
/// <param name="IsOnTheWay">The person left the first bank. Before that, the person walks to it.</param>
public sealed record Swim(Cell Goal, Cell From, Cell To, bool IsOnTheWay);

/// <summary>
/// Who swims, where and how fast. The search for a way knows only the ways on foot. Here a person compares one of them with
/// a swim, once at the start of a walk. So a swim needs no second map, and every errand still has a way back with a load.
/// </summary>
public static class SwimRules
{
    /// <summary>The cost of a cell of deep water. A walk over grass costs 10, so a swim is four times slower.</summary>
    public const int Cost = 40;

    /// <summary>A younger child does not swim.</summary>
    public const int LeastAge = 8;

    /// <summary>Nobody likes to be wet: a person walks 100 metres more to stay dry.</summary>
    private const int Dislike = 500;

    /// <summary>In winter, the way around must be this many times worse.</summary>
    private const int WinterDislike = 4;

    /// <summary>In winter, a person with less warmth stays out of the water.</summary>
    private const int WarmEnough = 700;

    private const int Hurt = Needs.Full / 2;

    // The straight line chooses the places to measure.
    private const int Measured = 4;

    /// <summary>The body is in water that is too deep to stand in, and not on a bridge over it.</summary>
    public static bool IsInDeepWater(World world, Position at)
    {
        var cell = Cell.Of(at);
        if (!Placement.TheLand(world).IsDeep(cell.C, cell.R))
        {
            return false;
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Kind.Deck != null && building.Covers(cell) && !world.Has<Site>(entity))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Says if this body can swim. A load needs dry feet, and a shield pulls the body down. A tool or a weapon goes on the
    /// belt.
    /// </summary>
    public static Refusal Check(World world, Entity person)
    {
        var hands = world.Get<Hands>(person);
        return Carriers.Led(world, person) != null || world.Has<Homes.Basket>(person) || hands.HasShield || (hands.Load != Good.None && hands.Weapon == Good.None) ? Refusal.TooHeavyToSwim
            : Body.Age(world.Get<Citizen>(person), world.Now) < LeastAge ? Refusal.TooYoung
            : Refusal.None;
    }

    /// <summary>This person comes to the goal on foot, or with a swim. Work and needs ask only for the way on foot.</summary>
    public static bool CanReach(World world, Ways ways, Entity person, Cell goal) =>
        ways.CanReach(world, Cell.Of(world.Get<Position>(person)), goal)
        || (Check(world, person) == Refusal.None && Over(world, ways, Cell.Of(world.Get<Position>(person)), goal, false) != null);

    /// <summary>The cost of the ground or of the water under this person. A higher cost is a slower step.</summary>
    internal static int CostAt(World world, Ways ways, Entity person, Cell at)
    {
        var cost = ways.Ease(world, at);
        return cost > 0 ? cost
            : !ways.IsDeep(world, at) ? CostMap.Flat
            : world.TryGet<Needs>(person, out var needs) && needs.Health < Hurt ? Cost * 3 / 2
            : Cost;
    }

    /// <summary>The swim of the walk to this goal, or null when the person goes the whole way on foot.</summary>
    internal static Swim? On(World world, Ways ways, Entity person, Cell here, Cell goal)
    {
        var isIn = ways.IsDeep(world, here);
        if (world.TryGet<Swim>(person, out var swim))
        {
            // A new building can stand at the end of the swim.
            if (swim.Goal == goal && ways.Cost(world, swim.To) > 0 && (isIn || here != swim.To))
            {
                return swim;
            }
            world.Remove<Swim>(person);
        }
        if (isIn)
        {
            return Keep(world, person, Out(world, ways, here, goal));
        }

        // A person compares only at the start of a walk: the first step gives it a waypoint.
        var isOnFoot = ways.CanReach(world, here, goal);
        return (isOnFoot && ((world.TryGet<Waypoint>(person, out var known) && known.Goal == goal) || !Wants(world, person)))
            || Check(world, person) != Refusal.None
            ? null
            : Keep(world, person, Over(world, ways, here, goal, isOnFoot));
    }

    private static Swim? Keep(World world, Entity person, Swim? swim)
    {
        if (swim != null)
        {
            world.Set(person, swim);
        }
        return swim;
    }

    // Only a person with something to do gets wet for a shorter way. Nobody swims for a stroll or in the good clothes. A
    // patrol goes for ever, so it takes the ford.
    private static bool Wants(World world, Entity person) =>
        (world.Has<Errand>(person) || world.Has<Stay>(person) || (world.TryGet<Duty>(person, out var duty) && duty.Kind != DutyKind.Patrol) || world.Has<Flight>(person))
        && (!Clock.IsWinter(world.Now) || !world.TryGet<Needs>(person, out var needs) || needs.Warmth >= WarmEnough);

    // From one bank to the other one.
    private static Swim? Over(World world, Ways ways, Cell here, Cell goal, bool isOnFoot)
    {
        var least = isOnFoot ? ways.About(world, here, goal) : FlowField.NoWay;
        var dislike = Clock.IsWinter(world.Now) ? WinterDislike : 1;
        if (least <= Dislike * dislike)
        {
            return null;
        }
        List<(int Cost, int Water, SwimPlace Place)> places = [];
        foreach (var place in ways.Swims(world))
        {
            var water = (Dislike + (place.Length * Cost / CostMap.Flat)) * dislike;
            var line = CostMap.Straight(here, place.From) + water;

            // A field or a building can stand on a bank, and a bridge over the water.
            if (line + CostMap.Straight(place.To, goal) < least && ways.IsClear(world, place)
                && ways.About(world, place.To, goal) is < FlowField.NoWay and var rest && line + rest < least)
            {
                places.Add((line + rest, water + rest, place));
            }
        }
        Swim? best = null;
        foreach (var (_, water, place) in places.OrderBy(item => item.Cost).Take(Measured))
        {
            if (ways.About(world, here, place.From) is < FlowField.NoWay and var walk && walk + water < least)
            {
                (least, best) = (walk + water, new(goal, place.From, place.To, false));
            }
        }
        return best;
    }

    // From the water to the bank that is best for the goal. Without a way to the goal, any bank is good.
    private static Swim? Out(World world, Ways ways, Cell here, Cell goal)
    {
        Swim? best = null;
        var least = long.MaxValue;
        foreach (var place in ways.OutOfWater(world, here))
        {
            var cost = (place.Length * (long)Cost / CostMap.Flat) + ways.About(world, place.To, goal);
            if (cost < least)
            {
                (least, best) = (cost, new(goal, here, place.To, true));
            }
        }
        return best;
    }

    /// <summary>
    /// What a free person must do before anything else: leave the water, or swim home from a place with no way on foot.
    /// </summary>
    internal static Act? First(World world, Ways ways, Entity person)
    {
        var here = Cell.Of(world.Get<Position>(person));
        if (ways.IsDeep(world, here))
        {
            var bank = world.TryGet<Swim>(person, out var swim) ? swim.To
                : ways.OutOfWater(world, here).OrderBy(place => place.Length).Select(place => (Cell?)place.To).FirstOrDefault();
            return bank is { } dry ? Act.WalkTo(dry.Center) : null;
        }
        if (!world.TryGet<Resident>(person, out var resident) || !world.TryGet<Building>(new(resident.Home), out var home)
            || ways.CanReach(world, here, home.Entrance) || Over(world, ways, here, home.Entrance, false) == null)
        {
            return null;
        }
        var hands = world.Get<Hands>(person);
        return Check(world, person) switch
        {
            Refusal.None => Act.WalkTo(home.Entrance.Center),
            Refusal.TooHeavyToSwim when hands.Load != Good.None => Act.Drop(hands.Load, hands.Amount),
            Refusal.TooHeavyToSwim when hands.HasShield => Act.Drop(hands.Tool, 1),
            _ => null,
        };
    }
}
