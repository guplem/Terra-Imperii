using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Terrain;

namespace Terra.Sim.Paths;

/// <summary>
/// Finds the way for everybody. It is a cache: each answer depends only on the land and the buildings, so it is not
/// part of the state. The systems of one world share one.
/// </summary>
/// <param name="travel">What goes there. Each kind of travel has its own map of the costs.</param>
public sealed partial class Ways(Travel travel = Travel.Feet)
{
    // A fixed number of fields is a trap: with more goals than that, each walker throws away the field of another one.
    private const int KeepTicks = 300;

    /// <summary>A change of the map reaches the plans of all walkers after this time, at most.</summary>
    internal const int NewsTicks = 200;

    /// <summary>A way that costs more is only about right: 60 cells of flat grass. The exact search costs too much.</summary>
    internal const int Far = 600;

    /// <summary>A long walk stops the search at the next of these costs before the goal.</summary>
    private const int Leg = 240;

    /// <summary>Knows every change of the map.</summary>
    private const long Now = long.MaxValue;

    // The usual fields hear of a change at the beat of their goal. The fresh ones are for the walkers who met a wall
    // before that, and they know everything.
    private readonly Dictionary<int, FlowField> _fields = [];
    private readonly Dictionary<int, FlowField> _fresh = [];

    // Dropped fields and their pages, for the next goals.
    private readonly Stack<FlowField> _spare = new();
    private readonly Stack<int[]> _pages = new();
    private FlowField? _around;
    private World? _world;
    private CostMap _map = null!;
    private Blocks _blocks = null!;
    private (long, long, long, long, long, long) _seen;
    private long _cleanedAt;
    private readonly Ways?[] _others = new Ways?[Enum.GetValues<Travel>().Length];

    // The changes of the map since the start of this cache. A field remembers how many of them it knows.
    private readonly List<(long Tick, List<OldCost> Cells)> _changes = [];
    private int _told;

    /// <summary>The ways for another kind of travel. A world with no cart never pays for the map of the wheels.</summary>
    public Ways For(Travel other) => other == travel ? this : _others[(int)other] ??= new(other);

    /// <summary>The cost of a cell. Flat grass costs 10, and a cost of 20 makes a walker twice as slow.</summary>
    public int Cost(World world, Cell cell)
    {
        Refresh(world);
        return _map[_map.Index(cell)];
    }

    /// <summary>The same for the speed of somebody who is there.</summary>
    public int Ease(World world, Cell cell)
    {
        Refresh(world);
        return _map.Ease(_map.Index(cell));
    }

    /// <summary>
    /// A body can go from one cell to a cell beside it. The only way into a building and out of it is the door.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="from">The cell of the body.</param>
    /// <param name="to">The cell beside it.</param>
    /// <param name="swims">Deep water near a bank is open for this body.</param>
    public bool IsOpen(World world, Cell from, Cell to, bool swims = false)
    {
        Refresh(world);
        var (here, there) = (_map.Index(from), _map.Index(to));
        return from == to || (IsInWater(world, from, to, swims) ?? _map.LetsThrough(here, there));
    }

    /// <summary>The step goes along a bridge, or onto it.</summary>
    internal bool IsAlongFloor(World world, Cell from, Cell to)
    {
        Refresh(world);
        return _map.IsAlongFloor(_map.Index(from), _map.Index(to));
    }

    public bool CanReach(World world, Cell from, Cell goal)
    {
        Refresh(world);
        var region = _blocks.Region(_map.Outside(_map.Index(from)));
        return region != 0 ? region == _blocks.Region(_map.Index(goal)) : IsDeep(world, from) && CanReachFromWater(world, from, goal);
    }

    /// <summary>
    /// The cost of the whole way, or <see cref="int.MaxValue"/> if there is none. It is exact up to <see cref="Far"/>.
    /// </summary>
    public int Distance(World world, Cell from, Cell goal)
    {
        if (!CanReach(world, from, goal))
        {
            return FlowField.NoWay;
        }
        if (IsDeep(world, from))
        {
            return DistanceFromWater(world, from, goal);
        }
        var start = _map.Outside(_map.Index(from));
        var cost = Known(world, goal).Cost(start, Far);
        if (cost != FlowField.NoWay)
        {
            return cost;
        }
        // The answer must not say how far the field already is, so it comes from the blocks.
        var about = _blocks.Cost(_blocks.Node(start), _blocks.Node(_map.Index(goal)));
        // The way can be so new that the field does not know it yet.
        cost = about <= Far ? Fresh(world, goal).Cost(start, Far) : cost;
        return cost != FlowField.NoWay ? cost : Math.Max(Far + 1, about);
    }

    /// <summary>
    /// Says of a cell if one of these places is so near, with one search for all of them. Ask it only in the same tick, and
    /// before the next call.
    /// </summary>
    internal Func<Cell, bool> Around(World world, IEnumerable<Cell> places, int most)
    {
        Refresh(world);
        FlowField? field = null;
        foreach (var place in places.Select(_map.Index))
        {
            if (field == null)
            {
                field = (_around ??= New()).Start(place, Now);
            }
            else
            {
                field.Add(place);
            }
        }
        return cell => field?.Cost(_map.Index(cell), most) is not (null or FlowField.NoWay);
    }

    /// <summary>
    /// The cost of the way from a cell to this place, or null when it is more than <paramref name="most"/>. Ask it only in the
    /// same tick, and before the next call of this or of <see cref="Around"/>.
    /// </summary>
    internal Func<Cell, int?> CostsFrom(World world, Cell place, int most)
    {
        Refresh(world);
        var field = (_around ??= New()).Start(_map.Index(place), Now);
        var land = Placement.TheLand(world);
        return cell => land.Has(cell) && field.Cost(_map.Index(cell), most) is var cost and not FlowField.NoWay ? cost : null;
    }

    /// <summary>
    /// The next cell on the best way. It is <paramref name="from"/> at the goal. On closed ground, it is the way out.
    /// </summary>
    public Cell Next(World world, Cell from, Cell goal)
    {
        Refresh(world);
        var start = _map.Index(from);
        var exit = _map.WayOut(start);
        return _map.At(exit != start ? exit : Open(world, start, goal) ?? Fresh(world, goal).Next(start));
    }

    /// <summary>
    /// The next cell for this person. A person who meets a new wall takes a <see cref="Detour"/>. Else the old way
    /// calls the person back to the wall at the next step.
    /// </summary>
    internal Cell Next(World world, Entity person, Cell from, Cell goal)
    {
        Refresh(world);
        var start = _map.Index(from);
        if (_map.WayOut(start) != start)
        {
            return _map.At(_map.WayOut(start));
        }
        goal = Leading(world, person, start, goal);
        if (!IsLate)
        {
            return _map.At(Known(world, goal).Next(start));
        }
        if (world.TryGet<Detour>(person, out var detour))
        {
            if (detour.Goal == goal && Beat(_map.Index(goal), world.Now) <= detour.Since)
            {
                return _map.At(Fresh(world, goal).Next(start));
            }
            world.Remove<Detour>(person);
        }
        // The old map can have no way where the new one has a short one. It must not search the whole land for that.
        if (Open(world, start, goal, Far + Leg) is { } next)
        {
            return _map.At(next);
        }
        world.Set(person, new Detour(goal, world.Now));
        return _map.At(Fresh(world, goal).Next(start));
    }

    // The place to search the way to: the goal, or a waypoint of a long walk.
    private Cell Leading(World world, Entity person, int start, Cell goal)
    {
        if (world.TryGet<Waypoint>(person, out var known) && known.Goal == goal)
        {
            var at = _map.Index(known.At);
            if (known.At == goal || (_blocks.Node(start) != _blocks.Node(at) && _blocks.Region(start) == _blocks.Region(at)))
            {
                return known.At;
            }
        }
        // A closed cell has no node. The exact search ends such a walk.
        var (here, end) = (_blocks.Node(start), _blocks.Node(_map.Index(goal)));
        var next = goal;
        if (here != 0 && end != 0 && _blocks.Cost(here, end) is > Far and < FlowField.NoWay and var cost)
        {
            next = _map.At(_blocks.Ahead(here, end, ((cost - (Leg / 2)) / Leg) * Leg));
        }
        world.Set(person, new Waypoint(goal, next));
        return next;
    }

    /// <summary>
    /// Writes the changes of this tick into the state, at its end. So a loaded game knows what each walker knows.
    /// </summary>
    internal void Tell(World world)
    {
        Refresh(world);
        foreach (var (entity, news) in world.All<WayNews>())
        {
            if (news.Tick < world.Now - NewsTicks)
            {
                world.Destroy(entity);
            }
        }
        // The first cost of each cell is the one from before the tick.
        var cells = _changes.Skip(_told).SelectMany(change => change.Cells).DistinctBy(cell => cell.Cell).ToArray();
        _told = _changes.Count;
        if (cells.Length > 0)
        {
            world.Set(world.Create(), new WayNews(world.Now, new(cells)));
        }
    }

    // The people hear late of a new wall, because many of them share the work of the repair. The few carts know it at once,
    // so their map leaves no news in the state.
    private bool IsLate => travel == Travel.Feet;

    // The next cell on the known way, or null when the way does not exist or a new wall closes it.
    private int? Open(World world, int start, Cell goal, int most = FlowField.NoWay)
    {
        var next = Known(world, goal).Next(start, most);
        return next == start ? (start == _map.Index(goal) ? start : null)
            : _map.IsOpen(start, next) ? next
            : null;
    }

    private FlowField Known(World world, Cell goal)
    {
        var index = _map.Index(goal);
        var beat = IsLate ? Beat(index, world.Now) : Now;
        if (!_fields.TryGetValue(index, out var field))
        {
            Forget(world.Now);
            _fields[index] = field = New().Start(index, beat);
            field.Updates = Heard(beat);
        }
        Repair(field, beat);
        field.UsedAt = world.Now;
        return field;
    }

    // To copy a field and to repair the copy is much cheaper than to look at the whole map again.
    private FlowField Fresh(World world, Cell goal)
    {
        var index = _map.Index(goal);
        if (!_fresh.TryGetValue(index, out var field))
        {
            _fresh[index] = field = New().Copy(Known(world, goal));
        }
        Repair(field, Now);
        field.UsedAt = world.Now;
        return field;
    }

    private FlowField New() => _spare.TryPop(out var field) ? field : new(_map, _pages);

    // Drops the fields that nobody used for some time.
    private void Forget(long now)
    {
        if (now - _cleanedAt < KeepTicks)
        {
            return;
        }
        _cleanedAt = now;
        foreach (var fields in (ReadOnlySpan<Dictionary<int, FlowField>>)[_fields, _fresh])
        {
            foreach (var (goal, field) in fields)
            {
                if (now - field.UsedAt > KeepTicks)
                {
                    fields.Remove(goal);
                    field.Clear();
                    _spare.Push(field);
                }
            }
        }
    }

    /// <summary>Reads the changes of the map since the last time.</summary>
    internal void Refresh(World world)
    {
        // Only wheels care for a tree and its stump.
        var trees = travel == Travel.Feet ? world.Revision<Felling>() : world.Revision<Felling>() + world.Revision<Tree>() + world.Revision<Stump>() + world.Revision<Rotten>();
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Field>(), trees, world.Revision<Demolition>() + world.Revision<Barred>(), world.Revision<Lives.Grave>() + world.Revision<Civilizations.StageReached>());
        if (_world == world && _seen == now)
        {
            return;
        }
        var isNew = _world != world;
        if (isNew)
        {
            _fields.Clear();
            _fresh.Clear();
            _around = null;
            _spare.Clear();
            _changes.Clear();
            _map = new(Placement.TheLand(world), travel);
            _swims = null;
        }
        (_world, _seen, _cleanedAt) = (world, now, Math.Min(_cleanedAt, world.Now));
        var changed = _map.Update(world);
        if (isNew)
        {
            _blocks = new(_map);
            foreach (var (_, news) in IsLate ? world.All<WayNews>() : [])
            {
                Add(news.Tick, [.. news.Costs.Cells]);
            }
            _told = _changes.Count;
        }
        else if (changed.Count > 0)
        {
            _blocks.Update(changed);
            Add(world.Now, changed);
        }
    }

    private void Add(long tick, List<OldCost> cells)
    {
        _changes.Add((tick, cells));
        foreach (var (cell, before) in cells)
        {
            _map.Remember(cell, tick, before);
        }
    }

    // The old way stays good for a moment after a change, and each goal hears of it at its own time. Without this, each
    // new wall and each finished cell of a road repaired every field in one tick. The time depends only on the goal and
    // the clock, so a loaded game has the same.
    private static long Beat(int goal, long now) => now - ((now + (goal * 7L)) % NewsTicks);

    // The number of changes from before the beat.
    private int Heard(long beat)
    {
        var heard = _changes.Count;
        while (heard > 0 && _changes[heard - 1].Tick >= beat)
        {
            heard--;
        }
        return heard;
    }

    // Only when somebody asks: most old fields are never used again.
    private void Repair(FlowField field, long before)
    {
        var heard = Heard(before);
        field.Before = before;
        if (field.Updates == heard)
        {
            return;
        }
        List<int> changed = [.. _changes.Take(field.Updates..heard).SelectMany(change => change.Cells).Select(cell => cell.Cell).Distinct()];
        field.Updates = heard;
        if (changed.Any(field.Knows))
        {
            field.Repair(changed);
        }
    }
}
