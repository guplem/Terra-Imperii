using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Wilds;

/// <summary>Each source with the cell from which people gather it. It is a cache: it reads the list again after a visit.</summary>
internal sealed class WildMap
{
    private (Entity Entity, Wild Wild, Cell Cell)[] _all = [];
    private World? _world;
    private long _seen;

    public (Entity Entity, Wild Wild, Cell Cell)[] Read(World world)
    {
        var now = world.Revision<Wild>();
        if (_world != world || _seen != now)
        {
            var known = _world == world ? _all : [];
            (_world, _seen) = (world, now);
            _all = Join(world, known);
        }
        return _all;
    }

    // A source never moves, so only a new one needs a look at the land. Both lists are in the order of the numbers.
    private static (Entity, Wild, Cell)[] Join(World world, (Entity Entity, Wild Wild, Cell Cell)[] known)
    {
        var all = world.All<Wild>();
        var sources = new (Entity, Wild, Cell)[all.Count];
        var next = 0;
        for (var i = 0; i < sources.Length; i++)
        {
            var (entity, wild) = all[i];
            while (next < known.Length && known[next].Entity.Id < entity.Id)
            {
                next++;
            }
            sources[i] = (entity, wild, next < known.Length && known[next].Entity == entity ? known[next].Cell : Reach.Goal(world, entity));
        }
        return sources;
    }
}
