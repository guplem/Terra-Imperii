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

    /// <summary>The next cell of the same work is not farther than this, in cells.</summary>
    private const int NextCell = 20;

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
    /// The cells near this one with the same work and nobody, the nearest one first. It is empty for every other site. Water
    /// can lie between them, so who sends somebody there looks for a way.
    /// </summary>
    public static IReadOnlyList<Entity> NextCells(World world, Entity cell)
    {
        if (!IsCell(world, cell))
        {
            return [];
        }
        var building = world.Get<Building>(cell);
        var (city, isDown, taken) = (Ownership.Of(world, cell), world.Has<Demolition>(cell), world.All<Job>().Select(item => item.Component.Workplace).ToHashSet());
        return
        [
            .. Ownership.All<Building>(world, city)
                .Where(item => item.Entity != cell && item.Component.Type == building.Type && !taken.Contains(item.Entity.Id)
                    && (isDown ? world.Has<Demolition>(item.Entity) : world.Has<Site>(item.Entity)) && Apart(item.Component, building) <= NextCell)
                .OrderBy(item => Apart(item.Component, building)).ThenBy(item => item.Entity.Id).Select(item => item.Entity),
        ];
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

    private static int Apart(Building a, Building b) => Math.Max(Math.Abs(a.Column - b.Column), Math.Abs(a.Row - b.Row));
}

/// <summary>The person found nothing to do at the own place, because the city lacks a good or has enough. Who came alone leaves after a while.</summary>
/// <param name="Site">The site or the workplace. At another one, the time begins again.</param>
/// <param name="Since">The tick of the first look.</param>
public sealed record Waits(int Site, long Since);
