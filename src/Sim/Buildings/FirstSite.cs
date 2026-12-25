using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Buildings;

/// <summary>The player wants this site before all others. Only one site of a city has it.</summary>
/// <param name="Since">The tick of the order.</param>
public sealed record FirstSite(long Since);

/// <summary>Which site gets its goods and its people before which other one.</summary>
public static class SiteOrder
{
    /// <summary>The other site gets its goods before this one: it is the first one, or it is older.</summary>
    /// <param name="world">The world.</param>
    /// <param name="other">The other site.</param>
    /// <param name="site">A site, or <c>default</c> for a building that nobody ordered yet.</param>
    public static bool IsBefore(World world, Entity other, Entity site) =>
        other != site && !world.Has<FirstSite>(site) && (world.Has<FirstSite>(other) || site == default || other.Id < site.Id);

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
