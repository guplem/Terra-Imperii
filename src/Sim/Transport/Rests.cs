using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Transport;

/// <summary>Where an empty carrier stands: beside the wall of its building, and never before a door.</summary>
public static class Rests
{
    // In cells. The poles are this far from the door, so the wheels behind them leave the door free too.
    private const int FromDoor = 3;

    /// <summary>The carrier stands beside its building already, or nobody knows a better place.</summary>
    public static bool IsHome(World world, Entity entity, Carrier carrier)
    {
        if (!world.TryGet<Building>(new(carrier.Home), out var home))
        {
            return true;
        }
        if (Yard.Of(home, carrier.Kind) is { } yard && yard.IsAt(carrier.Poles))
        {
            return true;
        }
        var wheels = Cell.Of(world.Get<Position>(entity));
        var box = home.Bounds;
        return wheels.C >= box.Column - 2 && wheels.R >= box.Row - 2 && wheels.C <= box.Column + box.Columns + 1 && wheels.R <= box.Row + box.Rows + 1
            && Apart(wheels, home.Entrance) > 1;
    }

    /// <summary>An empty carrier must go home. Beside an open stable, its place is only the one before the stall.</summary>
    public static bool IsAstray(World world, Ways ways, Entity entity, Carrier carrier) => carrier.Load == Good.None
        && (Yard.Of(world, carrier) is { } yard && yard.IsFree(world, ways.For(carrier.Kind.Travel)) ? !yard.IsAt(carrier.Poles) : !IsHome(world, entity, carrier));

    /// <summary>The cart can roll home from where it stands.</summary>
    internal static bool CanPark(World world, Ways ways, Entity entity) =>
        world.TryGet<Carrier>(entity, out var carrier) && carrier.Leader == 0 && world.TryGet<Building>(new(carrier.Home), out var home)
        && (Outside(world, ways, home, carrier.Kind) ?? Find(world, ways, home, carrier.Kind.Travel, entity)) is { } place && ways.For(carrier.Kind.Travel).CanReach(world, Cell.Of(carrier.Poles), place);

    // The place of the leader before a stable, or null when it is closed or the carrier has no stall.
    private static Cell? Outside(World world, Ways ways, Building home, CarrierKind kind) =>
        Yard.Of(home, kind) is { } yard && yard.IsFree(world, ways.For(kind.Travel)) ? Cell.Of(yard.Leader) : null;

    /// <summary>The free place for the poles that is nearest to the door, or null when there is no room.</summary>
    internal static Cell? Find(World world, Ways ways, Building home, Travel travel, Entity self = default)
    {
        var roads = ways.For(travel);
        List<Cell> closed = [];
        foreach (var (entity, building) in world.All<Building>())
        {
            closed.Add(building.Entrance);
            if (world.TryGet<Field>(entity, out var field))
            {
                closed.AddRange(field.Cells);
            }
        }
        List<Cell> taken = [];
        foreach (var (entity, other) in world.All<Carrier>())
        {
            if (entity != self && other.Leader == 0)
            {
                taken.Add(Cell.Of(world.Get<Position>(entity)));
                taken.Add(Cell.Of(other.Poles));
            }
        }
        (Cell Cell, int Cost)? best = null;
        var box = home.Bounds;
        for (var r = box.Row - 1; r <= box.Row + box.Rows; r++)
        {
            for (var c = box.Column - 1; c <= box.Column + box.Columns; c++)
            {
                var cell = new Cell(c, r);
                var cost = CostMap.Straight(cell, home.Entrance);
                if (!home.Covers(cell) && Apart(cell, home.Entrance) >= FromDoor && (best is not { } known || cost < known.Cost)
                    && !closed.Contains(cell) && taken.TrueForAll(other => Apart(other, cell) > 1) && roads.CanReach(world, home.Entrance, cell))
                {
                    best = (cell, cost);
                }
            }
        }
        return best?.Cell;
    }

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));
}
