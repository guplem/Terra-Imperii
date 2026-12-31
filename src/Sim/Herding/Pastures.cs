using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Living;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Herding;

/// <summary>Finds grass and water for a flock, and tells the shepherd where to go.</summary>
public sealed class Pastures(Ways ways)
{
    // In cells. Sheep beside the houses look wrong, and far away nobody sees them.
    private const int Nearest = 9;
    private const int Farthest = 26;
    private const int FarWater = 45;

    // The real walk, not the straight line: else the flock walks all day to the other bank of a river.
    private const int LongestWalk = 2 * Farthest * CostMap.Flat;

    /// <summary>The free cells around the middle of the flock.</summary>
    private const int Room = 2;
    private const int StopTicks = 900;
    private const int DrinkTicks = 500;
    private const int Noon = Clock.NightStart * 2 / 5;

    /// <summary>So long a shepherd waits who finds no grass. A person with nothing to do waits for a shorter time.</summary>
    internal const int Pause = 100;

    private readonly KnownBorders _borders = new();
    private readonly Springs _springs = new(ways);

    /// <summary>The next action of the shepherd, or null when the flock needs nobody.</summary>
    internal Act? Next(World world, Ways roads, Entity person, Entity fold)
    {
        if (!Flocks.NeedsShepherd(world, fold))
        {
            return null;
        }
        var flock = world.Get<Flock>(fold);
        var at = world.Get<Position>(person);
        if (!Reach.Near(at, flock.At, Flocks.Call))
        {
            return Flocks.IsHome(world, fold) || !Flocks.IsTimeToGraze(world.Now) ? ErrandSteps.GoTo(world, roads, person, fold) : Act.WalkTo(flock.At);
        }
        if (!Flocks.IsTimeToGraze(world.Now))
        {
            return ErrandSteps.GoTo(world, roads, person, fold) ?? Act.Wait(Flocks.WatchTicks / 5);
        }
        if (Flocks.IsHome(world, fold) && ErrandSteps.GoTo(world, roads, person, fold) is { } fetch)
        {
            return fetch;
        }
        if (flock.Stop == null || flock.Until <= world.Now || !roads.CanReach(world, Cell.Of(at), Cell.Of(flock.Stop)))
        {
            if (Choose(world, fold, flock) is not { } next)
            {
                return Act.Wait(Pause);
            }
            world.Set(fold, flock = next);
        }
        return at == flock.Stop ? Flocks.CheckHerd(world, person, fold, at) == Refusal.None ? new Act(Deed.Herd, fold.Id) : Act.Wait(Flocks.WatchTicks / 5)
            : Act.WalkTo(flock.Stop!);
    }

    /// <summary>Sheep eat here: grass that nobody uses.</summary>
    public static bool IsGrass(Land land, Cell cell) =>
        cell.C >= 0 && cell.R >= 0 && cell.C < land.Columns && cell.R < land.Rows && Placement.Ground(land, cell) == Refusal.None
        && land.GroundAt(cell.Center.X, cell.Center.Z) == Ground.Grass;

    private Flock? Choose(World world, Entity fold, Flock flock)
    {
        var city = Ownership.Of(world, fold);
        var door = world.Get<Building>(fold).Entrance;
        var isThirsty = Clock.TimeOfDay(world.Now) >= Noon && flock.DrankAt < world.Now - Clock.TimeOfDay(world.Now);
        if (isThirsty && _springs.Nearest(world, Cell.Of(flock.At), city) is { } water && water.Cost <= FarWater * CostMap.Flat)
        {
            return flock with { Stop = water.At.Center, Until = world.Now + DrinkTicks };
        }
        return Grass(world, door, city) is { } grass ? flock with { Stop = grass.Center, Until = world.Now + StopTicks } : null;
    }

    /// <summary>What the flock of a fold here finds: free grass to walk to, and water near. A plan knows only what the city saw.</summary>
    public (bool Grass, bool Water) Around(World world, Building fold, int city)
    {
        var door = fold.Entrance;
        return (Meadows(world, door, city).Any(cell => !Sights.IsUnknown(world, city, cell)),
            _springs.Nearest(world, door, city) is { } water && water.Cost <= FarWater * CostMap.Flat && !Sights.IsUnknown(world, city, water.At));
    }

    // Any good place in the ring around the sheepfold, so that the flock is not at the same one each day.
    private Cell? Grass(World world, Cell door, int city)
    {
        List<Cell> good = [.. Meadows(world, door, city)];
        return good.Count == 0 ? null : good[world.Random.Next(good.Count)];
    }

    private IEnumerable<Cell> Meadows(World world, Cell door, int city)
    {
        var land = Placement.TheLand(world);
        var used = Used(world, door);
        var territory = _borders.For(world, city);
        bool IsFree(Cell cell) => IsGrass(land, cell) && !used.ContainsKey(cell) && (territory.At(world, cell) is not { } holder || holder == city);
        for (var r = door.R - Farthest; r <= door.R + Farthest; r += 2)
        {
            for (var c = door.C - Farthest; c <= door.C + Farthest; c += 2)
            {
                var cell = new Cell(c, r);
                if (Math.Max(Math.Abs(c - door.C), Math.Abs(r - door.R)) >= Nearest && IsFree(cell)
                    && IsFree(new(c - Room, r - Room)) && IsFree(new(c + Room, r - Room)) && IsFree(new(c - Room, r + Room)) && IsFree(new(c + Room, r + Room))
                    && ways.Distance(world, cell, door) <= LongestWalk)
                {
                    yield return cell;
                }
            }
        }
    }

    // Each cell with a building, a field or a tree.
    private static Dictionary<Cell, bool> Used(World world, Cell door)
    {
        // The order of a table never decides here: only the question if a cell is in it.
        Dictionary<Cell, bool> used = [];
        bool IsNear(Cell cell) => Math.Max(Math.Abs(cell.C - door.C), Math.Abs(cell.R - door.R)) <= Farthest + (2 * Room);
        void Add(IEnumerable<Cell> cells)
        {
            foreach (var cell in cells.Where(IsNear))
            {
                used[cell] = true;
            }
        }
        foreach (var (entity, building) in world.All<Building>())
        {
            Add(building.Cells().Append(building.Entrance));
            if (world.TryGet<Field>(entity, out var field))
            {
                Add(field.Cells);
            }
        }
        Add(world.All<Tree>().Select(item => Cell.Of(world.Get<Position>(item.Entity))));
        return used;
    }
}
