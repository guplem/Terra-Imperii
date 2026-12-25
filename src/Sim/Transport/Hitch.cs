using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Transport;

/// <summary>
/// A leader and a carrier with a stiff pole between them. The wheels roll and never slide to the side, so the way of the
/// carrier through a curve is shorter than the one of the leader.
/// </summary>
public static class Hitch
{
    // In percent of the pole.
    private const int Loose = 130;

    // The ground around the wheels has its look at these fixed points, which lie on a square and then move to the circle.
    // They are less than 3 centimetres apart. Points that began at the leader gave another answer after each step, so a
    // leader beside a wall went to and fro for ever.
    private const int PerHalfEdge = 50;
    private const int Points = 8 * PerHalfEdge;
    private const int Unit = 1_000_000;
    private static readonly Position[] Circle = [.. Enumerable.Range(0, Points).Select(OnCircle)];

    /// <summary>The place of the wheels after a step of the leader.</summary>
    public static Position Follow(Position wheels, Position leader, int pole) => Toward(leader, wheels, pole);

    /// <summary>
    /// The same, but the wheels go along a wall and not through its corner. A cart that hangs too far behind its leader
    /// comes free, because a bad corner must never hold it for ever.
    /// </summary>
    public static Position Behind(World world, Ways roads, Position wheels, Position leader, int pole)
    {
        var goal = Follow(wheels, leader, pole);
        if (roads.IsOpenToWalls(world, Cell.Of(wheels), Cell.Of(goal), false) && !roads.IsBehindWall(world, wheels, goal))
        {
            return goal;
        }
        var place = Stride.Slide(world, roads, wheels, goal, false, false);
        return Reach.Near(place, leader, pole * Loose / 100) ? place : goal;
    }

    /// <summary>
    /// The next place of a leader who wants to go back past the own carrier: some steps around it, while the wheels turn on
    /// the spot. It is null when the leader can go straight, or when there is no room to turn.
    /// </summary>
    public static Position? Around(Position wheels, Position from, Position to, int pace, int pole, Func<Position, bool> isFree)
    {
        // A goal beside the carrier is inside the circle, and nobody finds it on the circle.
        if (IsInFront(wheels, from, to) || Reach.Near(wheels, to, pole))
        {
            return null;
        }
        // The shorter side of the circle, or the other one when a wall stands there.
        long cross = ((long)(from.X - wheels.X) * (to.Z - from.Z)) - ((long)(from.Z - wheels.Z) * (to.X - from.X));
        var shorter = cross >= 0 ? 1 : -1;
        return Turn(shorter) ?? Turn(-shorter);

        Position? Turn(int side)
        {
            var next = NextPoint(wheels, from, side);
            var steps = 0;
            for (var isThere = false; !isThere; steps++)
            {
                var at = PointAt(wheels, next + (side * steps), pole);
                if (steps > Points / 2 || !isFree(at))
                {
                    return null;
                }
                isThere = IsInFront(wheels, at, to);
            }

            // How many points the step passes. A very short step can lose a millimetre and pass a point backward.
            var place = Side(wheels, from, side, pace, pole);
            var passed = side * (NextPoint(wheels, place, side) - next);
            passed = ((passed % Points) + Points) % Points;
            passed = passed > Points * 3 / 4 ? 0 : passed;
            if (passed >= steps)
            {
                return PointAt(wheels, next + (side * (steps - 1)), pole);
            }
            if (place != from && isFree(place))
            {
                return place;
            }

            // The points are free, but the corner of a wall can be between two of them. Then the step ends at the next one.
            var point = PointAt(wheels, next + (side * passed), pole);
            return point != from ? point : PointAt(wheels, next + (side * (passed + 1)), pole);
        }
    }

    // The first point from here on this side. A leader who stands on a point gets the one after it.
    private static int NextPoint(Position wheels, Position from, int side)
    {
        long x = from.X - wheels.X;
        long z = from.Z - wheels.Z;
        var most = Math.Max(1, Math.Max(Math.Abs(x), Math.Abs(z)));

        // The way along the square, from its corner in the north-east to the south, in parts of a point.
        var along = x == most ? z + most : z == most ? (3 * most) - x : x == -most ? (5 * most) - z : (7 * most) + x;
        return side > 0 ? (int)(along * PerHalfEdge / most) + 1 : (int)(((along * PerHalfEdge) + most - 1) / most) - 1;
    }

    private static Position PointAt(Position wheels, int number, int pole)
    {
        var point = Circle[((number % Points) + Points) % Points];
        return new(wheels.X + (int)((long)point.X * pole / Unit), wheels.Z + (int)((long)point.Z * pole / Unit));
    }

    private static Position OnCircle(int number)
    {
        var (edge, at) = Math.DivRem(number, 2 * PerHalfEdge);
        var (x, z) = edge switch { 0 => (PerHalfEdge, at - PerHalfEdge), 1 => (PerHalfEdge - at, PerHalfEdge), 2 => (-PerHalfEdge, PerHalfEdge - at), _ => (at - PerHalfEdge, -PerHalfEdge) };
        return Toward(new(0, 0), new(x * Unit, z * Unit), Unit);
    }

    // The leader can go straight to this place, and the carrier only follows.
    private static bool IsInFront(Position wheels, Position leader, Position to) =>
        ((long)(leader.X - wheels.X) * (to.X - leader.X)) + ((long)(leader.Z - wheels.Z) * (to.Z - leader.Z)) >= 0;

    // A step along the circle around the wheels.
    private static Position Side(Position wheels, Position from, int side, int step, int pole)
    {
        long x = from.X - wheels.X;
        long z = from.Z - wheels.Z;
        var length = Math.Max(1, WholeMath.Root((x * x) + (z * z)));
        return Toward(wheels, new(from.X - (int)(side * z * step / length), from.Z + (int)(side * x * step / length)), pole);
    }

    /// <summary>The place at this distance from the first one, on the line to the second one.</summary>
    internal static Position Toward(Position from, Position goal, int distance)
    {
        long dx = goal.X - from.X;
        long dz = goal.Z - from.Z;
        var apart = WholeMath.Root((dx * dx) + (dz * dz));
        return apart == 0 ? goal : new(from.X + (int)(dx * distance / apart), from.Z + (int)(dz * distance / apart));
    }
}
