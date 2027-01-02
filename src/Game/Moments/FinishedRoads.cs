using Godot;
using Terra.Game.Land;
using Terra.Play.Cities;
using Terra.Play.Roads;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Moments;

/// <summary>
/// Finds the moment when a road is ready. Each cell of a road is one building of the rules, so this class waits until
/// the last cell that touches the others has its stone. The roads of a neighbor are not news for the player.
/// </summary>
internal sealed class FinishedRoads(SimWorld world, LandView land, RoadCity city)
{
    private readonly HashSet<Cell> _done = [];
    private HashSet<Cell>? _open;
    private long _seen = -1;

    /// <summary>Reads the world again after a tick.</summary>
    public void Follow()
    {
        if (world.Revision<Site>() == _seen)
        {
            return;
        }
        _seen = world.Revision<Site>();
        var roads = world.All<Building>().Where(item => item.Component.Role == Role.Road && !world.IsForeign(item.Entity.Id))
            .ToDictionary(item => new Cell(item.Component.Column, item.Component.Row), item => world.Has<Site>(item.Entity));
        var open = roads.Where(road => road.Value).Select(road => road.Key).ToHashSet();
        var fresh = (_open ?? []).Where(cell => roads.TryGetValue(cell, out var waits) && !waits).ToList();
        _open = open;
        _done.UnionWith(fresh);
        foreach (var cell in fresh)
        {
            if (_done.Contains(cell) && Whole(cell, open) is { } road)
            {
                _done.ExceptWith(road);
                var place = city.Shape.At(cell);
                Moments.Show(Moment.RoadReady, new(place.X, land.HeightAt(place.X, place.Y), place.Y));
            }
        }
    }

    // All new cells that touch this one, or null when one of them still waits.
    private HashSet<Cell>? Whole(Cell start, HashSet<Cell> open)
    {
        HashSet<Cell> found = [start];
        Queue<Cell> next = new([start]);
        while (next.TryDequeue(out var cell))
        {
            for (var i = 0; i < 9; i++)
            {
                var near = new Cell(cell.C - 1 + (i % 3), cell.R - 1 + (i / 3));
                if (open.Contains(near))
                {
                    return null;
                }
                if (_done.Contains(near) && found.Add(near))
                {
                    next.Enqueue(near);
                }
            }
        }
        return found;
    }
}
