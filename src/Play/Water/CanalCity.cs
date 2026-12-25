using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Play.Water;

/// <summary>
/// The canals of a city, and what stands so near to them that they look different. A house far away changes nothing, so the
/// picture of the canals is made again only when <see cref="Follow"/> says so.
/// </summary>
public sealed class CanalCity(World world)
{
    // The mouth of a canal and its furrows end before this many cells.
    private const int Block = 8;

    private (long, long, long, long)? _seen;
    private HashSet<(int, int)> _near = [];

    /// <summary>The ready canals.</summary>
    public Dictionary<Cell, Channel> Ready { get; private set; } = [];

    /// <summary>Where people still dig.</summary>
    public HashSet<Cell> Sites { get; private set; } = [];

    /// <summary>The cells of the houses and roads near a canal, ready or not.</summary>
    public HashSet<Cell> Firm { get; private set; } = [];

    /// <summary>The ready roads near a canal.</summary>
    public HashSet<Cell> Roads { get; private set; } = [];

    /// <summary>The fields near a canal.</summary>
    public IReadOnlyList<Field> Fields { get; private set; } = [];

    /// <summary>Looks at the city again.</summary>
    /// <returns>True when the canals look different. The first time it is always true, also without a canal: then the
    /// first canal of the city is new, and not an old one.</returns>
    public bool Follow()
    {
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Channel>(), world.Revision<Field>());
        if (now == _seen)
        {
            return false;
        }
        var isFirst = _seen is null;
        _seen = now;
        var ready = world.All<Channel>().ToDictionary(item => world.Get<Building>(item.Entity).Entrance, item => item.Component);
        // The rules look at the water some ticks after the end of the work. Until then, the cell is no site and no canal.
        var sites = world.All<Building>().Where(item => item.Component.Type == BuildingType.Canal).Select(item => item.Component.Entrance)
            .Where(cell => !ready.ContainsKey(cell)).ToHashSet();
        var isNew = isFirst || !sites.SetEquals(Sites) || ready.Count != Ready.Count || ready.Any(item => !Ready.TryGetValue(item.Key, out var old) || old != item.Value);
        if (isNew)
        {
            (Ready, Sites) = (ready, sites);
            _near = [.. ready.Keys.Concat(sites).Select(BlockOf).Distinct().SelectMany(at => Enumerable.Range(0, 9).Select(i => (at.C + (i % 3) - 1, at.R + (i / 3) - 1)))];
        }

        var buildings = _near.Count == 0 ? [] : world.All<Building>().Where(item => item.Component.Type != BuildingType.Canal && item.Component.Cells().Any(IsNear)).ToList();
        var firm = buildings.SelectMany(item => item.Component.Cells()).ToHashSet();
        var roads = buildings.Where(item => item.Component.Type == BuildingType.Road && !world.Has<Site>(item.Entity)).Select(item => item.Component.Entrance).ToHashSet();
        List<Field> fields = _near.Count == 0 ? [] : [.. world.All<Field>().Select(item => item.Component).Where(field => field.Cells.Any(IsNear))];
        if (!isNew && firm.SetEquals(Firm) && roads.SetEquals(Roads) && fields.SequenceEqual(Fields))
        {
            return false;
        }
        (Firm, Roads, Fields) = (firm, roads, fields);
        return true;
    }

    private static (int C, int R) BlockOf(Cell cell) => ((int)Math.Floor(cell.C / (double)Block), (int)Math.Floor(cell.R / (double)Block));

    private bool IsNear(Cell cell) => _near.Contains(BlockOf(cell));
}
