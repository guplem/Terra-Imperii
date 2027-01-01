using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>Says when a home may go away for a better one: see <see cref="HomeChange"/>.</summary>
internal sealed class HomeChanges(Ways ways)
{
    /// <summary>
    /// So many people come to a new house in any town. Often there are four, so the house is ready some time before the cold: in the
    /// measured towns, after two thirds of this time.
    /// </summary>
    private const int Builders = 3;

    private readonly Foraging _foraging = new(ways);

    /// <summary>The order came. When nothing speaks against it, people begin at once.</summary>
    public Refusal Begin(World world, Entity home, Building next)
    {
        if (!Storage.IsReady(world, home))
        {
            return Refusal.NotReady;
        }
        world.Set(home, new HomeChange(world.Now, next));
        Start(world, Ownership.Of(world, home));
        return Refusal.None;
    }

    /// <summary>Each home whose turn it is changes now. The others know what they wait for.</summary>
    public void Start(World world, int city)
    {
        Ledger? ledger = null;
        foreach (var (home, change) in Ownership.All<HomeChange>(world, city).OrderBy(item => item.Component.Since).ThenBy(item => item.Entity.Id).ToArray())
        {
            ledger ??= new(world);
            var lacks = Lacks(world, ledger, home, change, city);
            var wait = WaitOf(world, home, change.Next, lacks, city);
            if (wait != ChangeWait.None)
            {
                world.Set(home, change with { Wait = wait, Lacks = lacks });
            }
            else if (Demolishing.Start(world, home, change.Next, change.Since) == Refusal.None)
            {
                // Who worked there has no errand now.
                ledger = null;
            }
        }
    }

    /// <summary>The old home is nearly gone, but its new house has no place now. Then it opens again and waits. True when it stays.</summary>
    public static bool ComesBack(World world, Entity home)
    {
        var old = world.Get<Demolition>(home);
        if (world.Get<Building>(home).Kind.Home is null || old.Next is not { Kind.Home: not null } next || HasPlace(world, home, next, Ownership.Of(world, home)))
        {
            return false;
        }
        Demolishing.Stop(world, home);
        world.Set(home, new HomeChange(old.Since, next, ChangeWait.Place));
        return true;
    }

    /// <summary>
    /// In the warm months, one family can wait outside for its new house. But nobody begins a house that
    /// would not be ready before the cold. It is an estimate, so a house can still be a little late.
    /// </summary>
    public static bool IsBeforeTheCold(World world, Ways ways, Building old, Building next, int city)
    {
        var season = Clock.SeasonOf(world.Now);
        if (season != Season.Summer)
        {
            // In spring, a whole summer comes first.
            return season == Season.Spring;
        }
        var work = CostEstimates.Down(world, ways, old, city).Total + CostEstimates.Of(world, ways, next, city: city).Total;
        var hands = Math.Clamp(Ownership.All<Citizen>(world, city).Count(item => Body.IsAdult(item.Component, world.Now)), 1, Builders);
        return work * (long)Calendar.TicksPerDay / CostEstimates.WorkDay / hands <= Calendar.TicksPerSeason - Clock.TimeOfSeason(world.Now);
    }

    /// <summary>The goods for this change are here, or people of the site can gather them.</summary>
    /// <param name="world">The world.</param>
    /// <param name="home">The old home.</param>
    /// <param name="next">The home that comes.</param>
    /// <param name="since">The tick of the order. After a day, people go farther for the straw.</param>
    /// <param name="city">The city.</param>
    public bool HasGoods(World world, Entity home, Building next, long since, int city) =>
        Lacks(world, new(world), home, new(since, next), city).Total == 0;

    // To look at the place is the slowest question, so it comes last.
    private ChangeWait WaitOf(World world, Entity home, Building next, Amounts lacks, int city) =>
        lacks.Total > 0 ? ChangeWait.Goods
        : !HasBeds(world, home, city) && Outside(world, home, next, city) is not ChangeWait.None and var wait ? wait
        : HasPlace(world, home, next, city) ? ChangeWait.None : ChangeWait.Place;

    private ChangeWait Outside(World world, Entity home, Building next, int city) =>
        !IsBeforeTheCold(world, ways, world.Get<Building>(home), next, city) ? ChangeWait.Beds
        : IsAnyChanging(world, city) ? ChangeWait.Turn : ChangeWait.None;

    private static bool HasPlace(World world, Entity home, Building next, int city) => Placement.Check(world, next, city, home) == Refusal.None;

    // The sites and the other homes that change take their part first, and so do the fires of the winter. The goods in a home, those that
    // somebody already fetches and those with no way to here do not count. What the builders of a site gather counts here too.
    private Amounts Lacks(World world, Ledger ledger, Entity home, HomeChange change, int city)
    {
        var (lacks, place) = (Amounts.Empty, Reach.Goal(world, home));
        bool CanCome(Entity from) => ways.CanReach(world, Reach.Goal(world, from), place);
        foreach (var good in GoodKinds.All.Where(good => change.Next.Kind.Cost[good] > 0))
        {
            var promised = SiteOrder.Promised(world, city, default, good, site => ledger.Room(site, good), CanCome)
                + (good == Good.Wood ? Pantry.WinterWishes(world, city, ledger) : 0);
            var missing = change.Next.Kind.Cost[good] + promised - SiteCalls.Free(world, ledger, city, good, CanCome);
            if (missing > 0 && WildKinds.Goods.Contains(good))
            {
                missing -= _foraging.Units(world, city, place, good, TaskBoard.FarFrom(world, change.Since), missing);
            }
            lacks = lacks.With(good, Math.Max(0, missing));
        }
        return lacks;
    }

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
