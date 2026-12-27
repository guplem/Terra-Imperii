using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;

namespace Terra.Sim.Water;

/// <summary>
/// Lets the water flow after a change of the canals, and tells each plot how much it gets. In all other ticks it does
/// nothing, so a growing field stays free.
/// </summary>
public sealed class WaterSystem : ISystem
{
    private World? _world;
    private (long, long, long) _seen;
    private IReadOnlyList<Cell> _canals = [];

    public void Tick(World world)
    {
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Field>());
        if (_world == world && _seen == now)
        {
            return;
        }
        var hasNewField = _world != world || _seen.Item3 != now.Item3;
        (_world, _seen) = (world, now);
        Flow(world);
        var canals = WaterPlaces.Canals(world);
        if (hasNewField || !canals.SequenceEqual(_canals))
        {
            Wet(world, canals);
        }
        _canals = canals;
    }

    /// <summary>The first look at a new game.</summary>
    internal static void Settle(World world)
    {
        Flow(world);
        Wet(world, WaterPlaces.Canals(world));
    }

    private static void Flow(World world)
    {
        var ready = world.All<Building>().Where(item => item.Component.Role == Role.Canal && !world.Has<Site>(item.Entity)).ToArray();
        if (ready.Length == 0)
        {
            return;
        }
        var land = Placement.TheLand(world);
        var levels = Canals.Levels(land, new CellMarks(ready.Select(item => item.Component.Entrance)));
        foreach (var (entity, building) in ready)
        {
            var channel = levels.TryGetValue(building.Entrance, out var level)
                ? new Channel(level, true)
                : new Channel(Canals.HighestLevel(land, building.Entrance), false);
            if (!world.TryGet<Channel>(entity, out var old) || old != channel)
            {
                world.Set(entity, channel);
            }
        }
    }

    private static void Wet(World world, IReadOnlyList<Cell> canals)
    {
        var (land, climate) = (Placement.TheLand(world), Climate.Of(world));
        foreach (var (entity, plot) in world.All<Plot>())
        {
            var water = WaterPlaces.At(land, canals, Cell.Of(world.Get<Position>(entity)));
            if (water != plot.Water)
            {
                world.Set(entity, plot.WithWater(water, world.Now, climate));
            }
        }
    }
}
