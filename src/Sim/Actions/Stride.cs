using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;

namespace Terra.Sim.Actions;

/// <summary>
/// The steps of a body that the player leads by hand: straight to a place, with no search for a way. Walls, deep water
/// and steep ground stop it. The screen uses the same methods, so that the body obeys before the rules answer.
/// </summary>
public static partial class Stride
{
    /// <summary>The body stays this far from a wall, in millimetres.</summary>
    public const int Girth = 250;

    // From the middle of a normal tree to the middle of the body.
    private const int Trunk = 650;

    /// <summary>The longest step of a tick at this place, in millimetres.</summary>
    public static int Pace(World world, Ways ways, Entity person, Position at)
    {
        return Carriers.Pace(world, person, Math.Max(CostMap.Flat / 2, SwimRules.CostAt(world, ways, person, Cell.Of(at))));
    }

    /// <summary>
    /// The place after a short step, shorter than a cell. At a wall, the part of the step along the wall stays. An enemy
    /// keeps some room.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of this body.</param>
    /// <param name="person">The body. An enemy keeps some room.</param>
    /// <param name="from">The place of the body.</param>
    /// <param name="to">The end of the step.</param>
    /// <param name="goal">Where the body goes after the step. It can be far away. Null is the end of the step.</param>
    /// <param name="swims">Deep water does not stop this body: see <see cref="SwimRules.Check"/>.</param>
    public static Position Slide(World world, Ways ways, Entity person, Position from, Position to, Position? goal = null, bool swims = false) => Slide(world, ways, person, from, to, true, swims, goal);

    // Only a body that the player leads sees the trees and the open sides of a building. A soldier who fights stays dry.
    internal static Position Slide(World world, Ways ways, Entity person, Position from, Position to, bool isLed, bool swims, Position? goal = null)
    {
        var place = Slide(world, ways, from, to, isLed, swims, goal);
        var free = Elbows.Around(world, person, from, place);
        if (free == place)
        {
            return free;
        }

        // An enemy pushes nobody through a wall.
        return isLed && ways.HasDoors
            ? IsFree(world, ways, from, free, swims, true) && OffSolids(world, ways, from, free, swims) == free ? free : from
            : IsFree(world, ways, from, free, swims) ? free : from;
    }

    /// <summary>The same for a thing with no enemy, such as the wheels of a cart.</summary>
    internal static Position Slide(World world, Ways ways, Position from, Position to, bool isLed, bool swims, Position? goal = null)
    {
        var land = Placement(world);

        // Wheels know no door, so who pulls a cart stays out of a building.
        var isInside = isLed && ways.HasDoors;
        to = isInside ? to : BeforeWalls(world, ways, from, BeforeRock(world, from, to));
        var x = Math.Clamp(to.X, Girth, (land.Columns * Land.CellSize) - Girth - 1);
        var z = Math.Clamp(to.Z, Girth, (land.Rows * Land.CellSize) - Girth - 1);
        var side = Along(from.X, x, at => IsFree(world, ways, from, new(at, from.Z), swims, isInside));
        var place = new Position(side, Along(from.Z, z, at => IsFree(world, ways, new(side, from.Z), new(side, at), swims, isInside)));
        place = isInside ? OffSolids(world, ways, from, place, swims) : OffWalls(world, ways, from, place, swims);
        return isLed ? AroundTrees(world, ways, from, place, goal ?? to, swims, isInside) : place;
    }

    // The body slides along the rock. Someone who already stands in it, such as a worker, can only go out.
    private static Position BeforeRock(World world, Position from, Position to)
    {
        foreach (var (entity, building) in world.All<Building>())
        {
            if (building.Kind.Rock is 0 || !building.Holds(from) || IsOnlyPlanned(world, entity))
            {
                continue;
            }
            var rock = building.Kind.Rock;
            if (building.Slant != null)
            {
                var walls = building.Walls;
                var ((_, before), (aside, ahead)) = (walls.Into(from), walls.Into(to));
                var least = Math.Min(before, rock - walls.HalfDeep);
                return ahead >= least ? to : walls.Out(aside, least);
            }
            var (left, top) = (building.Column * Land.CellSize, building.Row * Land.CellSize);
            var (right, bottom) = (left + (building.Columns * Land.CellSize), top + (building.Rows * Land.CellSize));
            return building.Turn switch
            {
                0 => to with { Z = Math.Max(to.Z, Math.Min(from.Z, top + rock)) },
                1 => to with { X = Math.Min(to.X, Math.Max(from.X, right - rock)) },
                2 => to with { Z = Math.Min(to.Z, Math.Max(from.Z, bottom - rock)) },
                _ => to with { X = Math.Max(to.X, Math.Min(from.X, left + rock)) },
            };
        }
        return to;
    }

    // The rock shows with the first work.
    private static bool IsOnlyPlanned(World world, Entity building) => world.Has<Site>(building) && Construction.Progress(world, building) <= 0;

    // The body goes around a trunk. Someone who already stands in one can only go out.
    private static Position AroundTrees(World world, Ways ways, Position from, Position to, Position goal, bool swims, bool isInside)
    {
        foreach (var (entity, size) in Trunks(world))
        {
            var trunk = world.Get<Position>(entity);
            var wide = Trunk * size / 1000;
            if (Math.Abs(to.X - trunk.X) >= wide || Math.Abs(to.Z - trunk.Z) >= wide)
            {
                continue;
            }
            var least = Math.Min(wide, Apart(from, trunk));
            if (Apart(to, trunk) < least)
            {
                // Who wants to stand in the trunk comes as near as possible. Everybody else goes around it, if no wall is there.
                var next = Apart(goal, trunk) < wide ? to : Beside(trunk, from, goal, Apart(from, to));
                var round = OnRing(trunk, next, least);
                return round is not null && IsFree(world, ways, from, round, swims, isInside)
                    && (isInside ? OffSolids(world, ways, from, round, swims) : BeforeWalls(world, ways, from, round)) == round ? round : from;
            }
        }
        return to;
    }

    // A step at a right angle to the trunk. The far goal says to which side, because a short step has no exact direction.
    private static Position Beside(Position trunk, Position from, Position goal, long step)
    {
        long x = from.X - trunk.X;
        long z = from.Z - trunk.Z;
        step = ((goal.Z - trunk.Z) * x) - ((goal.X - trunk.X) * z) < 0 ? -step : step;
        var far = Math.Max(1, Apart(from, trunk));
        return new(from.X - Whole(z * step, far), from.Z + Whole(x * step, far));
    }

    // The place at this distance from the trunk, on the line to another place. It is never nearer, or the next step would
    // begin in the trunk. In the middle of the trunk, there is no such line.
    private static Position? OnRing(Position trunk, Position at, long far)
    {
        long x = at.X - trunk.X;
        long z = at.Z - trunk.Z;
        var apart = Apart(at, trunk);
        return apart == 0 ? null : new(trunk.X + Outward(x * far, apart), trunk.Z + Outward(z * far, apart));
    }

    // The steps of a fast screen have only some millimetres. Without the nearest number, the body would stand still.
    private static int Whole(long value, long by) => (int)((value + (Math.Sign(value) * by / 2)) / by);

    private static int Outward(long value, long by) => (int)((value + (Math.Sign(value) * (by - 1))) / by);

    private static long Apart(Position a, Position b)
    {
        long x = a.X - b.X;
        long z = a.Z - b.Z;
        return WholeMath.Root((x * x) + (z * z));
    }

    /// <summary>A body can stand here and touches no wall.</summary>
    public static bool HasRoom(World world, Ways ways, Position at)
    {
        for (var i = 0; i < 4; i++)
        {
            if (!ways.HasGround(world, Cell.Of(new(at.X + (i % 2 == 0 ? -Girth : Girth), at.Z + (i < 2 ? -Girth : Girth)))))
            {
                return false;
            }
        }
        return HasRoomAtWalls(world, ways, at);
    }

    private static IEnumerable<(Entity Entity, int Size)> Trunks(World world) =>
        world.All<Tree>().Select(item => (item.Entity, item.Component.SizePermille))
            .Concat(world.All<Stump>().Where(item => item.Component.Stands(world.Now)).Select(item => (item.Entity, item.Component.SizePermille)));

    /// <summary>One tick of the way. It is false at the end, or at a wall.</summary>
    internal static bool Go(World world, Ways ways, Entity person, Position to, bool isLed)
    {
        var from = world.Get<Position>(person);
        var pace = Pace(world, ways, person, from);
        long dx = to.X - from.X;
        long dz = to.Z - from.Z;
        var length = WholeMath.Root((dx * dx) + (dz * dz));
        var next = length <= pace ? to : new(from.X + (int)(dx * pace / length), from.Z + (int)(dz * pace / length));
        var place = Slide(world, ways, person, from, next, isLed, isLed && SwimRules.Check(world, person) == Refusal.None, to);
        world.Set(person, place);
        return place != to && place != from;
    }

    private static Land Placement(World world) => Buildings.Placement.TheLand(world);

    // The whole step, or the part of it up to the wall.
    private static int Along(int from, int to, Func<int, bool> isFree)
    {
        if (to == from || isFree(to))
        {
            return to;
        }
        var edge = to > from
            ? (((from + Girth) / Land.CellSize) + 1) * Land.CellSize - Girth - 1
            : ((from - Girth) / Land.CellSize * Land.CellSize) + Girth;
        var isOnTheWay = to > from ? edge > from && edge < to : edge < from && edge > to;
        return isOnTheWay && isFree(edge) ? edge : from;
    }

    // The middle of the body and its four corners. A corner that is already behind a wall does not count: a person can
    // stand very near to one when the player takes the body.
    private static bool IsFree(World world, Ways ways, Position from, Position to, bool swims, bool isInside = false)
    {
        var cell = Cell.Of(to);
        bool IsOpen(Cell here, Cell there) => isInside ? ways.IsOpenToLed(world, here, there, swims) : ways.IsOpenToWalls(world, here, there, swims);
        if (!IsOpen(Cell.Of(from), cell))
        {
            return false;
        }
        for (var i = 0; i < 4; i++)
        {
            var (x, z) = (i % 2 == 0 ? -Girth : Girth, i < 2 ? -Girth : Girth);
            var corner = Cell.Of(new(to.X + x, to.Z + z));
            if (corner != Cell.Of(new(from.X + x, from.Z + z)) && !IsOpen(cell, corner))
            {
                return false;
            }
        }
        return true;
    }
}
