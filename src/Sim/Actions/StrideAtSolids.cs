using Terra.Sim.Buildings;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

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
    private const int Directions = 32;
    private const int Farther = 500;

    // The body on the screen is at most so far before the rules, and it does not see a smaller distance.
    private const int MostTicks = 12;
    private const int Close = 15;

    // Through a door, somebody in a room sees only a few of these ways.
    private const int Open = 7;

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

    /// <summary>A site has nothing solid before its work begins.</summary>
    internal static bool Stands(World world, Entity entity, Building building) =>
        !building.Kind.Open && Construction.IsClear(world, entity) && !IsOnlyPlanned(world, entity);

    /// <summary>
    /// The rules bring a led body to this place when it goes straight for it from there. Behind an inner corner they do not:
    /// the body slides into the corner and stays.
    /// </summary>
    public static bool ComesTo(World world, Ways ways, Entity person, Position from, Position to)
    {
        var pace = Pace(world, ways, person, from);
        for (var i = 0; from != to && i < MostTicks; i++)
        {
            var next = Slide(world, ways, person, from, Aim.Apart(from, to) <= pace ? to : Hitch.Toward(from, to, pace), to);
            if (next == from)
            {
                break;
            }
            from = next;
        }
        return Reach.Near(from, to, Close);
    }

    /// <summary>
    /// Where somebody goes whom the player lets go at a side of a building, or null when the way of all people is good: out
    /// through the door. Deep in a house no straight way leads out, and then the person takes that usual way too.
    /// </summary>
    internal static Act? WayOut(World world, Position at)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (IsNear(building, at) && building.Holds(at) && Stands(world, entity, building) && !IsClear(world, at, building.Door.Center)
                && Exits(world, building, at).Straight is { Count: > 0 } exits)
            {
                return Act.StrideTo(exits.MinBy(to => Aim.Apart(at, to))!) with { Target = entity.Id };
            }
        }
        return null;
    }

    /// <summary>
    /// The nearest open ground from which a body walks straight to this place. It is the place itself outside of the buildings,
    /// and null for a place behind walls, such as a room with a door.
    /// </summary>
    internal static Position? OpenSide(World world, Position at)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (IsNear(building, at) && building.Holds(at) && Stands(world, entity, building))
            {
                var (seen, exits) = Exits(world, building, at);
                return seen < Open ? null : exits.MinBy(to => Aim.Apart(at, to));
            }
        }
        return at;
    }

    // How many of the ways nothing solid stops, and the open ground at the end of those that are wide enough for a body.
    private static (int Seen, List<Position> Straight) Exits(World world, Building building, Position at)
    {
        var (seen, straight) = (0, new List<Position>());
        for (var i = 0; i < Directions; i++)
        {
            var angle = i * 360 / Directions;
            var isOut = false;
            for (var far = Farther; !isOut && far <= (building.Kind.Width + building.Kind.Depth) * Land.CellSize; far += Farther)
            {
                var to = new Position(at.X + (int)((long)far * Compass.Cos(angle) / Compass.One), at.Z + (int)((long)far * Compass.Sin(angle) / Compass.One));
                if (Solids.IsBetween(building, at, to))
                {
                    break;
                }
                isOut = IsOutside(world, to);
                if (isOut && IsClear(world, at, to))
                {
                    straight.Add(to);
                }
            }
            seen += isOut ? 1 : 0;
        }
        return (seen, straight);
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

    /// <summary>A body can walk straight from one place to the other one, and nothing solid touches it.</summary>
    internal static bool IsClear(World world, Position from, Position to)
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
