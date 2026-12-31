using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Actions;

/// <summary>
/// The walls of the buildings that stand aslant. The lines of the cells do not follow them, so the body slides along the true
/// wall. Its only way in and out is the opening in the front.
/// </summary>
public static partial class Stride
{
    // Half of the opening in the front, for the middle of the body. A straight building has an opening of one cell too.
    private const int Opening = (Land.CellSize / 2) - Girth;

    // Each place on a slanted line loses a millimetre. Without this, a long walk along a wall would end in it.
    private const int Rounding = 4;

    // The place that the walls leave. A corner of two houses can hold the body.
    private static Position OffWalls(World world, Ways ways, Position from, Position place, bool swims)
    {
        var free = BeforeWalls(world, ways, from, place);
        return free == place || (IsFree(world, ways, from, free, swims) && BeforeWalls(world, ways, from, free) is var again && IsSame(again, free)) ? free : from;
    }

    private static bool IsSame(Position a, Position b) => Math.Abs(a.X - b.X) <= Rounding && Math.Abs(a.Z - b.Z) <= Rounding;

    private static Position BeforeWalls(World world, Ways ways, Position from, Position to)
    {
        foreach (var building in ways.Walls(world, Cell.Of(from)))
        {
            to = Beside(building, from, to, ways.HasDoors);
        }
        return to;
    }

    private static Position Beside(Building building, Position from, Position to, bool hasDoor)
    {
        var walls = building.Walls;
        var ((side, front), (aside, ahead)) = (walls.Into(from), walls.Into(to));
        long middle = building.DoorAside;
        var isAtDoor = hasDoor && Math.Abs(aside - middle) <= Opening;
        if (walls.Holds(from) && !hasDoor)
        {
            // Who took the poles from inside, over the open side of a building, can only come out.
            return walls.Deep(to) <= walls.Deep(from) ? to : from;
        }
        if (walls.Holds(from))
        {
            // Someone who already stands at a wall can only go away from it.
            var (wide, deep) = ((long)walls.HalfWide - Girth, (long)walls.HalfDeep - Girth);
            var isInDoor = front > deep + Rounding && Math.Abs(side - middle) <= Opening + Rounding;
            var most = isAtDoor || isInDoor ? long.MaxValue : Math.Max(front, deep);
            var (left, right) = isInDoor && !isAtDoor ? (middle - Opening, middle + Opening) : (Math.Min(side, -wide), Math.Max(side, wide));
            var (x, z) = (Math.Clamp(aside, left, right), Math.Clamp(ahead, Math.Min(front, -deep), most));
            return x == aside && z == ahead ? to : walls.Out(x, z);
        }
        var air = walls.Far(from) is var far && far >= Girth - Rounding ? Girth : (int)far + 1;
        if (isAtDoor && front >= walls.HalfDeep)
        {
            return to;
        }
        if (front >= walls.HalfDeep && front < walls.HalfDeep + air && ahead < front && Math.Abs(side - middle) <= Opening + Rounding && hasDoor)
        {
            // Between the posts of the door.
            return walls.Out(Math.Clamp(aside, middle - Opening, middle + Opening), ahead);
        }

        // The wall that the body comes from holds it, however long the step is.
        if (Math.Abs(side) >= walls.HalfWide && Math.Abs(ahead) < walls.HalfDeep && Math.Abs(aside) < walls.HalfWide + air)
        {
            return walls.Out(side < 0 ? -walls.HalfWide - air : walls.HalfWide + air, ahead);
        }
        if (Math.Abs(front) >= walls.HalfDeep && Math.Abs(aside) < walls.HalfWide && Math.Abs(ahead) < walls.HalfDeep + air)
        {
            return walls.Out(aside, front < 0 ? -walls.HalfDeep - air : walls.HalfDeep + air);
        }
        return walls.Clear(to, air);
    }

    private static bool HasRoomAtWalls(World world, Ways ways, Position at)
    {
        foreach (var building in ways.Walls(world, Cell.Of(at)))
        {
            if (building.Holds(at) || building.Walls.Far(at) < Girth - Rounding)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>From the middle of a walker to a slanted wall, in millimetres.</summary>
    internal const int Shoulder = Girth + 50;

    /// <summary>
    /// Beside a slanted wall, the straight step of a walker between two cells can touch a corner. The body goes around it, and
    /// it is never faster for that.
    /// </summary>
    internal static void KeepOff(World world, Ways roads, Entity person, Position from, int cost)
    {
        var at = world.Get<Position>(person);
        if (roads.Walls(world, Cell.Of(at)).IsEmpty)
        {
            return;
        }
        var free = roads.KeepOff(world, from, at, Shoulder);
        if (free != at)
        {
            var pace = Carriers.Pace(world, person, cost);
            world.Set(person, Reach.Near(from, free, pace) ? free : Hitch.Toward(from, free, pace));
        }
    }
}
