using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Terrain;

namespace Terra.Sim.Actions;

/// <summary>Who is near what.</summary>
public static class Reach
{
    /// <summary>A person can touch a thing on the ground from this distance, in millimetres.</summary>
    public const int Arm = 1_500;

    /// <summary>At the entrance of a building or inside it, or close to any other thing.</summary>
    public static bool At(World world, Position from, Entity target)
    {
        if (world.TryGet<Building>(target, out var building))
        {
            var cell = Cell.Of(from);
            return cell == building.Entrance || Covers(building, from) || Doorway.IsAt(building, from);
        }
        return world.TryGet<Position>(target, out var place)
            && (Near(from, place, Arm) || (Cell.Of(from) is var here && here != Cell.Of(place) && here == Beside(world, place)));
    }

    public static bool Inside(World world, Position from, Entity target) =>
        world.TryGet<Building>(target, out var building) && Covers(building, from);

    // Who works on a bridge stands on its bank. Over the water, a person would keep it from closing.
    private static bool Covers(Building building, Position at) => building.Holds(at) && !Crossings.IsOver(building, Cell.Of(at));

    public static bool Near(Position a, Position b, int distance)
    {
        long dx = a.X - b.X;
        long dz = a.Z - b.Z;
        return (dx * dx) + (dz * dz) <= (long)distance * distance;
    }

    /// <summary>The cell where a walk to the target ends.</summary>
    public static Cell Goal(World world, Entity target) =>
        world.TryGet<Building>(target, out var building) ? building.Entrance
        : world.Has<Grave>(target) ? Graveyard.Front(Cell.Of(world.Get<Position>(target)))
        : Beside(world, world.Get<Position>(target));

    /// <summary>Where goods that fall at this place lie: never in a wall, on a grave or on ground that nobody can reach.</summary>
    internal static Position Ground(World world, Position place)
    {
        var cell = Cell.Of(place);
        if (Placement.KnownGraves(world, null).Contains(cell))
        {
            cell = Graveyard.Front(cell);
            place = cell.Center;
        }
        foreach (var (_, building) in world.All<Building>())
        {
            if (!building.Covers(cell))
            {
                continue;
            }
            if (!building.Kind.Open)
            {
                return building.Holds(place) || building.Slant is null ? building.Entrance.Center : BesideWall(world, building, place);
            }
            // Below the floor of a bridge is water. Nobody could reach the goods there.
            if (Crossings.IsOver(building, cell))
            {
                return Crossings.Mouths(building).MinBy(mouth => Math.Abs(mouth.C - cell.C) + Math.Abs(mouth.R - cell.R)).Center;
            }
        }
        var open = Beside(world, place);
        return open == cell ? place : open.Center;
    }

    // Outside, but in a cell that the slanted wall cuts. Nobody comes to a pile there, so it lies in the next open cell.
    private static Position BesideWall(World world, Building building, Position place)
    {
        var land = Placement.TheLand(world);
        var here = Cell.Of(place);
        var (best, least) = (building.Entrance.Center, long.MaxValue);
        for (var i = 0; i < 25; i++)
        {
            var cell = new Cell(here.C + (i % 5) - 2, here.R + (i / 5) - 2);
            var (x, z) = ((long)cell.Center.X - place.X, (long)cell.Center.Z - place.Z);
            if ((x * x) + (z * z) < least && land.Has(cell) && Placement.Ground(land, cell) == Refusal.None
                && !world.All<Building>().Any(item => !item.Component.Kind.Open && item.Component.Covers(cell)))
            {
                (best, least) = (cell.Center, (x * x) + (z * z));
            }
        }
        return best;
    }

    // A tree can stand on ground that is too steep to walk on. The land promises an open cell beside it.
    private static Cell Beside(World world, Position place)
    {
        var land = Placement.TheLand(world);
        var cell = Cell.Of(place);
        if (land.StepCost(cell.C, cell.R) > 0)
        {
            return cell;
        }
        var (best, nearest) = (cell, long.MaxValue);
        for (var i = 0; i < 9; i++)
        {
            var side = new Cell(cell.C + (i % 3) - 1, cell.R + (i / 3) - 1);
            long dx = side.Center.X - place.X;
            long dz = side.Center.Z - place.Z;
            if (land.StepCost(side.C, side.R) > 0 && (dx * dx) + (dz * dz) < nearest)
            {
                (best, nearest) = (side, (dx * dx) + (dz * dz));
            }
        }
        return best;
    }

    /// <summary>Each person has a small own shift, so that a group does not walk in one line.</summary>
    internal static Position Spot(Cell cell, Entity person)
    {
        // Each walker asks this in each tick, so it makes only one object.
        const int middle = Land.CellSize / 2;
        return new(
            (cell.C * Land.CellSize) + middle + ((((person.Id * 7) % 9) - 4) * 180),
            (cell.R * Land.CellSize) + middle + ((((person.Id * 5) % 9) - 4) * 180));
    }

    /// <summary>On a narrow floor, everybody keeps to the right. So two people who meet can pass.</summary>
    internal static Position Lane(Cell from, Cell to, Entity person)
    {
        var aside = 350 + (person.Id * 7 % 4 * 70);
        var middle = to.Center;
        return new(middle.X - ((to.R - from.R) * aside), middle.Z + ((to.C - from.C) * aside));
    }

    /// <summary>The place of a person inside a building.</summary>
    internal static Position Spot(Building building, Entity person)
    {
        const int wall = 700;
        if (building.Role == Role.Water)
        {
            return Doorway.Hall(building);
        }
        if (building.Slant != null)
        {
            var (wide, deep) = (building.Kind.Width * Land.CellSize, building.Kind.Depth * Land.CellSize);
            // Behind the middle, where nobody stands in the way from the door.
            return building.Walls.Out(
                wall + (person.Id * 613 % (wide - (2 * wall))) - (wide / 2), wall + (person.Id * 1_931 % ((deep / 2) - wall)) - (deep / 2));
        }
        var (width, depth) = (building.Columns * Land.CellSize, building.Rows * Land.CellSize);
        return new(
            (building.Column * Land.CellSize) + wall + (person.Id * 613 % (width - (2 * wall))),
            (building.Row * Land.CellSize) + wall + (person.Id * 1_931 % (depth - (2 * wall))));
    }
}
