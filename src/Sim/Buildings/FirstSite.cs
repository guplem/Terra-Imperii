using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Buildings;

/// <summary>The player wants this site before all others. Only one site of a city has it.</summary>
/// <param name="Since">The tick of the order.</param>
public sealed record FirstSite(long Since);

/// <summary>
/// The player ordered this site while an old building still stood in its place. Its family is out since then, so it keeps the place
/// of the order.
/// </summary>
/// <param name="At">The tick of the order.</param>
public sealed record Ordered(long At);

/// <summary>Which site gets its goods and its people before which other one.</summary>
public static class SiteOrder
{
    /// <summary>The other site gets its goods before this one: it is the first one, or it is older.</summary>
    /// <param name="world">The world.</param>
    /// <param name="other">The other site.</param>
    /// <param name="site">A site, or <c>default</c> for a building that nobody ordered yet.</param>
    public static bool IsBefore(World world, Entity other, Entity site) =>
        other != site && !world.Has<FirstSite>(site) && (world.Has<FirstSite>(other) || site == default || Turn(world, other).CompareTo(Turn(world, site)) < 0);

    /// <summary>The tick of the order of this site, or of the building that comes in the place of this one.</summary>
    public static long Since(World world, Entity site) =>
        world.TryGet<Ordered>(site, out var order) ? order.At
        : world.TryGet<Site>(site, out var here) ? here.Since
        : world.TryGet<Demolition>(site, out var old) ? old.Since : world.Now;

    /// <summary>The sites, and the buildings that go away for a new one, in the order in which they get their goods.</summary>
    internal static IEnumerable<Entity> All(World world, int city) =>
        Ownership.All<Site>(world, city).Select(item => item.Entity)
            .Concat(Ownership.All<Demolition>(world, city).Where(item => item.Component.Next is not null).Select(item => item.Entity))
            .OrderByDescending(world.Has<FirstSite>).ThenBy(site => Turn(world, site));

    /// <summary>
    /// The units that others get before this site. A building that goes away for a new one counts from its first moment, because
    /// nobody can wait for its goods in the open.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="site">A site, or <c>default</c> for a building that nobody ordered yet.</param>
    /// <param name="good">The good.</param>
    /// <param name="room">What a site still needs.</param>
    /// <param name="counts">The sites that can get these goods, or all of them.</param>
    public static int Promised(World world, int city, Entity site, Good good, Func<Entity, int> room, Func<Entity, bool>? counts = null)
    {
        var units = 0;
        void See(Entity other, int needs)
        {
            if (needs > 0 && IsBefore(world, other, site) && counts?.Invoke(other) != false)
            {
                units += needs;
            }
        }
        foreach (var (other, _) in Ownership.All<Site>(world, city))
        {
            See(other, room(other));
        }
        foreach (var (old, demolition) in Ownership.All<Demolition>(world, city))
        {
            See(old, demolition.Next?.Kind.Cost[good] ?? 0);
        }
        return units;
    }

    private static (long, int) Turn(World world, Entity site) => (Since(world, site), site.Id);

    internal static Refusal Choose(World world, Entity site, bool isOn)
    {
        if (!world.Has<Building>(site))
        {
            return Refusal.Gone;
        }
        if (!world.Has<Site>(site))
        {
            return Refusal.WrongPlace;
        }
        var city = Ownership.Of(world, site);
        foreach (var (other, _) in Ownership.All<FirstSite>(world, city))
        {
            if (isOn || other == site)
            {
                world.Remove<FirstSite>(other);
            }
        }
        if (isOn)
        {
            world.Set(site, new FirstSite(world.Now));
        }
        return Refusal.None;
    }
}
