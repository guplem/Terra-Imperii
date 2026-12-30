using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Buildings;

/// <summary>Looks if a new building closes in an entrance, of itself or of a building near it.</summary>
internal static class OpenGround
{
    // With this many cells to walk on, a place is not a closed yard.
    private const int Enough = 150;
    private const int Near = 24;

    public static Refusal Check(World world, Land land, Building planned, Entity instead, Func<Entity, bool> isHidden)
    {
        var closed = new Dictionary<Cell, bool>();
        List<Cell> entrances = [];
        foreach (var (entity, other) in world.All<Building>())
        {
            if (entity == instead || other.Kind.Open || Math.Abs(other.Column - planned.Column) > Near || Math.Abs(other.Row - planned.Row) > Near || isHidden(entity))
            {
                continue;
            }
            entrances.Add(other.Entrance);
            foreach (var cell in other.Cells())
            {
                closed[cell] = false;
            }
        }
        foreach (var (old, next) in ComingGround.All(world, instead))
        {
            foreach (var cell in isHidden(old) ? [] : next.Cells())
            {
                closed[cell] = false;
            }
        }
        foreach (var cell in planned.Cells())
        {
            closed[cell] = true;
        }
        if (!IsOpen(land, planned.Entrance, closed.ContainsKey))
        {
            return Refusal.NoWayIn;
        }
        foreach (var entrance in entrances)
        {
            // An entrance on a small island was closed before, and that is not the fault of this building.
            if (!IsOpen(land, entrance, closed.ContainsKey)
                && IsOpen(land, entrance, cell => closed.TryGetValue(cell, out var isNew) && !isNew))
            {
                return Refusal.BlocksAnEntrance;
            }
        }
        return Refusal.None;
    }

    private static bool IsOpen(Land land, Cell from, Func<Cell, bool> isClosed)
    {
        var seen = new Dictionary<Cell, bool> { [from] = true };
        var open = new Queue<Cell>([from]);
        while (seen.Count < Enough && open.TryDequeue(out var cell))
        {
            foreach (var next in (ReadOnlySpan<Cell>)
                [new(cell.C, cell.R + 1), new(cell.C - 1, cell.R), new(cell.C, cell.R - 1), new(cell.C + 1, cell.R)])
            {
                if (land.StepCost(next.C, next.R) > 0 && !isClosed(next) && seen.TryAdd(next, true))
                {
                    open.Enqueue(next);
                }
            }
        }
        return seen.Count >= Enough;
    }
}
