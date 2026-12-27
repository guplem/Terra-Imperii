using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Hunting;

/// <summary>
/// A spear that somebody threw. It is also a <see cref="Goods.Pile"/> at the place where it lands, so a spear is never lost.
/// </summary>
/// <param name="From">Where the hand let it go.</param>
/// <param name="By">The number of the hunter, who fetches it.</param>
/// <param name="Home">The number of the workplace where it belongs, or 0.</param>
/// <param name="Since">The tick of the throw.</param>
/// <param name="Lands">The tick when it arrives.</param>
/// <param name="IsHit">An animal falls there.</param>
public sealed record FlyingSpear(Position From, int By, int Home, long Since, long Lands, bool IsHit);

/// <summary>An animal that fell. It is also a <see cref="Goods.Pile"/> of its meat. Who takes a part of it leaves only pieces.</summary>
/// <param name="Type">The kind of the animal.</param>
/// <param name="Animal">Its number in the herd.</param>
/// <param name="IsYoung">It was not grown.</param>
/// <param name="Herd">The number of its herd.</param>
/// <param name="By">The number of the hunter.</param>
/// <param name="Falls">The tick when it falls.</param>
public sealed record Prey(HerdType Type, int Animal, bool IsYoung, int Herd, int By, long Falls);

/// <summary>
/// A stone from the ground, thrown at a small animal. Nobody fetches it, and the grass hides it: it is gone some moments after it lands.
/// </summary>
/// <param name="From">Where the hand let it go.</param>
/// <param name="By">The number of the hunter.</param>
/// <param name="Since">The tick of the throw.</param>
/// <param name="Lands">The tick when it arrives.</param>
/// <param name="IsHit">An animal falls there.</param>
public sealed record FlyingStone(Position From, int By, long Since, long Lands, bool IsHit)
{
    /// <summary>So many ticks after it lands, it is one stone of many.</summary>
    internal const int Stays = 30;
}

/// <summary>The meat in the hands is a whole animal from the hunt, and not pieces from a store.</summary>
/// <param name="Type">The kind of the animal.</param>
public sealed record Carries(HerdType Type);

/// <summary>What lies in the grass after a throw belongs to its hunter for now.</summary>
public static class Shots
{
    /// <summary>The hunter is still there and fetches it, so nobody else plans with it.</summary>
    internal static bool IsKept(World world, Entity pile)
    {
        var by = world.TryGet<FlyingSpear>(pile, out var spear) ? spear.By : world.TryGet<Prey>(pile, out var prey) ? prey.By : 0;
        return by != 0 && (world.Has<Controlled>(new(by)) || (world.TryGet<Errand>(new(by), out var errand) && errand.Kind == ErrandKind.Hunt));
    }

    /// <summary>What this hunter can fetch now from the last throw, or null. The spear goes first.</summary>
    internal static Entity? ToFetch(World world, Ways ways, Entity hunter)
    {
        var hands = world.Get<Hands>(hunter);
        return hands.Load is not (Good.None or Good.Meat) ? null
            : hands.Tool == Good.None && SpearOf(world, hunter) is { } spear && CanReach(world, ways, hunter, spear) ? spear
            : PreyOf(world, hunter) is { } prey && CanReach(world, ways, hunter, prey) && ActionRules.Units(world, hunter, Act.Take(prey, Good.Meat, int.MaxValue)) > 0 ? prey : null;
    }

    private static bool CanReach(World world, Ways ways, Entity person, Entity pile) =>
        ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, pile));

    /// <summary>The spear of this hunter that still lies in the land, or null.</summary>
    internal static Entity? SpearOf(World world, Entity hunter)
    {
        foreach (var (pile, spear) in world.All<FlyingSpear>())
        {
            if (spear.By == hunter.Id)
            {
                return pile;
            }
        }
        return null;
    }

    /// <summary>The nearest animal of this hunter that still lies in the land, or null.</summary>
    internal static Entity? PreyOf(World world, Entity hunter)
    {
        var at = world.Get<Position>(hunter);
        var (best, nearest) = (default(Entity?), long.MaxValue);
        foreach (var (pile, prey) in world.All<Prey>())
        {
            if (prey.By == hunter.Id && Herds.Apart(world.Get<Position>(pile), at) is var apart && apart < nearest)
            {
                (best, nearest) = (pile, apart);
            }
        }
        return best;
    }
}
