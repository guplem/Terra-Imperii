using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Paths;

namespace Terra.Sim.Work;

/// <summary>
/// The walk between the home and the work. Nobody chooses alone a work that is a long walk away while others live near it.
/// As long as nobody lives there, people walk, because somebody must. Whom the player sends goes in each case.
/// </summary>
internal sealed class WorkWalks(Ways ways)
{
    /// <summary>The work is for the people who live nearer.</summary>
    public bool IsForOthers(World world, Entity person, Entity workplace)
    {
        if (!world.TryGet<Resident>(person, out var resident) || !world.TryGet<Building>(new(resident.Home), out var home) || !world.TryGet<Building>(workplace, out var work)
            || IsNear(world, home, workplace, work))
        {
            return false;
        }
        foreach (var (other, _) in Ownership.All<Household>(world, Ownership.Of(world, workplace)))
        {
            if (IsNear(world, world.Get<Building>(other), workplace, work))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>A quick look over the straight line.</summary>
    public static bool IsLong(World world, Entity person, Building work) => world.TryGet<Resident>(person, out var resident)
        && world.TryGet<Building>(new(resident.Home), out var home) && HomeSystem.Metres(home, work) > NearStore.LongWalk;

    // The straight line is the least, so the real walk matters only for what looks near: a river can lie between.
    private bool IsNear(World world, Building home, Entity workplace, Building work) => HomeSystem.Metres(home, work) <= NearStore.LongWalk
        && NearStore.InMetres(ways.Distance(world, home.Entrance, Actions.Reach.Goal(world, workplace))) <= NearStore.LongWalk * 2;
}
