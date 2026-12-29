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
    // The answers of one tick. Many people have the same home and the same work.
    private readonly Dictionary<(int Home, int Work), bool> _near = [];
    private readonly Dictionary<int, bool> _hasHome = [];
    private long _now = -1;

    /// <summary>The work is for the people who live nearer.</summary>
    public bool IsForOthers(World world, Entity person, Entity workplace)
    {
        if (_now != world.Now)
        {
            _now = world.Now;
            _near.Clear();
            _hasHome.Clear();
        }
        return world.TryGet<Resident>(person, out var resident) && world.Has<Building>(new(resident.Home)) && world.TryGet<Building>(workplace, out var work)
            && !IsNear(world, new(resident.Home), workplace, work) && HasHome(world, workplace, work);
    }

    // Somebody lives near this work.
    private bool HasHome(World world, Entity workplace, Building work)
    {
        if (!_hasHome.TryGetValue(workplace.Id, out var known))
        {
            foreach (var (home, _) in Ownership.All<Household>(world, Ownership.Of(world, workplace)))
            {
                if (IsNear(world, home, workplace, work))
                {
                    known = true;
                    break;
                }
            }
            _hasHome[workplace.Id] = known;
        }
        return known;
    }

    /// <summary>A quick look over the straight line.</summary>
    public static bool IsLong(World world, Entity person, Building work) => world.TryGet<Resident>(person, out var resident)
        && world.TryGet<Building>(new(resident.Home), out var home) && HomeSystem.Metres(home, work) > NearStore.LongWalk;

    // The straight line is the least, so the real walk matters only for what looks near: a river can lie between.
    private bool IsNear(World world, Entity home, Entity workplace, Building work) => _near.TryGetValue((home.Id, workplace.Id), out var known) ? known
        : _near[(home.Id, workplace.Id)] = world.Get<Building>(home) is var place && HomeSystem.Metres(place, work) <= NearStore.LongWalk
            && NearStore.InMetres(ways.Distance(world, place.Entrance, Actions.Reach.Goal(world, workplace))) <= NearStore.LongWalk * 2;
}
