using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;

namespace Terra.Play.Time;

/// <summary>
/// The temples with light. Nobody works in a temple, but its fire and its lamps never go out. A temple of others is dark
/// while nobody of us looks at it, as all their houses are.
/// </summary>
internal static class TempleFires
{
    public static IEnumerable<int> Lit(World world)
    {
        var isVeiled = !Vision.Of(world).IsAbsolute;
        return world.All<Building>()
            .Where(item => item.Component.Role == Role.Temple && Storage.IsReady(world, item.Entity)
                && (!isVeiled || !world.IsForeign(item.Entity.Id) || Sights.Of(world, Ownership.FirstCity, item.Entity) == View.Seen))
            .Select(item => item.Entity.Id);
    }
}
