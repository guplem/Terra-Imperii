using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>The way of one person, who remembers a new wall and the next place of a long walk.</summary>
public sealed partial class Ways
{
    /// <summary>
    /// The next cell for this person. A person who meets a new wall takes a <see cref="Detour"/>. Else the old way
    /// calls the person back to the wall at the next step.
    /// </summary>
    internal Cell Next(World world, Entity person, Cell from, Cell goal)
    {
        var step = Look(world, person, from, goal);
        if (step.Lead is { } lead)
        {
            world.Set(person, lead);
        }
        if (step.ForgetsDetour)
        {
            world.Remove<Detour>(person);
        }
        if (step.Detour is { } detour)
        {
            world.Set(person, detour);
        }
        return step.Cell;
    }

    /// <summary>The same cell, for somebody who only asks: the person remembers nothing new.</summary>
    internal Cell Foresee(World world, Entity person, Cell from, Cell goal) => Look(world, person, from, goal).Cell;

    private PersonStep Look(World world, Entity person, Cell from, Cell goal)
    {
        Refresh(world);
        var start = _map.Index(from);
        if (_map.WayOut(start) != start)
        {
            return new(_map.At(_map.WayOut(start)));
        }
        var lead = Leading(world, person, start, goal);
        goal = lead?.At ?? world.Get<Waypoint>(person)!.At;
        if (!IsLate)
        {
            return new(_map.At(Known(world, goal).Next(start)), lead);
        }
        var forgets = false;
        if (world.TryGet<Detour>(person, out var detour))
        {
            if (detour.Goal == goal && Beat(_map.Index(goal), world.Now) <= detour.Since)
            {
                return new(_map.At(Fresh(world, goal).Next(start)), lead);
            }
            forgets = true;
        }
        // The old map can have no way where the new one has a short one. It must not search the whole land for that.
        return Open(world, start, goal, Far + Leg) is { } next
            ? new(_map.At(next), lead, forgets)
            : new(_map.At(Fresh(world, goal).Next(start)), lead, forgets, new(goal, world.Now));
    }

    // The place to search the way to: the goal, or a waypoint of a long walk. It is null while the known one is still good.
    private Waypoint? Leading(World world, Entity person, int start, Cell goal)
    {
        if (world.TryGet<Waypoint>(person, out var known) && known.Goal == goal)
        {
            var at = _map.Index(known.At);
            if (known.At == goal || (_blocks.Node(start) != _blocks.Node(at) && _blocks.Region(start) == _blocks.Region(at)))
            {
                return null;
            }
        }
        // A closed cell has no node. The exact search ends such a walk.
        var (here, end) = (_blocks.Node(start), _blocks.Node(_map.Index(goal)));
        var next = goal;
        if (here != 0 && end != 0 && _blocks.Cost(here, end) is > Far and < FlowField.NoWay and var cost)
        {
            next = _map.At(_blocks.Ahead(here, end, ((cost - (Leg / 2)) / Leg) * Leg));
        }
        return new(goal, next);
    }

    // The next cell, and what the person remembers from now on.
    private readonly record struct PersonStep(Cell Cell, Waypoint? Lead = null, bool ForgetsDetour = false, Detour? Detour = null);
}
