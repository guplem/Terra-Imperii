using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>Why a home does not change yet.</summary>
public enum ChangeWait
{
    None,

    /// <summary>The city lacks goods for the new house.</summary>
    Goods,

    /// <summary>Its people would sleep outside in the cold.</summary>
    Beds,

    /// <summary>Another family is without a home now.</summary>
    Turn,

    /// <summary>Goods, a grave or a feast are on the ground of the new house.</summary>
    Place,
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

    /// <summary>The old home is nearly gone, but its new house has no place now. Then it opens again and waits. True when it stays.</summary>
    internal static bool ComesBack(World world, Entity home)
    {
        if (world.Get<Building>(home).Kind.Home is null || world.Get<Demolition>(home).Next is not { Kind.Home: not null } next || HasPlace(world, home, next, Ownership.Of(world, home)))
        {
            return false;
        }
        Demolishing.Stop(world, home);
        world.Set(home, new HomeChange(world.Now, next));
        return true;
    }

    /// <summary>What the city lacks for the new house of this home. A site could not get it, so the home stays.</summary>
    public static Amounts LacksOf(World world, Entity home) =>
        world.TryGet<HomeChange>(home, out var change) ? Lacks(world, change.Next, Ownership.Of(world, home)) : Amounts.Empty;

    // To look at the place is the slowest question, so it comes last.
    private static ChangeWait WaitOf(World world, Entity home, Building next, int city) =>
        Lacks(world, next, city).Total > 0 ? ChangeWait.Goods
        : HasBeds(world, home, city) ? HasPlace(world, home, next, city) ? ChangeWait.None : ChangeWait.Place

        // In warm months, one family can wait outside for its new house.
        : Clock.SeasonOf(world.Now) >= Season.Autumn ? ChangeWait.Beds
        : IsAnyChanging(world, city) ? ChangeWait.Turn
        : HasPlace(world, home, next, city) ? ChangeWait.None : ChangeWait.Place;

    private static bool HasPlace(World world, Entity home, Building next, int city) => Placement.Check(world, next, city, home) == Refusal.None;

    // The sites and the other homes that change take their part first, and so do the fires of the winter. The goods in a home, and
    // those that somebody already fetches, do not count.
    private static Amounts Lacks(World world, Building next, int city)
    {
        var (ledger, lacks) = (new Ledger(world), Amounts.Empty);
        foreach (var good in GoodKinds.All.Where(good => next.Kind.Cost[good] > 0))
        {
            var free = Ownership.All<Pile>(world, city).Sum(item => item.Component.Good == good ? Math.Max(0, ledger.Available(item.Entity, good)) : 0)
                + Ownership.All<Stock>(world, city).Sum(item => item.Component.Held[good] > 0 && Storage.Offers(world, item.Entity, good) ? Math.Max(0, ledger.Available(item.Entity, good)) : 0);
            var promised = Ownership.All<Site>(world, city).Sum(item => Math.Max(0, ledger.Room(item.Entity, good)))
                + Ownership.All<Demolition>(world, city).Sum(item => item.Component.Next?.Kind.Cost[good] ?? 0)
                + (good == Good.Wood ? ForFires(world, city) : 0);
            lacks = lacks.With(good, Math.Max(0, next.Kind.Cost[good] + promised - free));
        }
        return lacks;
    }

    // In the warm months there is still time to cut them.
    private static int ForFires(World world, int city) => Clock.SeasonOf(world.Now) < Season.Autumn ? 0
        : Ownership.All<Household>(world, city).Sum(item => Math.Max(0, Pantry.WinterNeed(world.Now) - world.Get<Stock>(item.Entity).Held[Good.Wood]));

    private static bool HasBeds(World world, Entity home, int city)
    {
        if (!Ownership.All<Resident>(world, city).Any(item => item.Component.Home == home.Id))
        {
            return true;
        }
        var beds = Ownership.All<Building>(world, city).Where(item => item.Entity != home && Storage.IsReady(world, item.Entity)).Sum(item => item.Component.Kind.Home?.Beds ?? 0);
        return beds >= Ownership.All<Needs>(world, city).Count;
    }

    private static bool IsAnyChanging(World world, int city) => Ownership.All<Building>(world, city)
        .Any(item => world.TryGet<Demolition>(item.Entity, out var down) ? down.Next?.Kind.Home is not null : item.Component.Kind.Home is not null && world.Has<Site>(item.Entity) && world.Has<Heir>(item.Entity));
}
