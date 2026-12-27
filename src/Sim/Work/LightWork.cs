using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;

namespace Terra.Sim.Work;

/// <summary>
/// Whom the city asks first for an open job. Old people take light work, and who keeps a home stays free when somebody else
/// is near. It is only a wish: with nobody else, each adult takes each job, and nobody leaves a job for it.
/// </summary>
internal static class LightWork
{
    /// <summary>In cells. A longer walk each day is worse than the wrong person.</summary>
    private const int Wish = 40;

    /// <summary>How much farther this person seems for the job, in cells.</summary>
    public static int Reluctance(World world, Entity person, Role role)
    {
        var isLight = role is Role.School or Role.Weaver or Role.Potter or Role.Water or Role.Market;
        return (Keepers.HomeOf(world, person) != null && role != Role.Store ? Wish : 0) + (!Keepers.IsOld(world, person) ? 0 : isLight ? -Wish : role != Role.Store ? Wish : 0);
    }
}
