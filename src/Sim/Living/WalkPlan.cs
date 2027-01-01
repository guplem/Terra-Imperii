using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Living;

/// <summary>
/// Decides if a person eats and drinks before a long walk to work. Else the hunger calls the person back at the door of a
/// far quarry, and a day of walks gives no stone.
/// </summary>
internal sealed class WalkPlan(World world, Ways ways, Springs springs, NeedPlan needs)
{
    /// <summary>In cells. Who works nearer than this comes back for a meal in less than half a minute.</summary>
    private const int NearWork = 30;

    /// <summary>The way of a normal adult with a full load in a tick, in millimetres.</summary>
    private const int FullPace = 140;

    /// <summary>The work that is worth a long walk: half of the daylight.</summary>
    private const int GoodWork = Clock.NightStart / 2;

    /// <summary>With less work than this, the walk was for nothing.</summary>
    private const int ShortWork = GoodWork / 4;

    // Who has more goes. Without a limit, a person would eat again and again before a way that is too long for one stomach.
    private const int EnoughFood = 700;
    private const int EnoughWater = 800;

    /// <summary>
    /// In hundredths of a day, with the meals that people already ate. With less food, a city keeps its last bread for
    /// those who are hungry now.
    /// </summary>
    private const int LastFood = 200;

    private enum Lasts : byte
    {
        /// <summary>The person would turn back at the door.</summary>
        ForTheWay,
        ForSomeWork,
        ForGoodWork,
    }

    /// <summary>The errand for the body that comes before this new work, or null when the person can go.</summary>
    public Errand? Before(Entity person, Errand work)
    {
        if (!world.TryGet<Needs>(person, out var body) || (body.Food >= EnoughFood && body.Water >= EnoughWater))
        {
            return null;
        }
        if (LongWay(person, work) is not { } way)
        {
            return null;
        }
        var here = Cell.Of(world.Get<Position>(person));
        // A carrier only has to arrive, because full hands go home before the meal.
        var stay = work.Kind is ErrandKind.Haul or ErrandKind.Fetch ? 0 : Math.Clamp(Clock.NightStart - Clock.TimeOfDay(world.Now) - way, 0, GoodWork);
        var water = body.Water >= EnoughWater ? Lasts.ForGoodWork : Look(body.Water, NeedSystem.Thirst, way, stay);
        if (water != Lasts.ForGoodWork && springs.Nearest(world, here, Ownership.Of(world, person)) is { } spring && IsWorth(water, person, here, spring.At, way))
        {
            return new(ErrandKind.Drink, spring.Well.Id);
        }
        var food = body.Food >= EnoughFood ? Lasts.ForGoodWork : Look(body.Food, NeedSystem.Hunger, way, stay);
        return food != Lasts.ForGoodWork && HasSpareFood(person) && needs.Meal(person) is { From: not 0 } meal
            && IsWorth(food, person, here, Reach.Goal(world, new(meal.From)), way)
                ? needs.Promise(person, meal)
                : null;
    }

    /// <summary>
    /// The meal or the water before a load goes a long way. The person is at the goods now, with empty hands. Else the thirst comes on
    /// the road, and the goods come home a day later.
    /// </summary>
    public Errand? BeforeTheWayBack(Entity person, Errand work)
    {
        if (work is not { Kind: ErrandKind.Haul or ErrandKind.Fetch, From: not 0, By: 0 } || !world.TryGet<Needs>(person, out var body) || (body.Food >= EnoughFood && body.Water >= EnoughWater)
            || world.Get<Hands>(person).Load != Goods.Good.None || !world.Has<Position>(new(work.From)) || !world.Has<Position>(new(work.To)))
        {
            return null;
        }
        var here = Cell.Of(world.Get<Position>(person));
        var (from, to) = (Reach.Goal(world, new(work.From)), Reach.Goal(world, new(work.To)));
        if (Apart(here, from) >= NearWork || Apart(from, to) * Land.CellSize / 1000 < NearStore.LongWalk || ways.Distance(world, from, to) is var cost && cost == int.MaxValue)
        {
            return null;
        }
        var way = (long)cost * Land.CellSize / CostMap.Flat / FullPace;
        if (body.Water < EnoughWater && Look(body.Water, NeedSystem.Thirst, way, 0) == Lasts.ForTheWay && springs.Nearest(world, here, Ownership.Of(world, person)) is { } spring
            && spring.Cost < CostMap.Flat * NearWork * 2)
        {
            return new(ErrandKind.Drink, spring.Well.Id);
        }
        return body.Food < EnoughFood && Look(body.Food, NeedSystem.Hunger, way, 0) == Lasts.ForTheWay && needs.Meal(person) is { From: not 0 } meal
            && Apart(here, Reach.Goal(world, new(meal.From))) < NearWork ? needs.Promise(person, meal) : null;
    }

    /// <summary>
    /// The walk to this work is for nothing: the bedtime comes too early, or the hunger does and the city keeps its last
    /// food for that moment. With no food at all, people go on with the work, because only the work can bring some.
    /// </summary>
    public bool IsForNothing(Entity person, Errand work)
    {
        if (!world.TryGet<Needs>(person, out var body) || LongWay(person, work) is not { } way)
        {
            return false;
        }
        return Clock.TimeOfDay(world.Now) + way + ShortWork > NeedPlan.Bedtime(world, person)
            || (body.Food < EnoughFood && Look(body.Food, NeedSystem.Hunger, way, ShortWork) == Lasts.ForTheWay
                && !HasSpareFood(person) && needs.Meal(person) != null);
    }

    /// <summary>
    /// The person is still near the home of the tool and goes far away from it now. Who takes the tool along has to walk
    /// back with it before the sleep.
    /// </summary>
    public bool LeavesTool(Entity person, Errand need)
    {
        var tools = new Entity(world.Get<Hands>(person).ToolHome);
        if (!world.TryGet<Building>(tools, out var building) || world.Get<Needs>(person) is { Water: < Needs.Urgent } or { Food: < Needs.Urgent })
        {
            return false;
        }
        var here = Cell.Of(world.Get<Position>(person));
        var place = need.Kind == ErrandKind.Eat ? need.From : need.To;
        var goal = place != 0 ? Reach.Goal(world, new(place))
            : need.Kind == ErrandKind.Drink && springs.Nearest(world, here, Ownership.Of(world, person)) is { } bank ? bank.At
            : here;
        return Apart(here, building.Entrance) < NearWork && Apart(goal, building.Entrance) >= NearWork;
    }

    // The ticks to the first place of the work, or null when it is near or has no way.
    private long? LongWay(Entity person, Errand work)
    {
        var here = Cell.Of(world.Get<Position>(person));
        var place = new Entity(work.From != 0 ? work.From : work.To);
        return world.Has<Position>(place) && Reach.Goal(world, place) is var goal && Apart(goal, here) >= NearWork
            ? WayTime.Ticks(world, ways, person, here, goal)
            : null;
    }

    private bool HasSpareFood(Entity person) => Pantry.FoodDays(world, 0, Ownership.Of(world, person)) >= LastFood;

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));

    private static Lasts Look(int need, int perTurn, long way, long stay)
    {
        long After(long ticks) => need - (ticks * perTurn / NeedSystem.Interval);
        return After(way + Math.Min(stay, ShortWork)) < Needs.Low ? Lasts.ForTheWay
            : After(way + stay) < Needs.Low ? Lasts.ForSomeWork
            : Lasts.ForGoodWork;
    }

    // Who can work for a while first does not walk a longer way to the food than to the work.
    private bool IsWorth(Lasts lasts, Entity person, Cell here, Cell remedy, long way) =>
        lasts == Lasts.ForTheWay || WayTime.Ticks(world, ways, person, here, remedy) < way;
}
