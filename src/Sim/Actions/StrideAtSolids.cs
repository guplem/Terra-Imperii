using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Actions;

/// <summary>
/// A body that the player leads on its feet walks into a building from each open side, and only the solid parts of the model
/// stop it. Wheels and people who fight on their own have the closed box of <see cref="WallBox"/>.
/// </summary>
public static partial class Stride
{
    // A slide of a millimetre is only a rounding. Without this, a body in a corner would never end its step.
    private const int Still = 1;

    // The ways out that a person looks at, and the places on each one.
    private const int Directions = 16;
    private const int Farther = 500;

    // The place that the solid parts leave. A gap between two buildings can hold the body.
    private static Position OffSolids(World world, Ways ways, Position from, Position to, bool swims)
    {
        var place = to;
        foreach (var (entity, building) in world.All<Building>())
        {
            if (IsNear(building, from) && Stands(world, entity, building))
            {
                place = Solids.Slide(building, from, place);
            }
        }
        var isStill = Math.Abs(place.X - from.X) <= Still && Math.Abs(place.Z - from.Z) <= Still;
        return place == to || (!isStill && IsFree(world, ways, from, place, swims, true) && IsPast(world, from, place)) ? place : from;
    }

    // One building must not push the body into the next one.
    private static bool IsPast(World world, Position from, Position place)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (IsNear(building, place) && !Solids.HasRoom(building, place) && Solids.HasRoom(building, from) && Stands(world, entity, building))
            {
                return false;
            }
        }
        return true;
    }

    // A step is shorter than a cell.
    private static bool IsNear(Building building, Position at)
    {
        var reach = ((building.Kind.Width + building.Kind.Depth) * Land.CellSize / 2) + (2 * Land.CellSize);
        return !building.Kind.Open && Math.Abs(building.Middle.X - at.X) < reach && Math.Abs(building.Middle.Z - at.Z) < reach;
    }

    // A site has nothing solid before its work begins.
    private static bool Stands(World world, Entity entity, Building building) =>
        !building.Kind.Open && Construction.IsClear(world, entity) && !IsOnlyPlanned(world, entity);

    /// <summary>
    /// Where somebody goes whom the player lets go at a side of a building, or null when the way of all people is good: out
    /// through the door. A wall can be between this place and the door, and nobody walks through it.
    /// </summary>
    internal static Act? WayOut(World world, Position at)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (!IsNear(building, at) || !building.Holds(at) || !Stands(world, entity, building) || IsClear(world, at, building.Door.Center))
            {
                continue;
            }
            for (var far = Farther; far <= (building.Kind.Width + building.Kind.Depth) * Land.CellSize; far += Farther)
            {
                for (var i = 0; i < Directions; i++)
                {
                    var angle = i * 360 / Directions;
                    var to = new Position(at.X + (int)((long)far * Compass.Cos(angle) / Compass.One), at.Z + (int)((long)far * Compass.Sin(angle) / Compass.One));
                    if (IsOutside(world, to) && IsClear(world, at, to))
                    {
                        return Act.StrideTo(to) with { Target = entity.Id };
                    }
                }
            }
        }
        return null;
    }

    // Some air to all buildings, so the next walk begins on open ground.
    private static bool IsOutside(World world, Position at)
    {
        var (land, cell) = (Placement(world), Cell.Of(at));
        if (!land.Has(cell) || land.StepCost(cell.C, cell.R) == 0)
        {
            return false;
        }
        foreach (var (_, building) in world.All<Building>())
        {
            if (!building.Kind.Open && (building.Covers(cell) || building.Walls.Far(at) < Girth))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsClear(World world, Position from, Position to)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (!Solids.IsStraight(building, from, to) && Stands(world, entity, building))
            {
                return false;
            }
        }
        return true;
    }
}
