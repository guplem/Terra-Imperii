using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// Free adults take the open jobs near them, first where the city needs them most (<see cref="Openings"/>). When nobody
/// is free, somebody leaves the least useful job for a more useful one. One adult in four helps: these people carry and
/// build. In a city, up to half of them are the carriers of the stores (<see cref="StoreWork"/>).
/// </summary>
public sealed class HireSystem(Ways ways) : ISystem
{
    private const int Interval = 10;

    private readonly Woods _woods = new(ways);
    private readonly Wilds.Foraging _foraging = new(ways);
    private readonly Hunting.HuntPlan _hunting = new(ways);

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (person, job) in world.All<Job>())
        {
            if (!world.Has<Building>(new(job.Workplace)) || world.Has<Demolition>(new(job.Workplace)))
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
    /// The workers who lose their place when the player gives a job here to these people. Who has the job from the
    /// player stays, and also a person whom the player leads. The screen shows them before the click.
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

    /// <summary>Nobody takes the place of this worker. Only something urgent can still call the person away.</summary>
    public static bool Stays(World world, Entity worker) => world.Get<Job>(worker) is { ByOrder: true } or { IsFixed: true } || world.Has<Controlled>(worker);

    /// <summary>
    /// What is short now and calls people from the jobs that the player gave. An order in such a time counts for one day,
    /// or the person would leave at once. Wood calls only the first cutter of the city.
    /// </summary>
    public static Urgency Urgent(World world, int city) =>
        Ownership.All<Building>(world, city).Where(item => item.Component.Kind.Jobs > 0 && Storage.IsReady(world, item.Entity)).Select(item => item.Component.Type).Distinct()
            .Where(type => Supply.UrgencyOf(BuildingKinds.RoleOf(type)) != Urgency.None && Supply.Of(world, city, type) == SupplyLevel.Low && Supply.EffortNow(world, city, type) != Effort.Less)
            .Where(type => BuildingKinds.RoleOf(type) != Role.Wood || !Ownership.All<Building>(world, city).Any(item => item.Component.Role == Role.Wood && Workers(world, item.Entity).Count > 0))
            .Select(type => Supply.UrgencyOf(BuildingKinds.RoleOf(type))).DefaultIfEmpty().Min();

    private void Hire(World world, int city)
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
            if (!world.Has<Job>(person) && !world.Has<Controlled>(person) && !world.Has<Duty>(person))
            {
                free.Add(person);
            }
        }
        var first = Money.CoinRules.BudgetOf(world, city).First;
        var openings = new Openings(world, city, _woods, _foraging, _hunting, people, adults);
        foreach (var (person, place) in openings.TooMany())
        {
            world.Remove<Job>(person);
            place.Workers.Remove(person);
        }
        var hasHired = false;
        while (openings.Best(false, CanLose(1), CanLose(0)) is { } best)
        {
            var person = Nearest(world, free, best);
            free.Remove(person);
            Give(world, person, best);
            hasHired = true;
        }
        if (!hasHired)
        {
            Move(world, openings);
        }

        // A carrier is still a helper.
        bool CanLose(int carriers) => free.Count > StoreWork.LeastFree(people, adults, openings.Carriers + carriers, first);
    }

    // One person at a time. Who chose the job alone goes first. Something urgent also calls the people of the player, but
    // nobody whom the player locked or leads now.
    private static void Move(World world, Openings openings, bool withStores = true)
    {
        if (openings.Best(true, withStores, true) is not { } best)
        {
            return;
        }
        foreach (var from in openings.LeastUseful(best))
        {
            Entity[] movers = [.. from.Workers.Where(person => !Stays(world, person))];
            if (movers.Length > 0)
            {
                Give(world, Nearest(world, movers, best), best);
                return;
            }
        }
        if (best.IsStore)
        {
            // Nobody can leave for the store, and another place still can get somebody.
            Move(world, openings, false);
            return;
        }
        if (!openings.IsUrgent(best))
        {
            return;
        }
        foreach (var from in openings.LeastUseful(best, isStrict: true))
        {
            Entity[] movers = [.. from.Workers.Where(person => world.Get<Job>(person) is { IsFixed: false } job && job.Until <= world.Now && !world.Has<Controlled>(person))];
            if (movers.Length > 0)
            {
                var person = Nearest(world, movers, best);
                Give(world, person, best);
                LifeBook.Called(world, person, best.Building.Type);
                return;
            }
        }
    }

    private static void Give(World world, Entity person, Workplace place)
    {
        world.Set(person, new Job(place.Entity.Id, false));
        place.Workers.Add(person);
    }

    private static Entity Nearest(World world, IReadOnlyList<Entity> people, Workplace place)
    {
        var middle = place.Building.Middle;
        return people.MinBy(person => Apart(world.Get<Position>(person), middle) + LightWork.Reluctance(world, person, place.Building.Role));
    }

    private static int Apart(Position a, Position b) =>
        (Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z)) / Land.CellSize;
}
