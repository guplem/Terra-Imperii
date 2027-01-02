using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;

namespace Terra.Play.Roads;

/// <summary>The roads of all cities as the player sees them, and what stands beside them.</summary>
public sealed class RoadCity(World world)
{
    private (long, long, long)? _seen;
    private HashSet<Cell> _fixed = [];
    private HashSet<Cell> _taken = [];
    private HashSet<Cell> _canals = [];
    private Land? _land;
    private RoadLine? _line;
    private bool _isFirst = true;

    /// <summary>The cells with their stones.</summary>
    public HashSet<Cell> Ready { get; private set; } = [];

    /// <summary>The cells that wait for their stones.</summary>
    public HashSet<Cell> Sites { get; private set; } = [];

    public RoadShape Shape { get; private set; } = RoadShape.None;

    /// <summary>All roads as one line, ready or not.</summary>
    public RoadLine Line => _line ??= new(Shape, Sites.Union(Ready).ToHashSet(), RoadLine.ReadyHalf);

    /// <summary>Looks at the city again.</summary>
    /// <returns>True when a road can look different.</returns>
    public bool Follow()
    {
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Field>());
        if (now == _seen)
        {
            return false;
        }
        _seen = now;
        _land ??= world.All<Land>()[0].Component;
        (_fixed, _taken, _canals, _line) = ([], [], [], null);
        HashSet<Cell> ready = [];
        HashSet<Cell> sites = [];
        foreach (var (entity, building) in world.All<Building>())
        {
            switch (building.Role)
            {
                case Role.Road:
                    (world.Has<Site>(entity) ? sites : ready).Add(building.Entrance);
                    break;
                case Role.Canal:
                    _canals.Add(building.Entrance);
                    break;
                case Role.Bridge:
                    Meet(building);
                    break;
                default:
                    _taken.UnionWith(building.Cells());
                    _fixed.Add(building.Entrance);
                    break;
            }
            if (world.TryGet<Field>(entity, out var field))
            {
                _taken.UnionWith(field.Cells);
            }
        }
        var (isNew, before) = (_isFirst || !ready.SetEquals(Ready) || !sites.SetEquals(Sites), Shape);
        (Ready, Sites, _isFirst) = (ready, sites, false);
        Shape = With([]);
        return isNew || Shape != before;
    }

    /// <summary>The shape of the roads when these cells have one too. A cell with a wall or a field never gets one.</summary>
    public RoadShape With(IEnumerable<Cell> more)
    {
        HashSet<Cell> roads = [.. Ready, .. Sites, .. more.Where(cell => _canals.Contains(cell) || !IsTaken(cell))];
        return RoadShape.Of(roads, IsFixed, IsTaken, Shape);

        // The road goes straight over a canal, so the small bridge below it lies at the same angle.
        bool IsFixed(Cell cell) => _fixed.Contains(cell) || _canals.Contains(cell) || Beside(cell).Any(other => roads.Contains(other) && _canals.Contains(other));
    }

    private bool IsTaken(Cell cell) => _taken.Contains(cell) || _canals.Contains(cell) || Placement.Ground(_land!, cell) != Refusal.None;

    // The end of a bridge looks straight to the road.
    private void Meet(Building bridge)
    {
        foreach (var cell in bridge.Cells())
        {
            _taken.Add(cell);
            _fixed.Add(cell);
            _fixed.UnionWith(Beside(cell));
        }
    }

    private static Cell[] Beside(Cell cell) => [cell with { C = cell.C + 1 }, cell with { C = cell.C - 1 }, cell with { R = cell.R + 1 }, cell with { R = cell.R - 1 }];
}
