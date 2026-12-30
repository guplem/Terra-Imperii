using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Sim.Farming;

/// <summary>Where a field can be, and a good shape for it.</summary>
public static class Farms
{
    public const int MostCells = 120;
    internal const int LeastFertility = 15;
    private const int Farthest = 16;

    /// <summary>Checks the building of the farm and each cell of its field, for the city that builds it.</summary>
    public static Refusal Check(World world, Building farm, CellList cells, int city, bool asKnown = false)
    {
        var place = Placement.Check(world, farm, city, asKnown: asKnown);
        if (place != Refusal.None)
        {
            return place;
        }
        if (cells.Count == 0 || cells.Count > farm.Kind.MostPlots)
        {
            return Refusal.TooLarge;
        }
        var taken = Taken(world, farm, asKnown ? city : null);
        var land = Placement.TheLand(world);
        foreach (var cell in cells)
        {
            var problem = Sights.IsUnknown(world, city, cell) ? Refusal.NotSeen : CellProblem(land, farm, taken, cell);
            if (problem != Refusal.None)
            {
                return problem;
            }
        }
        var all = new Dictionary<Cell, bool>();
        foreach (var cell in cells)
        {
            all[cell] = false;
        }
        return all.Count != cells.Count || !Connected(all, cells[0])
            ? Refusal.FieldInParts
            : Placement.Things(world, all.ContainsKey, asKnown ? city : null);
    }

    /// <summary>
    /// A field that follows the land: it grows from the farm, cell after cell, and takes the most fertile one first.
    /// It gives fewer cells when there is no more room. With a goal, it grows along the line to that cell, and it
    /// prefers cells of the same height, so that its rows stay level on a hill.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="farm">The building.</param>
    /// <param name="count">The most cells.</param>
    /// <param name="toward">The goal, or nothing.</param>
    /// <param name="city">The city that builds.</param>
    /// <param name="asKnown">A plan: things that the city does not know stand not in the way.</param>
    /// <param name="before">The field of the farm before it. All of its cells stay, and the new ones touch them.</param>
    public static CellList Suggest(World world, Building farm, int count, Cell? toward = null, int city = Ownership.FirstCity, bool asKnown = false, CellList? before = null)
    {
        var land = Placement.TheLand(world);
        var taken = Taken(world, farm, asKnown ? city : null);
        foreach (var (entity, _) in world.All<Tree>())
        {
            taken[Cell.Of(world.Get<Position>(entity))] = true;
        }
        foreach (var (entity, _) in world.All<Goods.Pile>())
        {
            if (!Placement.IsUnseenPile(world, entity, asKnown ? city : null))
            {
                taken[Cell.Of(world.Get<Position>(entity))] = true;
            }
        }
        foreach (var grave in Placement.KnownGraves(world, asKnown ? city : null))
        {
            taken[grave] = true;
        }
        var (climate, canals) = (Climate.Of(world), WaterPlaces.Canals(world));
        List<Cell> Grow(params Cell[] from)
        {
            var open = new PriorityQueue<Cell, long>();
            Dictionary<Cell, bool> seen = [];
            void See(Cell cell)
            {
                if (seen.ContainsKey(cell) || Sights.IsUnknown(world, city, cell) || CellProblem(land, farm, taken, cell) != Refusal.None)
                {
                    return;
                }
                seen[cell] = true;
                // Close to the farm counts more than a little fertility, so that the field stays compact.
                var score = toward is { } goal
                    ? FromLine(land, farm.Entrance, goal, cell)
                    : Squared(farm.Entrance, cell);
                // In a dry land, the field grows toward the water.
                score -= land.FertilityAt(cell.Center.X, cell.Center.Z) * climate.UsualSupply(WaterPlaces.At(land, canals, cell)) / Climate.Enough;
                open.Enqueue(cell, (score * 100_000) + seen.Count - 1);
            }
            List<Cell> cells = before is null ? [] : [.. before];
            cells.ForEach(cell => seen[cell] = true);
            Array.ForEach(from, See);
            while (cells.Count < Math.Min(count, farm.Kind.MostPlots) && open.TryDequeue(out var next, out _))
            {
                cells.Add(next);
                Array.ForEach(Around(next), See);
            }
            return cells;
        }
        if (before != null)
        {
            return new(Grow([.. before.SelectMany(Around)]));
        }
        var sides = Around(farm.Entrance);
        var field = Grow(sides);
        // Two trees before the door can part it. Then the best side alone is the field.
        return new(field.Count == 0 || Connected(field.ToDictionary(cell => cell, _ => false), field[0]) ? field : sides.Select(side => Grow(side)).MaxBy(part => part.Count)!);
    }

    /// <summary>The field, or the farm without one, touches land that the city does not know. So the soil is not the reason for a small field.</summary>
    public static bool EndsAtTheUnknown(World world, Building farm, CellList field, int city = Ownership.FirstCity) =>
        field.Append(farm.Entrance).SelectMany(Around).Any(cell => Sights.IsUnknown(world, city, cell));

    private static long Squared(Cell a, Cell b)
    {
        long dc = a.C - b.C;
        long dr = a.R - b.R;
        return (dc * dc) + (dr * dr);
    }

    // The squared distance to the line between two cells, in tenths of a cell, and the climb from the line.
    private static long FromLine(Land land, Cell from, Cell to, Cell cell)
    {
        const int climbOfOneCell = 60;
        var length = Squared(from, to);
        long along = ((cell.C - from.C) * (to.C - from.C)) + ((cell.R - from.R) * (to.R - from.R));
        var share = length == 0 ? 0 : Math.Clamp(along * 1000 / length, 0, 1000);
        var dc = (10 * (cell.C - from.C)) - ((to.C - from.C) * share / 100);
        var dr = (10 * (cell.R - from.R)) - ((to.R - from.R) * share / 100);
        int Height(Cell at) => land.HeightAt(at.Center.X, at.Center.Z);
        var line = Height(from) + ((Height(to) - Height(from)) * share / 1000);
        var climb = Math.Abs(Height(cell) - line) / climbOfOneCell;
        return ((dc * dc) + (dr * dr) + (climb * climb)) / 2;
    }

    internal static void AddField(World world, Entity farm, CellList cells)
    {
        var land = Placement.TheLand(world);
        var first = 0;
        var canals = WaterPlaces.Canals(world);
        foreach (var cell in cells)
        {
            var entity = world.Create();
            first = first == 0 ? entity.Id : first;
            var at = cell.Center;
            world.Set(entity, at);
            world.Set(entity, new Plot(farm.Id, land.FertilityAt(at.X, at.Z), -1) { Water = WaterPlaces.At(land, canals, cell) });
        }
        world.Set(farm, new Field(cells, first));
        if (world.Has<Site>(farm))
        {
            Construction.MarkTrees(world, farm, cells.Contains);
            Forests.Fells.Clear(world, cells.Contains);
        }
    }

    private static Refusal CellProblem(Land land, Building farm, Dictionary<Cell, bool> taken, Cell cell)
    {
        var ground = Placement.Ground(land, cell);
        if (ground != Refusal.None)
        {
            return ground;
        }
        if (taken.ContainsKey(cell))
        {
            return Refusal.SomethingInTheWay;
        }
        if (IsTooFar(farm, cell))
        {
            return Refusal.TooFarFromTheFarm;
        }
        return land.FertilityAt(cell.Center.X, cell.Center.Z) < LeastFertility ? Refusal.NotFertile : Refusal.None;
    }

    internal static bool IsTooFar(Building farm, Cell cell) => Math.Max(Math.Abs(cell.C - farm.Entrance.C), Math.Abs(cell.R - farm.Entrance.R)) > Farthest;

    // Each cell that a building, an entrance or a field uses. With a viewer, only the ones that this city knows.
    private static Dictionary<Cell, bool> Taken(World world, Building farm, int? viewer)
    {
        var taken = new Dictionary<Cell, bool>();
        void Add(Building building)
        {
            foreach (var cell in building.Cells())
            {
                taken[cell] = true;
            }
            taken[building.Entrance] = true;
        }
        Add(farm);
        foreach (var (entity, building) in world.All<Building>())
        {
            if (viewer is { } city && Sights.IsHidden(world, city, entity.Id))
            {
                continue;
            }
            Add(building);
            if (world.TryGet<Field>(entity, out var field))
            {
                foreach (var cell in field.Cells)
                {
                    taken[cell] = true;
                }
            }
        }
        foreach (var (old, next) in ComingGround.All(world))
        {
            if (!(viewer is { } city && Sights.IsHidden(world, city, old.Id)))
            {
                Add(next);
            }
        }
        return taken;
    }

    private static bool Connected(Dictionary<Cell, bool> cells, Cell first)
    {
        var open = new Stack<Cell>([first]);
        var seen = 0;
        while (open.TryPop(out var cell))
        {
            if (!cells.TryGetValue(cell, out var done) || done)
            {
                continue;
            }
            cells[cell] = true;
            seen++;
            foreach (var next in Around(cell))
            {
                open.Push(next);
            }
        }
        return seen == cells.Count;
    }

    private static Cell[] Around(Cell cell) =>
        [new(cell.C, cell.R + 1), new(cell.C - 1, cell.R), new(cell.C, cell.R - 1), new(cell.C + 1, cell.R)];
}
