using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>
/// Who cooks tonight. It is the keeper. But in winter, a keeper who works longer in warm clothes comes home late. Then the adult who is
/// free first cooks, and the keeper eats from the hot pot later. So clothes cost no supper, and the supper costs no work.
/// </summary>
internal static class Cooks
{
    /// <summary>The home where this person cooks tonight, or null.</summary>
    internal static Entity? HomeOf(World world, Entity person) =>
        world.TryGet<Resident>(person, out var resident) && new Entity(resident.Home) is var home && Of(world, home) == person ? home : null;

    /// <summary>The cook of this home, or null when nobody keeps it.</summary>
    internal static Entity? Of(World world, Entity home)
    {
        if (!world.TryGet<Keeper>(home, out var keeper) || keeper.Person == 0)
        {
            return null;
        }
        var cook = new Entity(keeper.Person);
        if (!WorksLonger(world, cook))
        {
            return cook;
        }
        var first = int.MaxValue;
        foreach (var (person, resident) in world.All<Resident>())
        {
            if (resident.Home == home.Id && Keepers.CanKeep(world, person) && !WorksLonger(world, person) && NeedPlan.BedtimeOf(person) is var hour && hour < first)
            {
                (cook, first) = (person, hour);
            }
        }
        return cook;
    }

    /// <summary>The winter day of this person ends later, because the walk home in the dark is no danger in warm clothes.</summary>
    internal static bool WorksLonger(World world, Entity person) => Clock.IsWinter(world.Now) && world.Has<Job>(person) && Garment.IsWarm(world, person);
}
