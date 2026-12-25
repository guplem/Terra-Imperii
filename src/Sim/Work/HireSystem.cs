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
/// is free, somebody leaves the least useful job for a more useful one. One adult in four stays free: these people carry
/// and build.
/// </summary>
public sealed class HireSystem(Ways ways) : ISystem
{
    private const int Interval = 10;
    private const int FreeShare = 4;

    private readonly Woods _woods = new(ways);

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
    /// The workers who lose their place when the player gives a job here to these people. Who has the job by an order
    /// stays, and also a person whom the player leads. The screen shows them before the click.
    /// </summary>
    public static IReadOnlyList<Entity> Leavers(World world, Entity workplace, IReadOnlyCollection<int> newcomers)
    {
        Entity[] others = [.. Workers(world, workplace).Where(worker => !newcomers.Contains(worker.Id))];
        return
        [
            .. others.Where(worker => !Stays(world, worker))
                .Take(Math.Max(0, others.Length + newcomers.Count - world.Get<Building>(workplace).Kind.Jobs)),
        ];
    }

    /// <summary>Nobody takes the job from this worker.</summary>
    public static bool Stays(World world, Entity worker) => world.Get<Job>(worker).ByOrder || world.Has<Controlled>(worker);

    private void Hire(World world, int city)
    {
        var adults = 0;
        List<Entity> free = [];
        foreach (var (person, citizen) in Ownership.All<Citizen>(world, city))
        {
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
        var openings = new Openings(world, city, _woods);
        foreach (var (person, place) in openings.TooMany())
        {
            world.Remove<Job>(person);
            place.Workers.Remove(person);
        }
        var open = free.Count - ((adults + FreeShare - 1) / FreeShare);
        if (open <= 0)
        {
            Move(world, openings);
            return;
        }
        for (; open > 0 && openings.Best() is { } best; open--)
        {
            var person = Nearest(world, free, best);
            free.Remove(person);
            Give(world, person, best);
        }
    }

    // One person at a time. A job from the player stays, and also the job of a person whom the player leads now.
    private static void Move(World world, Openings openings)
    {
        if (openings.Best() is not { } best)
        {
            return;
        }
        foreach (var from in openings.LeastUseful(best))
        {
            Entity[] movers = [.. from.Workers.Where(person => !world.Get<Job>(person).ByOrder && !world.Has<Controlled>(person))];
            if (movers.Length > 0)
            {
                Give(world, Nearest(world, movers, best), best);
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
        return people.MinBy(person => Apart(world.Get<Position>(person), middle));
    }

    private static int Apart(Position a, Position b) =>
        (Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z)) / Land.CellSize;
}
