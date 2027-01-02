using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// Free adults take the open jobs near them, first where the city needs them most (<see cref="Openings"/>). When nobody
/// is free, somebody leaves the least useful job for a more useful one. One adult in four takes no usual job: these people build
/// at the sites (<see cref="Crews"/>) or bring goods to the stores (<see cref="StoreWork"/>).
/// </summary>
public sealed class HireSystem(Ways ways) : ISystem
{
    private const int Interval = 10;

    /// <summary>Who came alone to a site leaves it after half a minute with nothing to do.</summary>
    private const int Patience = 30 * World.TicksPerSecond;

    /// <summary>The same at a workplace, where the work often comes back.</summary>
    internal const int LongPatience = Calendar.TicksPerDay / 8;

    /// <summary>The look asks for many ways, so it is not in each tick. A rare look misses the free people, and then families walk far more often.</summary>
    internal const int LookAtWalks = Calendar.TicksPerDay / 45;

    /// <summary>Who carries something now ends that first. So a site rather calls somebody with nothing to do who is so many cells farther away.</summary>
    private const int Busy = 40;

    private readonly Woods _woods = new(ways);
    private readonly Wilds.Foraging _foraging = new(ways);
    private readonly FirstLogs _firstLogs = new(ways, new(), new());
    private readonly Hunting.HuntPlan _hunting = new(ways);
    private readonly WorkWalks _walks = new(ways);

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        var free = world.Now % LookAtWalks == 0 ? Ownership.Cities(world).ToDictionary(city => city, city => Adults(world, city).Free) : [];
        foreach (var (person, job) in world.All<Job>())
        {
            if (!world.Has<Building>(new(job.Workplace))
                || (free.TryGetValue(Ownership.Of(world, person), out var near) && !Stays(world, person) && !Crews.IsSite(world, new(job.Workplace))
                    && _walks.HasNearer(world, person, new(job.Workplace), near)))
            {
                world.Remove<Job>(person);
            }
            else if (job.Until != 0 && world.Now >= job.Until)
            {
                // The day of the player is over. The person goes on here until other work is more important.
                world.Set(person, new Job(job.Workplace));
                world.Remove<Waits>(person);
            }
        }
        foreach (var (person, waits) in world.All<Waits>())
        {
            // The night is no time of work, so it does not count.
            if (Clock.IsNight(world.Now) || !world.TryGet<Job>(person, out var job) || job.Workplace != waits.Site)
            {
                world.Remove<Waits>(person);
            }
            else if (world.Now - waits.Since >= (Crews.IsSite(world, new(waits.Site)) ? Patience : LongPatience) && !Stays(world, person))
            {
                world.Remove<Waits>(person);
                world.Remove<Job>(person);
                if (!Crews.IsSite(world, new(waits.Site)))
                {
                    // Else the same person takes the same place at once, and waits there for ever.
                    world.Set(new Entity(waits.Site), new Idled(world.Now + LongPatience));
                }
            }
        }
        foreach (var (place, idled) in world.All<Idled>())
        {
            if (world.Now >= idled.Until)
            {
                world.Remove<Idled>(place);
            }
        }
        foreach (var (person, _) in world.All<Diplomacy.Journey>())
        {
            // A trip takes a day or more, and the place at a site is for who is there.
            if (Crews.SiteOf(world, person) is not null)
            {
                world.Remove<Job>(person);
            }
        }
        foreach (var city in Ownership.Cities(world))
        {
            Hire(world, city);
        }
    }

    /// <summary>The people who work in the building.</summary>
    public static IReadOnlyList<Entity> Workers(World world, Entity workplace) =>
        [.. world.All<Job>().Where(item => item.Component.Workplace == workplace.Id).Select(item => item.Entity)];

    /// <summary>
    /// The workers who lose their place when the player gives a job here to these people. Whom the player sent
    /// stays, and also a person whom the player leads. The screen shows them before the click.
    /// </summary>
    public static IReadOnlyList<Entity> Leavers(World world, Entity workplace, IReadOnlyCollection<int> newcomers)
    {
        Entity[] others = [.. Workers(world, workplace).Where(worker => !newcomers.Contains(worker.Id))];
        return
        [
            .. others.Where(worker => !Stays(world, worker))
                .Take(Math.Max(0, others.Length + newcomers.Count - Money.Shops.Jobs(world, workplace))),
        ];
    }

    /// <summary>Nobody takes the place of this worker, and no other work calls the person away.</summary>
    public static bool Stays(World world, Entity worker) => world.Get<Job>(worker).IsFixed || world.Has<Controlled>(worker);

    private static (int People, int Adults, List<Entity> Free) Adults(World world, int city)
    {
        var (people, adults) = (0, 0);
        List<Entity> free = [];
        foreach (var (person, citizen) in Ownership.All<Citizen>(world, city))
        {
            people++;
            if (!Body.IsAdult(citizen, world.Now) || world.Has<Families.Leaving>(person))
            {
                continue;
            }
            adults++;
            if (!world.Has<Job>(person) && !world.Has<Controlled>(person) && !world.Has<Duty>(person) && !world.Has<Diplomacy.Journey>(person))
            {
                free.Add(person);
            }
        }
        return (people, adults, free);
    }

    private void Hire(World world, int city)
    {
        var (people, adults, free) = Adults(world, city);
        StoreWork.Watch(world, ways, city);
        var sites = SiteCalls.Of(world, ways, _foraging, _firstLogs, city, free.Count > 0 ? free : [.. Ownership.All<Job>(world, city).Select(item => item.Entity)]);
        var openings = new Openings(world, city, _woods, _foraging, _hunting, sites);
        if (world.Now % LookAtWalks == 0 && BetterPay.Next(world, city, openings, (person, place) => Nearest(world, [person], place) is not null) is var (who, where))
        {
            BetterPay.Leave(world, who);
            Give(world, who, where);
            return;
        }
        var builders = openings.Builders;
        foreach (var (person, place) in openings.TooMany())
        {
            world.Remove<Job>(person);
            place.Workers.Remove(person);
        }
        var hasHired = false;
        while (free.Count > 0 && openings.Best(false, CanLose(), true) is { } best)
        {
            if (Nearest(world, free, best) is not { } person)
            {
                openings.Drop(best);
                continue;
            }
            free.Remove(person);
            Give(world, person, best);
            builders += best.IsSite || best.IsBench ? 1 : 0;
            hasHired = true;
        }
        if (!hasHired)
        {
            var hasMany = CanLose();
            _ = Move(world, openings, () => openings.Best(true, true, false, true), hasMany) || Move(world, openings, () => openings.Best(true, true, false), hasMany)
                || Move(world, openings, () => openings.Best(true, false, true), hasMany);
        }

        // The sites need some people who have no other job.
        bool CanLose() => free.Count + builders > StoreWork.LeastFree(people, adults, openings.Carriers);
    }

    // One person at a time, and only somebody who chose the job alone. It is true when somebody goes.
    private bool Move(World world, Openings openings, Func<Workplace?> next, bool hasManyBuilders)
    {
        while (next() is { } best)
        {
            if (Move(world, openings, best, hasManyBuilders, out var hasNoWay))
            {
                return true;
            }
            if (!hasNoWay)
            {
                return false;
            }
            // Else a place across a river keeps the turn of all others for ever.
            openings.Drop(best);
        }
        return false;
    }

    private bool Move(World world, Openings openings, Workplace best, bool hasManyBuilders, out bool hasNoWay)
    {
        // When nobody wants to come because of the pay, the next place gets its turn.
        hasNoWay = BetterPay.IsShunned(world, Ownership.Of(world, best.Entity), best);
        foreach (var from in openings.LeastUseful(best, hasManyBuilders))
        {
            Entity[] movers = [.. from.Workers.Where(person => !Stays(world, person))];
            if (Nearest(world, movers, best) is { } mover)
            {
                Give(world, mover, best);
                return true;
            }
            hasNoWay |= movers.Length > 0;
        }
        return false;
    }

    private static void Give(World world, Entity person, Workplace place)
    {
        world.Set(person, new Job(place.Entity.Id));
        place.Workers.Add(person);

        // A walk to a load that is still at its place does no good any more. A load in the hands goes to its place first.
        if (place.IsSite && world.TryGet<Errand>(person, out var errand) && errand is { Kind: ErrandKind.Haul, By: 0, ForHome: 0 }
            && !world.Has<Orders.Sent>(person) && world.Get<Hands>(person).Load == Goods.Good.None)
        {
            Orders.OrderSystem.Stop(world, person);
        }
    }

    private Entity? Nearest(World world, IReadOnlyList<Entity> people, Workplace place)
    {
        var middle = place.Building.Middle;
        var goal = Actions.Reach.Goal(world, place.Entity);
        foreach (var person in people.Where(person => !BetterPay.Avoids(world, person, place)).OrderBy(person => Apart(world.Get<Position>(person), middle) + LightWork.Reluctance(world, person, place.IsSite ? Role.Stone : place.Building.Role)
            + (place.IsSite && world.Has<Errand>(person) ? Busy : 0) + WorkWalks.Extra(world, person, place.Building)))
        {
            if (ways.CanReach(world, Cell.Of(world.Get<Position>(person)), goal))
            {
                return person;
            }
        }
        return null;
    }

    private static int Apart(Position a, Position b) =>
        (Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z)) / Land.CellSize;
}
