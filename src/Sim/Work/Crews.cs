using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Work;

/// <summary>
/// The people of a site. A site and a building that goes away are places of work: their people have a <see cref="Job"/>
/// there until the end. They cut the trees, bring the goods and build, and nobody else does it.
/// </summary>
public static class Crews
{
    /// <summary>A cell of a road or a canal is ready soon, so it has one place. More people take the cells beside it.</summary>
    private const int OfACell = 1;

    private static readonly (int, int)[] Around = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    /// <summary>People build here, or take the building down.</summary>
    public static bool IsSite(World world, Entity place) => world.Has<Site>(place) || world.Has<Demolition>(place);

    /// <summary>One cell of a road or a canal. All of its cells together are one work.</summary>
    public static bool IsCell(World world, Entity place) => world.TryGet<Building>(place, out var building) && building.Kind is { Open: true, Deck: null };

    /// <summary>The site where this person works, or null.</summary>
    public static Entity? SiteOf(World world, Entity person) =>
        world.TryGet<Job>(person, out var job) && IsSite(world, new(job.Workplace)) ? new Entity(job.Workplace) : null;

    /// <summary>The places of work of a site.</summary>
    internal static int Places(World world, Entity site) => IsCell(world, site) ? OfACell : Construction.MostBuilders;

    /// <summary>
    /// The cells of the same work with nobody, the nearest one first. It is empty for every other site. Ready cells join
    /// two parts of one road. A road beyond the water is another work, and maybe nobody can walk there.
    /// </summary>
    public static IReadOnlyList<Entity> NextCells(World world, Entity cell)
    {
        if (!IsCell(world, cell))
        {
            return [];
        }
        var building = world.Get<Building>(cell);
        var (city, isDown, taken) = (Ownership.Of(world, cell), world.Has<Demolition>(cell), world.All<Job>().Select(item => item.Component.Workplace).ToHashSet());
        var all = new Dictionary<(int, int), Entity>();
        foreach (var (entity, other) in Ownership.All<Building>(world, city))
        {
            if (other.Type == building.Type)
            {
                all[(other.Column, other.Row)] = entity;
            }
        }
        List<(int Column, int Row)> way = [(building.Column, building.Row)];
        HashSet<(int, int)> seen = [way[0]];
        List<Entity> next = [];
        for (var i = 0; i < way.Count; i++)
        {
            foreach (var (c, r) in Around)
            {
                var place = (way[i].Column + c, way[i].Row + r);
                if (!all.TryGetValue(place, out var entity) || !seen.Add(place))
                {
                    continue;
                }
                way.Add(place);
                if (!taken.Contains(entity.Id) && (isDown ? world.Has<Demolition>(entity) : world.Has<Site>(entity)))
                {
                    next.Add(entity);
                }
            }
        }
        return next;
    }

    /// <summary>The work at this place is over. Its people are free again, or they go on with the next cell of the road or the canal.</summary>
    internal static void Finish(World world, Entity place)
    {
        foreach (var person in HireSystem.Workers(world, place))
        {
            if (NextCells(world, place) is [var next, ..])
            {
                world.Set(person, world.Get<Job>(person) with { Workplace = next.Id });
            }
            else
            {
                world.Remove<Job>(person);
            }
        }
    }

    /// <summary>Who took the old building down goes on with the new one in its place, because both are one wish of the player.</summary>
    internal static void Hand(World world, IReadOnlyList<(Entity Person, Job Job)> people, Entity site)
    {
        foreach (var (person, job) in people)
        {
            world.Set(person, job with { Workplace = site.Id });
        }
    }

    /// <summary>All people of the place are free again.</summary>
    internal static void Release(World world, Entity place)
    {
        foreach (var person in HireSystem.Workers(world, place))
        {
            world.Remove<Job>(person);
        }
    }
}

/// <summary>The person found nothing to do at the site, because the city lacks a good. Who came alone leaves after a while.</summary>
/// <param name="Site">The site. At another one, the time begins again.</param>
/// <param name="Since">The tick of the first look.</param>
public sealed record Waits(int Site, long Since);
