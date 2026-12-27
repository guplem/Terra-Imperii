using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>What the ways know about deep water. No way on foot goes through it: see <see cref="SwimRules"/>.</summary>
public sealed partial class Ways
{
    private SwimPlace[]? _swims;

    /// <summary>The body swims here. A floor over the water is dry.</summary>
    public bool IsDeep(World world, Cell cell)
    {
        Refresh(world);
        return travel == Travel.Feet && Placement.TheLand(world).Has(cell) && _map.IsDeep(_map.Index(cell));
    }

    /// <summary>A bridge is over this cell.</summary>
    internal bool HasFloor(World world, Cell cell)
    {
        Refresh(world);
        return IsOverFloor(cell);
    }

    /// <summary>All places where people can swim over.</summary>
    internal SwimPlace[] Swims(World world)
    {
        Refresh(world);
        return _swims ??= SwimPlaces.Of(Placement.TheLand(world));
    }

    /// <summary>The straight ways from deep water to a bank.</summary>
    internal IEnumerable<SwimPlace> OutOfWater(World world, Cell from) =>
        SwimPlaces.Out(Placement.TheLand(world), from, cell => Cost(world, cell) > 0 && !IsOverFloor(cell));

    /// <summary>Both banks are open, and no floor is over the water.</summary>
    internal bool IsClear(World world, SwimPlace place)
    {
        if (Cost(world, place.From) == 0 || Cost(world, place.To) == 0 || IsOverFloor(place.From) || IsOverFloor(place.To))
        {
            return false;
        }
        var (c, r) = (Math.Sign(place.To.C - place.From.C), Math.Sign(place.To.R - place.From.R));
        for (var at = new Cell(place.From.C + c, place.From.R + r); at != place.To; at = new(at.C + c, at.R + r))
        {
            if (!_map.IsDeep(_map.Index(at)))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// About the cost of the way on foot, or <see cref="FlowField.NoWay"/>. It comes from the parts of the map, so it is cheap
    /// also for a far goal.
    /// </summary>
    internal int About(World world, Cell from, Cell goal)
    {
        Refresh(world);
        var (start, end) = (_map.Outside(_map.Index(from)), _map.Index(goal));
        return _blocks.Region(start) is var region && region != 0 && region == _blocks.Region(end)
            ? _blocks.Cost(_blocks.Node(start), _blocks.Node(end))
            : FlowField.NoWay;
    }

    private bool IsOverFloor(Cell cell) => _map.IsFloor(_map.Index(cell));

    // Null when no deep water has to do with the step.
    private bool? IsInWater(World world, Cell from, Cell to, bool swims)
    {
        if (travel != Travel.Feet || !Placement.TheLand(world).Has(to))
        {
            return null;
        }
        var (here, there) = (_map.Index(from), _map.Index(to));
        var isIn = _map.IsDeep(here);
        if (_map.IsDeep(there))
        {
            // Somebody with a load can be in the water too, when a bridge went away.
            return (swims || isIn) && _map.LetsSwim(here, there) && OutOfWater(world, to).Any();
        }
        return isIn ? _map[there] > 0 && _map.LetsThrough(here, there) : null;
    }

    /// <summary>
    /// Two bodies can come together on foot. Each of them can be in a house, beside a slanted wall or in the water now: who is
    /// there comes out again.
    /// </summary>
    internal bool CanMeet(World world, Cell one, Cell other)
    {
        if (IsDeep(world, other))
        {
            return one == other || OutOfWater(world, other).Any(place => CanReach(world, one, place.To));
        }
        return one == other || CanComeTo(world, one, _map.At(_map.Outside(_map.Index(other))));
    }

    private bool CanReachFromWater(World world, Cell from, Cell goal)
    {
        var region = _blocks.Region(_map.Index(goal));
        return region != 0 && OutOfWater(world, from).Any(place => _blocks.Region(_map.Index(place.To)) == region);
    }

    private int DistanceFromWater(World world, Cell from, Cell goal)
    {
        var best = OutOfWater(world, from).Where(place => CanReach(world, place.To, goal)).OrderBy(place => place.Length).First();
        return (best.Length * SwimRules.Cost / CostMap.Flat) + Distance(world, best.To, goal);
    }
}
