using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Combat;

/// <summary>
/// The arms between the places to train and the armories. A place to train keeps the few arms of its own rack, and an armory takes
/// all that lie there on top. So the people of a place to train can go on, and an armory needs no work of its own.
/// </summary>
internal static class Racks
{
    /// <summary>What the city makes of each arm for an armory, when the player asks for nothing. The rest of the room is for the numbers of the player.</summary>
    internal const int InAnArmory = 8;

    /// <summary>It is a ready store with room for this arm.</summary>
    public static bool Keeps(World world, Entity place, Good arm) => GoodKinds.IsArm(arm) && Storage.IsStore(world, place) && world.Get<Building>(place).Kind.Stores(arm);

    public static bool HasArmory(World world, int city, Good arm)
    {
        // The board asks this often, so there is no new memory here.
        var all = Ownership.All<Building>(world, city);
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.Role == Role.Store && Keeps(world, all[i].Entity, arm))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The arms of a place to train that stay there. Without an armory, nobody takes any of them away, except from a place that people take down.</summary>
    public static int Stay(World world, Entity ground, Good arm) => !world.TryGet<Building>(ground, out var building) || building.Kind.Drill is not { } drill || world.Has<Demolition>(ground) ? 0
        : !HasArmory(world, Ownership.Of(world, ground), arm) ? int.MaxValue
        : ShelfRules.IsOwn(world, ground, arm) ? ShelfRules.Of(world, ground, arm).Most : drill.Made[arm];

    /// <summary>What the armories of the city want of this arm: a few, or the number of the player. An old arm that a better place no longer makes counts for nothing.</summary>
    public static int Wanted(World world, int city, Good arm) => !IsMade(world, city, arm) ? 0
        : Ownership.All<Building>(world, city).Where(item => Keeps(world, item.Entity, arm)).Sum(item => !ShelfRules.IsOwn(world, item.Entity, arm) ? InAnArmory
            : ShelfRules.Of(world, item.Entity, arm) is { Least: > 0 } own ? own.Least : ShelfRules.Of(world, item.Entity, arm).Most);

    /// <summary>What the armories of the city still want of this arm.</summary>
    public static int Gap(World world, int city, Good arm) =>
        Math.Max(0, Wanted(world, city, arm) - Ownership.All<Building>(world, city).Where(item => Keeps(world, item.Entity, arm)).Sum(item => Storage.Held(world, item.Entity, arm)));

    /// <summary>The best place to train of the city makes this arm.</summary>
    public static bool IsMade(World world, int city, Good arm)
    {
        var (stage, isMade) = (0, false);
        foreach (var (place, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Drill is not null && building.Kind.Stage >= stage && Storage.IsReady(world, place))
            {
                (stage, isMade) = (building.Kind.Stage, building.Kind.Makes(arm));
            }
        }
        return isMade;
    }

    /// <summary>A ready place of the city makes this arm for a war. All others are only for the defense.</summary>
    public static bool IsForWar(World world, int city, Good arm) => Ownership.All<Building>(world, city)
        .Any(item => item.Component.Kind.Drill is { SendsSoldiers: true } drill && drill.Made[arm] > 0 && Storage.IsReady(world, item.Entity));
}
