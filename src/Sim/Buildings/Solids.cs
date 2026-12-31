using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Sim.Buildings;

/// <summary>
/// What stops a body that the player leads in a building: the walls, the screens, the fences and the large things of its
/// model. Open ground and the ground under a roof stop nobody. The rows are in <see cref="SolidRows"/>.
/// </summary>
internal static class Solids
{
    /// <summary>The side of a square of the rows, in millimetres.</summary>
    public const int Square = 200;

    /// <summary>The body stays this far from a solid part. The squares are already a little larger than the model.</summary>
    public const int Air = 200;

    // A step of this length never goes through the thinnest part.
    private const int Step = 150;

    // A place on a slanted line loses a millimetre. Without this, a long walk along a wall would end in it.
    private const int Rounding = 4;

    // A body in a corner touches some boxes at one time, and each one can push it to another one.
    private const int Pushes = 6;

    private static readonly Dictionary<(BuildingType, Civilization), Box[]> Known = SolidRows.All.ToDictionary(row => row.Key, row => Boxes(row.Key, row.Value));

    /// <summary>The solid boxes of a building, in millimetres from its middle, as <see cref="WallBox.Into"/> counts.</summary>
    public static Box[] Of(Building building) => Known.GetValueOrDefault((building.Type, building.Builders), []);

    /// <summary>
    /// Where a step ends in this building. The body slides along each solid part. Someone who already stands at one, such as
    /// a worker, can only go away from it.
    /// </summary>
    public static Position Slide(Building building, Position from, Position to)
    {
        var walls = building.Walls;
        var ((x, z), (endX, endZ)) = (walls.Into(from), walls.Into(to));
        var near = Near(building, (x, z), (endX, endZ), Air);
        if (near.Count == 0)
        {
            return to;
        }
        var (wayX, wayZ) = (endX - x, endZ - z);
        var steps = Math.Max(1, (Math.Max(Math.Abs(wayX), Math.Abs(wayZ)) + Step - 1) / Step);
        var isTouched = false;
        for (var i = 1; i <= steps; i++)
        {
            var next = (X: x + (wayX * i / steps) - (wayX * (i - 1) / steps), Z: z + (wayZ * i / steps) - (wayZ * (i - 1) / steps));
            var isPushed = true;
            for (var push = 0; isPushed && push < Pushes; push++)
            {
                isPushed = false;
                foreach (var (box, air) in near)
                {
                    var free = box.Clear((x, z), next, air);
                    isPushed |= free != next;
                    next = free;
                }
                isTouched |= isPushed;
            }
            if (isPushed)
            {
                break;
            }
            (x, z) = next;
        }
        return isTouched ? walls.Out(x, z) : to;
    }

    /// <summary>The body can stand here and touches no solid part of this building.</summary>
    public static bool HasRoom(Building building, Position at) =>
        building.Walls.Into(at) is var place && Near(building, place, place, Air - Rounding).Count == 0;

    /// <summary>The body can go straight from one place to the other one. A part that it already touches does not count.</summary>
    public static bool IsStraight(Building building, Position from, Position to) => Slide(building, from, to) == to;

    /// <summary>A solid part is on the line between two places. A part in which somebody stands does not count.</summary>
    public static bool IsBetween(Building building, Position one, Position other)
    {
        var walls = building.Walls;
        var (from, to) = (walls.Into(one), walls.Into(other));
        if (Math.Min(from.Aside, to.Aside) > walls.HalfWide || Math.Max(from.Aside, to.Aside) < -walls.HalfWide
            || Math.Min(from.Ahead, to.Ahead) > walls.HalfDeep || Math.Max(from.Ahead, to.Ahead) < -walls.HalfDeep)
        {
            return false;
        }
        return Of(building).Any(box => box.Crosses(from, to) && box.Far(from) > 0 && box.Far(to) > 0);
    }

    // The boxes that the way can touch, each with the air that the body keeps from it. Who stands in a box has no air.
    private static List<(Box Box, long Air)> Near(Building building, (long X, long Z) from, (long X, long Z) to, int air)
    {
        List<(Box, long)> near = [];
        var (left, right) = (Math.Min(from.X, to.X) - air, Math.Max(from.X, to.X) + air);
        var (back, front) = (Math.Min(from.Z, to.Z) - air, Math.Max(from.Z, to.Z) + air);
        var walls = building.Walls;
        if (left > walls.HalfWide || right < -walls.HalfWide || back > walls.HalfDeep || front < -walls.HalfDeep)
        {
            return near;
        }
        foreach (var box in Of(building))
        {
            var far = box.Far(from);
            if (far == 0)
            {
                // Someone who stands in a solid part, such as a worker in the rock, can go out over all of it.
                return from == to ? [(box, 0)] : [];
            }
            if (box.Left < right && box.Right > left && box.Back < front && box.Front > back)
            {
                near.Add((box, far >= Air - Rounding ? air : far + 1));
            }
        }
        return from == to ? [.. near.Where(item => item.Item1.Far(from) < air)] : near;
    }

    private static Box[] Boxes((BuildingType Type, Civilization Builders) key, short[] row)
    {
        var kind = BuildingKinds.Of(key.Type, key.Builders);
        var (wide, deep) = (kind.Width * Terrain.Land.CellSize / 2, kind.Depth * Terrain.Land.CellSize / 2);
        return [.. row.Chunk(4).Select(box => new Box((box[0] * Square) - wide, (box[1] * Square) - deep, (box[2] * Square) - wide, (box[3] * Square) - deep))];
    }

    /// <summary>A solid part. Back is the side away from the front of the building.</summary>
    internal readonly record struct Box(int Left, int Back, int Right, int Front)
    {
        /// <summary>From its side to a place. It is 0 inside.</summary>
        public long Far((long X, long Z) at)
        {
            var (x, z) = (Math.Max(0, Math.Max(Left - at.X, at.X - Right)), Math.Max(0, Math.Max(Back - at.Z, at.Z - Front)));
            return WholeMath.Root((x * x) + (z * z));
        }

        /// <summary>The line touches it. The answer is the same in both directions.</summary>
        public bool Crosses((long X, long Z) from, (long X, long Z) to)
        {
            if (Math.Max(from.X, to.X) < Left || Math.Min(from.X, to.X) > Right || Math.Max(from.Z, to.Z) < Back || Math.Min(from.Z, to.Z) > Front)
            {
                return false;
            }
            int Side(long x, long z) => Math.Sign(((to.X - from.X) * (z - from.Z)) - ((to.Z - from.Z) * (x - from.X)));
            var sum = Side(Left, Back) + Side(Right, Back) + Side(Left, Front) + Side(Right, Front);
            return Math.Abs(sum) < 4;
        }

        /// <summary>The place itself, or the nearest one with this air. A short step that ends inside goes back to its side.</summary>
        public (long X, long Z) Clear((long X, long Z) from, (long X, long Z) at, long air)
        {
            var (x, z) = (at.X < Left ? at.X - Left : at.X > Right ? at.X - Right : 0, at.Z < Back ? at.Z - Back : at.Z > Front ? at.Z - Front : 0);
            if (Math.Abs(x) >= air || Math.Abs(z) >= air)
            {
                return at;
            }
            if (x != 0 && z != 0)
            {
                // Around a corner, everybody keeps the same distance from it.
                var far = WholeMath.Root((x * x) + (z * z));
                return far >= air ? at : ((x < 0 ? Left : Right) + Outward(x * air, far), (z < 0 ? Back : Front) + Outward(z * air, far));
            }
            var isAside = x != 0 || (z == 0 && (from.X < Left || from.X > Right));
            return isAside ? (((x != 0 ? x : from.X - Left) < 0) ? Left - air : Right + air, at.Z)
                : (at.X, ((z != 0 ? z : from.Z - Back) < 0) ? Back - air : Front + air);
        }

        private static long Outward(long value, long by) => (value + (Math.Sign(value) * (by - 1))) / by;
    }
}
