using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// The walk between the home and the work. Each place prefers who lives near it, and more so with each metre. Who walks far gives
/// the work back when somebody near it is free. As long as nobody is, people walk, because somebody must. Whom the player sends
/// goes in each case.
/// </summary>
internal sealed class WorkWalks(Ways ways)
{
    /// <summary>In metres. A shorter walk makes no difference.</summary>
    private const int Short = NearStore.LongWalk / 2;

    /// <summary>A metre of the daily walk counts as much as so many metres of the way now, because the person walks it each day.</summary>
    private const int EachDay = 4;

    // The answers of one tick. Many people have the same home and the same work.
    private readonly Dictionary<(int Home, int Work), int> _walks = [];
    private long _now = -1;

    /// <summary>In cells: so much farther away seems a person whose home is far from the work.</summary>
    public static int Extra(World world, Entity person, Building work) => world.TryGet<Resident>(person, out var resident)
        && world.TryGet<Building>(new(resident.Home), out var home) ? Math.Max(0, HomeSystem.Metres(home, work) - Short) * EachDay * 1000 / Land.CellSize : 0;

    /// <summary>One of these free people lives at half of the way or less, so this person can stay near the own home.</summary>
    public bool HasNearer(World world, Entity person, Entity workplace, IReadOnlyList<Entity> free)
    {
        if (free.Count == 0 || Walk(world, person, workplace) is not (> NearStore.LongWalk and var own))
        {
            return false;
        }
        foreach (var other in free)
        {
            if (Walk(world, other, workplace) is { } way && way <= own / 2)
            {
                return true;
            }
        }
        return false;
    }

    // In metres, or null for a person without a home.
    private int? Walk(World world, Entity person, Entity workplace)
    {
        if (_now != world.Now)
        {
            _now = world.Now;
            _walks.Clear();
        }
        if (!world.TryGet<Resident>(person, out var resident) || !world.TryGet<Building>(new(resident.Home), out var home))
        {
            return null;
        }
        return _walks.TryGetValue((resident.Home, workplace.Id), out var known) ? known
            : _walks[(resident.Home, workplace.Id)] = NearStore.InMetres(ways.Distance(world, home.Entrance, Actions.Reach.Goal(world, workplace)));
    }
}
