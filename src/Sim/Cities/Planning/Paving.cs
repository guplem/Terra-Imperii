using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Trails;

namespace Terra.Sim.Cities.Planning;

/// <summary>Makes a road of the path that most people walk, from the store to another door.</summary>
internal static class Paving
{
    /// <summary>One order has a short road, so that its stones do not stop the houses.</summary>
    private const int MostCells = 40;
    private const int LeastCells = 4;

    /// <summary>No road goes farther from the store than this.</summary>
    private const int Farthest = 45;

    // A worn cell costs less, so the road follows the feet. A cell that is a road already costs almost nothing.
    private const int Grass = 20;
    private const int Paved = 1;

    /// <summary>The road, or null when no path is worn enough.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city.</param>
    /// <param name="buildings">Its buildings.</param>
    /// <param name="ways">The ways of this world.</param>
    /// <param name="wear">The mean wear that the path needs.</param>
    public static PlaceRoad? Find(World world, int city, IReadOnlyList<(Entity Entity, Building Building)> buildings, Ways ways, int wear)
    {
        if (buildings.FirstOrDefault(item => Storage.IsStore(world, item.Entity)).Building is not { } store)
        {
            return null;
        }
        var worn = WornGround.Of(world).Patches.ToDictionary(patch => patch.Number, patch => patch.Wear);
        int WearOf(Cell cell) => worn.TryGetValue(WornPatch.NumberOf(cell), out var patch) ? patch[WornPatch.PlaceOf(cell)] : 0;
        var roads = buildings.Where(item => item.Building.Type == BuildingType.Road).ToDictionary(item => item.Building.Entrance, _ => true);
        var before = Flood(world, store.Entrance, ways, cell => roads.ContainsKey(cell) ? Paved : Grass - (WearOf(cell) * (Grass - 2) / WornGround.Most));
        var best = (Cells: Array.Empty<Cell>(), Wear: wear - 1);
        foreach (var (entity, building) in buildings)
        {
            if (building.Kind.Open || building == store || !Storage.IsReady(world, entity) || !before.ContainsKey(building.Entrance))
            {
                continue;
            }
            List<Cell> way = [];
            for (var cell = building.Entrance; ; cell = before[cell])
            {
                way.Add(cell);
                if (cell == store.Entrance)
                {
                    break;
                }
            }
            // The part that is next to the roads comes first, so that a road never begins in the grass.
            way.Reverse();
            var open = way.Where(cell => !roads.ContainsKey(cell)).Take(MostCells).ToArray();
            var mean = open.Length < LeastCells ? 0 : open.Sum(WearOf) / open.Length;
            if (mean > best.Wear && open.All(cell => IsAllowed(world, city, cell)))
            {
                best = (open, mean);
            }
        }
        return best.Cells.Length == 0 ? null : new PlaceRoad(new(best.Cells));
    }

    private static bool IsAllowed(World world, int city, Cell cell) =>
        Placement.Check(world, Culture.Plan(world, BuildingType.Road, cell.C, cell.R, 0, city), city) == Refusal.None;

    // For each cell, the one before it on the cheapest way from the store. Only four directions, so a road has clear corners.
    private static Dictionary<Cell, Cell> Flood(World world, Cell from, Ways ways, Func<Cell, int> cost)
    {
        var before = new Dictionary<Cell, Cell>();
        var least = new Dictionary<Cell, int> { [from] = 0 };
        var open = new PriorityQueue<Cell, (int Cost, int Order)>();
        var order = 0;
        open.Enqueue(from, (0, 0));
        var land = Placement.TheLand(world);
        while (open.TryDequeue(out var cell, out var rank))
        {
            if (rank.Cost > least[cell])
            {
                continue;
            }
            foreach (var next in (Cell[])[new(cell.C, cell.R + 1), new(cell.C - 1, cell.R), new(cell.C, cell.R - 1), new(cell.C + 1, cell.R)])
            {
                if (next.C < 0 || next.R < 0 || next.C >= land.Columns || next.R >= land.Rows
                    || Math.Max(Math.Abs(next.C - from.C), Math.Abs(next.R - from.R)) > Farthest
                    || ways.Cost(world, next) == 0 || !ways.IsOpen(world, cell, next))
                {
                    continue;
                }
                var sum = rank.Cost + cost(next);
                if (!least.TryGetValue(next, out var known) || sum < known)
                {
                    (least[next], before[next]) = (sum, cell);
                    open.Enqueue(next, (sum, ++order));
                }
            }
        }
        return before;
    }
}
