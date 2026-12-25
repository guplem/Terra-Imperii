using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Water;

/// <summary>The bed of a ready canal. It is a component of its building, and <see cref="WaterSystem"/> keeps it true.</summary>
/// <param name="Level">The height of the water, or of the place for it, in millimetres.</param>
/// <param name="HasWater">The water of the river comes to here.</param>
public sealed record Channel(int Level, bool HasWater);

/// <summary>
/// Where the water of canals flows. It never climbs: in each cell it is as high as in the cell before, or lower. People can
/// dig only so deep, so ground that rises over the water ends the canal.
/// </summary>
public static class Canals
{
    /// <summary>From the middle height of the ground of a cell down to the water, in millimetres.</summary>
    public const int Deepest = 1_800;

    /// <summary>From the lowest corner of a cell down to the water, so that no water runs over the side.</summary>
    private const int Side = 200;

    internal static Cell[] Around(Cell cell) =>
        [new(cell.C, cell.R + 1), new(cell.C - 1, cell.R), new(cell.C, cell.R - 1), new(cell.C + 1, cell.R)];

    /// <summary>The height of the river beside a dry cell, or null.</summary>
    public static int? RiverBeside(Land land, Cell cell)
    {
        int? best = null;
        foreach (var side in Around(cell))
        {
            for (var i = 0; i < 4; i++)
            {
                var (c, r) = (side.C + (i % 2), side.R + (i / 2));
                var water = land.CornerWater(c, r);
                if (water > land.CornerHeight(c, r) && land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.River)
                {
                    best = Math.Max(best ?? water, water);
                }
            }
        }
        return best;
    }

    /// <summary>The height of the water in a cell when it comes from this height, or null when the ground is too high.</summary>
    public static int? LevelIn(Land land, Cell cell, int from)
    {
        var level = Math.Min(from, HighestLevel(land, cell));
        return level < LeastLevel(land, cell) ? null : level;
    }

    /// <summary>The lowest water that people can still dig to.</summary>
    internal static int LeastLevel(Land land, Cell cell) => MiddleHeight(land, cell) - Deepest;

    /// <summary>The height of the water in each of these cells that gets some.</summary>
    public static Dictionary<Cell, int> Levels(Land land, CellMarks cells)
    {
        var levels = new Dictionary<Cell, int>();
        // The highest water first. Then each cell gets the best level at its first visit.
        var open = new PriorityQueue<Cell, int>();
        void See(Cell cell, int from)
        {
            if (LevelIn(land, cell, from) is { } level && (!levels.TryGetValue(cell, out var known) || known < level))
            {
                levels[cell] = level;
                open.Enqueue(cell, -level);
            }
        }
        foreach (var cell in cells)
        {
            if (RiverBeside(land, cell) is { } river)
            {
                See(cell, river);
            }
        }
        while (open.TryDequeue(out var cell, out var height))
        {
            foreach (var next in Around(cell))
            {
                if (levels[cell] == -height && cells.Has(next))
                {
                    See(next, -height);
                }
            }
        }
        return levels;
    }

    /// <summary>The level of an empty canal, so that its bed has a depth.</summary>
    internal static int HighestLevel(Land land, Cell cell)
    {
        var lowest = int.MaxValue;
        for (var i = 0; i < 4; i++)
        {
            lowest = Math.Min(lowest, land.CornerHeight(cell.C + (i % 2), cell.R + (i / 2)));
        }
        return lowest - Side;
    }

    /// <summary>Every cell with a canal, also the ones that people still dig.</summary>
    public static CellMarks All(World world) =>
        new(world.All<Building>().Where(item => item.Component.Role == Role.Canal).Select(item => item.Component.Entrance));

    /// <summary>
    /// The canals that can bring water to a new one. A canal that people take away soon has none. A planner is a city that
    /// knows nothing about the hidden ones.
    /// </summary>
    internal static CellMarks Staying(World world, int? planner = null) =>
        new(world.All<Building>().Where(item => item.Component.Role == Role.Canal && !world.Has<Demolition>(item.Entity)
            && !(planner is { } city && Sights.IsHidden(world, city, item.Entity.Id))).Select(item => item.Component.Entrance));

    /// <summary>The first problem of a planned canal. All its cells must get water, or it would be only a hole.</summary>
    /// <param name="world">The world.</param>
    /// <param name="cells">The cells of the plan.</param>
    /// <param name="city">The city that digs.</param>
    /// <param name="planned">Canals that the world gets before this one, because their orders still wait.</param>
    /// <param name="asKnown">Only with what the city knows. The order can still fail.</param>
    public static Refusal Check(World world, CellList cells, int city = Ownership.FirstCity, IEnumerable<Cell>? planned = null, bool asKnown = false)
    {
        if (cells.Count > PlaceCanal.MostCells)
        {
            return Refusal.TooLarge;
        }
        var land = Placement.TheLand(world);
        var all = Staying(world, asKnown ? city : null);
        all.Add(planned ?? []);
        var isNew = false;
        foreach (var cell in cells)
        {
            if (all.Has(cell))
            {
                continue;
            }
            isNew = true;
            if (Placement.Check(world, Plan(world, cell, city), city: city, asKnown: asKnown) is not Refusal.None and var problem)
            {
                return problem;
            }
        }
        if (!isNew)
        {
            return Refusal.SomethingInTheWay;
        }
        all.Add(cells);
        var levels = Levels(land, all);
        return cells.All(levels.ContainsKey) ? Refusal.None
            : cells.Any(cell => levels.ContainsKey(cell) || RiverBeside(land, cell) != null) ? Refusal.WaterCannotClimb
            : Refusal.CanalNeedsWater;
    }

    internal static Refusal Dig(World world, CellList cells, int city)
    {
        var refusal = Check(world, cells, city);
        if (refusal == Refusal.None)
        {
            Found(world, cells, false, city);
        }
        return refusal;
    }

    /// <summary>Puts the cells in the world that are not a canal yet. The caller checks them first.</summary>
    internal static void Found(World world, CellList cells, bool ready, int city)
    {
        var all = All(world);
        foreach (var cell in cells)
        {
            if (all.Add(cell))
            {
                Construction.Found(world, Plan(world, cell, city), ready, city);
            }
        }
    }

    private static Building Plan(World world, Cell cell, int city) => Culture.First(world, Role.Canal, cell.C, cell.R, 0, city);

    private static int MiddleHeight(Land land, Cell cell)
    {
        var sum = 0;
        for (var i = 0; i < 4; i++)
        {
            sum += land.CornerHeight(cell.C + (i % 2), cell.R + (i / 2));
        }
        return sum / 4;
    }
}
