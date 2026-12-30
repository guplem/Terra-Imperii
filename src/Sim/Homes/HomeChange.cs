using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;

namespace Terra.Sim.Homes;

/// <summary>Why a home does not change yet.</summary>
public enum ChangeWait
{
    None,

    /// <summary>The city lacks goods for the new house.</summary>
    Goods,

    /// <summary>Its people would sleep outside in the cold, or another family is without a home now.</summary>
    Beds,
}

/// <summary>
/// The player wants another home in the place of this one. Its people live here until its turn comes. So a whole street can change
/// with one order, and nobody loses a bed for a house that the city cannot build yet.
/// </summary>
/// <param name="Since">The tick of the order. The oldest one comes first.</param>
/// <param name="Next">The home that comes.</param>
public sealed record HomeChange(long Since, Building Next)
{
    /// <summary>Why this home waits, or none when it changes now or never.</summary>
    public static ChangeWait WaitOf(World world, Entity home) =>
        world.TryGet<HomeChange>(home, out var change) ? WaitOf(world, home, change.Next, Ownership.Of(world, home)) : ChangeWait.None;

    /// <summary>The order came. When nothing speaks against it, people begin at once.</summary>
    internal static Refusal Begin(World world, Entity home, Building next)
    {
        if (!Storage.IsReady(world, home))
        {
            return Refusal.NotReady;
        }
        world.Set(home, new HomeChange(world.Now, next));
        Start(world, Ownership.Of(world, home));
        return Refusal.None;
    }

    /// <summary>Each home whose turn it is changes now.</summary>
    internal static void Start(World world, int city)
    {
        var waiting = Ownership.All<HomeChange>(world, city);
        if (waiting.Count == 0)
        {
            return;
        }
        foreach (var (home, change) in waiting.OrderBy(item => item.Component.Since).ThenBy(item => item.Entity.Id).ToArray())
        {
            if (WaitOf(world, home, change.Next, city) == ChangeWait.None)
            {
                Demolishing.Start(world, home, change.Next);
            }
        }
    }

    private static ChangeWait WaitOf(World world, Entity home, Building next, int city) =>
        !HasGoods(world, next, city) ? ChangeWait.Goods : !HasBeds(world, home, city) ? ChangeWait.Beds : ChangeWait.None;

    // What the sites and the other homes that change still need is not free.
    private static bool HasGoods(World world, Building next, int city) => GoodKinds.All.All(good => next.Kind.Cost[good] == 0 || next.Kind.Cost[good]
        + Ownership.All<Site>(world, city).Sum(item => Math.Max(0, Storage.Room(world, item.Entity, good)))
        + Ownership.All<Demolition>(world, city).Sum(item => item.Component.Next?.Kind.Cost[good] ?? 0) <= Pantry.Count(world, city, good));

    private static bool HasBeds(World world, Entity home, int city)
    {
        if (!Ownership.All<Resident>(world, city).Any(item => item.Component.Home == home.Id))
        {
            return true;
        }
        var beds = Ownership.All<Building>(world, city).Where(item => item.Entity != home && Storage.IsReady(world, item.Entity)).Sum(item => item.Component.Kind.Home?.Beds ?? 0);
        return beds >= Ownership.All<Needs>(world, city).Count || (Clock.SeasonOf(world.Now) < Season.Autumn && !IsAnyChanging(world, city));
    }

    // In warm months, one family can wait outside for its new house.
    private static bool IsAnyChanging(World world, int city) => Ownership.All<Building>(world, city)
        .Any(item => world.TryGet<Demolition>(item.Entity, out var down) ? down.Next?.Kind.Home is not null : item.Component.Kind.Home is not null && world.Has<Site>(item.Entity) && world.Has<Heir>(item.Entity));
}
