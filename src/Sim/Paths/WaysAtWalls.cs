using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>The true walls of the buildings that stand aslant. The search for a way knows only closed cells.</summary>
public sealed partial class Ways
{
    /// <summary>Feet go through a door, and wheels never do.</summary>
    internal bool HasDoors => travel == Travel.Feet;

    /// <summary>
    /// A slanted wall can be near to this place. Each walker asks this in each tick, so it comes from the last map: ask it
    /// after a question about the way.
    /// </summary>
    internal bool HasWalls(Position at) => _map.HasSlants && !_map.Walls(_map.Index(Cell.Of(at))).IsEmpty;

    /// <summary>The slanted buildings whose wall can be near to a place in this cell.</summary>
    internal ReadOnlySpan<Building> Walls(World world, Cell cell)
    {
        Refresh(world);
        return _map.Walls(_map.Index(cell));
    }

    /// <summary>
    /// The same as <see cref="IsOpen"/> for a body that comes to the true wall: a cell that a slanted wall cuts is open. Ask
    /// the wall too.
    /// </summary>
    internal bool IsOpenToWalls(World world, Cell from, Cell to, bool swims)
    {
        Refresh(world);
        var (here, there) = (_map.Index(from), _map.Index(to));
        if (_map.IsSoft(here))
        {
            // Everybody can leave closed ground, but this cell is no closed ground: from here, a cliff stays closed.
            return _map.IsSoft(there) || _map[there] > 0 || (swims && _map.IsDeep(there));
        }
        return (_map.IsSoft(there) && _map[here] > 0) || IsOpen(world, from, to, swims);
    }

    /// <summary>
    /// The same for a body that the player leads: the cells of a building are open. Ask its solid parts too.
    /// </summary>
    internal bool IsOpenToLed(World world, Cell from, Cell to, bool swims)
    {
        Refresh(world);
        return _map.LetsLed(_map.Index(from), _map.Index(to), swims) ?? IsOpen(world, from, to, swims);
    }

    /// <summary>
    /// The same as <see cref="CanReach"/>, also for somebody who stands in a cell that a slanted wall cuts. The walk ends
    /// beside that cell.
    /// </summary>
    internal bool CanComeTo(World world, Cell from, Cell goal) =>
        CanReach(world, from, goal) || (EndOf(goal) is var end && end != goal && CanReach(world, from, end));

    /// <summary>The place is in a slanted building, and the other one is not.</summary>
    internal bool IsBehindWall(World world, Position from, Position at)
    {
        foreach (var building in Walls(world, Cell.Of(at)))
        {
            if (building.Holds(at) && !building.Holds(from))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The cell from which a walker looks for the way. In a cell that a slanted wall cuts, it is the nearest open one, but
    /// nobody goes back to it: the wall can push a walker out of its cell, and that would go on for ever.
    /// </summary>
    internal Cell StartOf(Position at) => Cell.Of(at) is var cell && _map.HasSlants && _map.IsSoft(_map.Index(cell)) ? _map.At(_map.Nearest(_map.Index(cell), at)) : cell;

    /// <summary>
    /// The end of a walk to this cell. Nobody walks into a cell that a slanted wall cuts, so the walk ends beside it.
    /// It asks the last map, as <see cref="HasWalls"/> does.
    /// </summary>
    internal Cell EndOf(Cell goal) =>
        _map.HasSlants && _map.IsSoft(_map.Index(goal)) ? _map.At(_map.NearestOpen(_map.Index(goal))) : goal;

    /// <summary>A body can stand in this cell, when it does not touch the wall.</summary>
    internal bool HasGround(World world, Cell cell)
    {
        Refresh(world);
        return _map[_map.Index(cell)] > 0 || _map.IsSoft(_map.Index(cell));
    }

    /// <summary>
    /// The place itself, or the nearest one with some air to the slanted walls. Only who was in a building stays in it: one
    /// step past a corner can end some millimetres inside.
    /// </summary>
    internal Position KeepOff(World world, Position from, Position at, int air)
    {
        foreach (var building in Walls(world, Cell.Of(at)))
        {
            at = building.Holds(from) ? at : building.Walls.Clear(at, air);
        }
        return at;
    }

    /// <summary>
    /// A good place for a walker near this one, in the same open cell. In another cell, the walker would never come to the
    /// next one and stand there for ever. The middle of an open cell always has enough air.
    /// </summary>
    internal Position Beside(World world, Position place, int air)
    {
        var cell = Cell.Of(place);
        if (_map[_map.Index(cell)] == 0)
        {
            return place;
        }
        var free = place;
        foreach (var building in Walls(world, cell))
        {
            free = building.Walls.Clear(free, air);
        }
        foreach (var building in Walls(world, cell))
        {
            // In a narrow lane, the air to one house can be the wall of the other one.
            free = building.Holds(free) ? cell.Center : free;
        }
        return Cell.Of(free) == cell ? free : cell.Center;
    }

    /// <summary>
    /// The next place of a person in a slanted building or before its door, or null everywhere else. A wall can cut a cell, so
    /// the cell does not say if the person is inside. It asks the last map, as <see cref="HasWalls"/> does.
    /// </summary>
    internal Position? OutOfSlant(Position at)
    {
        if (!_map.HasSlants)
        {
            return null;
        }
        var cell = _map.Index(Cell.Of(at));
        foreach (var building in _map.Walls(cell))
        {
            if (building.Holds(at) || Doorway.IsBetweenPosts(building, at))
            {
                return Doorway.Out(building, at);
            }
        }
        foreach (var building in _map.IsSoft(cell) ? _map.Walls(cell) : [])
        {
            if (Doorway.IsAt(building, at))
            {
                return building.Entrance.Center;
            }
        }
        return null;
    }
}
