using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Living;

/// <summary>Where people drink: at a well or at the river. The banks are a cache of the land and the buildings.</summary>
internal sealed class Springs(Ways ways)
{
    // Everybody in the same block of cells goes to the same place. Then few goals share few flow fields.
    private const int Block = 8;

    private readonly List<Cell> _banks = [];
    private readonly Dictionary<Cell, bool> _floors = [];
    private readonly Dictionary<(int, int), Cell?> _nearest = [];
    private readonly List<(Entity Well, Cell At, int City)> _wells = [];
    private World? _world;
    private (long, long, long) _seen;

    /// <summary>The person stands at the edge of a river, or in it.</summary>
    public static bool IsWater(World world, Position at) => IsBank(Placement.TheLand(world), Cell.Of(at));

    /// <summary>The own well or the bank with the shortest walk. The entity is default for a bank.</summary>
    /// <param name="world">The world.</param>
    /// <param name="from">Where the person is.</param>
    /// <param name="city">The city of the wells.</param>
    /// <param name="guests">The city of a guest, who drinks only at a well that the own city saw. Null for the own people.</param>
    public (Entity Well, Cell At, int Cost)? Nearest(World world, Cell from, int city, int? guests = null)
    {
        Refresh(world);
        var closest = new Closest(world, ways, from);
        foreach (var (well, at, owner) in _wells)
        {
            if (owner == city && (guests is not { } other || Outlook.Building(world, other, city, well.Id) != null))
            {
                closest.See(well, at);
            }
        }
        var best = closest.Best();
        if (Bank(world, from) is not { } bank || !ways.CanReach(world, from, bank))
        {
            return best;
        }
        var cost = ways.Distance(world, from, bank);
        return best is { } dug && dug.Cost <= cost ? best : (default, bank, cost);
    }

    /// <summary>The walk to the nearest water, in metres on flat grass, or <see cref="int.MaxValue"/>.</summary>
    public int Metres(World world, Cell from, int city) =>
        Nearest(world, from, city) is { } water ? water.Cost * Land.CellSize / 1000 / 10 : int.MaxValue;

    private Cell? Bank(World world, Cell from)
    {
        var block = (from.C / Block, from.R / Block);
        if (_nearest.TryGetValue(block, out var known))
        {
            return known;
        }
        var middle = new Cell((block.Item1 * Block) + (Block / 2), (block.Item2 * Block) + (Block / 2));
        var start = Cell.Of(Placement.TheLand(world).Start);
        Cell? best = null;
        var nearest = long.MaxValue;
        foreach (var bank in _banks)
        {
            long dc = bank.C - middle.C;
            long dr = bank.R - middle.R;
            var apart = (dc * dc) + (dr * dr);
            // The start decides what is open, not the person who asks: a cache must not depend on who asks first.
            if (apart < nearest && !_floors.ContainsKey(bank) && ways.CanReach(world, start, bank))
            {
                (best, nearest) = (bank, apart);
            }
        }
        _nearest[block] = best;
        return best;
    }

    private void Refresh(World world)
    {
        var now = (world.Revision<Building>(), world.Revision<Site>(), world.Revision<Demolition>() + world.Revision<Barred>());
        if (_world == world && _seen == now)
        {
            return;
        }
        if (_world != world)
        {
            _banks.Clear();
            var land = Placement.TheLand(world);
            for (var r = 0; r < land.Rows; r++)
            {
                for (var c = 0; c < land.Columns; c++)
                {
                    if (IsBank(land, new(c, r)))
                    {
                        _banks.Add(new(c, r));
                    }
                }
            }
        }
        (_world, _seen) = (world, now);
        _nearest.Clear();
        _wells.Clear();
        _floors.Clear();
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Kind.Deck != null)
            {
                // Nobody drinks from a bridge.
                foreach (var cell in building.Cells())
                {
                    _floors[cell] = true;
                }
            }
            if (building.Role == Role.Water && Storage.IsReady(world, entity))
            {
                _wells.Add((entity, building.Entrance, Ownership.Of(world, entity)));
            }
        }
    }

    private static bool IsBank(Land land, Cell cell)
    {
        if (land.StepCost(cell.C, cell.R) == 0)
        {
            return false;
        }
        // One cell of reach: a river with steep sides has no cell where a person can stand in it.
        for (var i = 0; i < 16; i++)
        {
            if (land.GroundAt((cell.C - 1 + (i % 4)) * Land.CellSize, (cell.R - 1 + (i / 4)) * Land.CellSize) == Ground.River)
            {
                return true;
            }
        }
        return false;
    }
}
