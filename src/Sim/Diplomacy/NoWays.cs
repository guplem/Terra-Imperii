using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>Somebody does not reach the other city, or not the own one. No journey of ours ends without a word.</summary>
internal static class NoWays
{
    private const int Rest = 50;

    /// <summary>
    /// The way home is closed. The person is a guest of the other city, drinks and eats there, and goes home as soon as the way is open.
    /// </summary>
    public static Act? Stay(World world, Ways ways, Springs springs, Entity person, Journey journey)
    {
        // The news lasts for a day, and then it is still true.
        if (!world.All<Notice>().Any(item => item.Component.Kind == NoticeKind.NoWayHome && item.Component.City == journey.Host))
        {
            Tell(world, NoticeKind.NoWayHome, person, journey);
        }
        if (JourneySteps.Drink(world, ways, springs, person, journey) is { } drink)
        {
            return drink;
        }
        if (IsHungry(world, person, out var needs))
        {
            if (Eat(world, ways, person, journey, needs) is { } meal)
            {
                return meal;
            }
            // Nobody has food for a guest. Without the journey, the person looks for it on the land.
            world.Remove<Journey>(person);
            world.Remove<Lookout>(person);
            return null;
        }
        return JourneySteps.Center(world, journey.Host) is { } place && ErrandSteps.GoTo(world, ways, person, place) is { Target: not 0 } walk ? walk : Act.Wait(Rest);
    }

    /// <summary>A hungry guest takes one meal out of a store.</summary>
    public static bool MayEat(World world, Entity person, Act act) => act.Deed == Deed.Take && IsHungry(world, person, out var needs) && act.Amount <= needs.Appetite(act.Good);

    /// <summary>
    /// The longest walk to water on the way home. Nobody turns back in the middle: the own water is nearer then, or the last drink is enough.
    /// </summary>
    public static int MostForWater(World world, Ways ways, Entity person, Entity home, int detour)
    {
        var (here, goal) = (Terrain.Cell.Of(world.Get<Position>(person)), Reach.Goal(world, home));
        var half = ways.Distance(world, here, goal) / 2;
        var isEnough = world.TryGet<Needs>(person, out var needs) && WayTime.Ticks(world, ways, person, here, goal) is { } way
            && needs.Water > way * NeedSystem.Thirst / NeedSystem.Interval;
        return isEnough ? Math.Min(half, detour) : half;
    }

    /// <summary>Somebody came home from there, so the way is open.</summary>
    public static void Forget(World world, int city, Journey journey) => News.TakeBack(world, NoticeKind.NoWayHome, city, journey.Host);

    /// <summary>The player reads it. Who only looks has no other city.</summary>
    public static void Tell(World world, NoticeKind kind, Entity person, Journey journey)
    {
        if (Ownership.Of(world, person) is Ownership.FirstCity and var city && journey.Purpose != Purpose.Look)
        {
            News.Report(world, kind, Severity.Warning, world.Get<Position>(person), person.Id, city: city, neighbor: journey.Host);
        }
    }

    private static bool IsHungry(World world, Entity person, out Needs needs) => world.TryGet(person, out needs!) && needs.Food < Needs.Low;

    // A load that is food is the first meal. Other goods lie on the ground before somebody starves with full hands.
    private static Act? Eat(World world, Ways ways, Entity person, Journey journey, Needs needs)
    {
        var (hands, here) = (world.Get<Hands>(person), Terrain.Cell.Of(world.Get<Position>(person)));
        if (needs.Appetite(hands.Load) is > 0 and var bites)
        {
            return new(Deed.Eat, 0, hands.Load, Math.Min(bites, hands.Amount));
        }
        foreach (var good in GoodKinds.Foods)
        {
            if (needs.Appetite(good) is > 0 and var most
                && JourneySteps.Store(world, journey.Host, store => world.Get<Stock>(store).Held[good] > 0 && ways.CanReach(world, here, Reach.Goal(world, store))) is { } source)
            {
                return hands.Load == Good.None ? ErrandSteps.GoTo(world, ways, person, source) ?? Act.Take(source, good, Math.Min(most, world.Get<Stock>(source).Held[good]))
                    : needs.Food < Needs.Urgent ? Act.Put(default, hands.Load, hands.Amount) : Act.Wait(Rest);
            }
        }
        return null;
    }
}
