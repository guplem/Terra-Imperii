using System.Numerics;
using Terra.Sim.Terrain;

namespace Terra.Play.Roads;

/// <summary>
/// Where the player sees each cell of the roads. The rules build a road from cell to cell, so a road at an angle is a
/// stair. Here each cell goes toward the middle between its two neighbors, and the stair becomes a straight line. Only the
/// picture uses it: the people still walk from cell to cell, and the line is never so far away that they leave the stones.
/// </summary>
public sealed class RoadShape
{
    /// <summary>The farthest way of a cell from its place, in cells. A road at 18 degrees or less needs all of it.</summary>
    public const float Farthest = 0.5f;

    // More turns give a straighter line for a road that is nearly straight. A change is seen so many cells away.
    private const int Turns = 16;

    // How much of its own place a cell keeps in each turn.
    private const float Keeps = 0.4f;

    // A house at a corner may lose this much of the ground beside it, in cells.
    private const float AtCorner = 0.25f;

    // The first four share a side with the cell, and the others a corner.
    private static readonly (int C, int R)[] Sides = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    private readonly Dictionary<Cell, Bend> _bends;
    private readonly Dictionary<Cell, Vector2> _at;

    private RoadShape(Dictionary<Cell, Bend> bends, Dictionary<Cell, Vector2> at) => (_bends, _at) = (bends, at);

    public static RoadShape None { get; } = new([], []);

    /// <param name="roads">All cells with a road, ready or not.</param>
    /// <param name="isFixed">Something meets the road here, such as a door, so the cell stays at its place.</param>
    /// <param name="isTaken">Something else stands in this cell, such as a wall. The road does not go nearer.</param>
    /// <param name="before">The shape before a change. Then only the roads near the change are made again.</param>
    public static RoadShape Of(IReadOnlySet<Cell> roads, Func<Cell, bool> isFixed, Func<Cell, bool> isTaken, RoadShape? before = null)
    {
        var old = before ?? None;
        var bends = roads.ToDictionary(cell => cell, cell => BendOf(cell, roads, isFixed, isTaken));
        var changed = bends.Where(item => !old._bends.TryGetValue(item.Key, out var bend) || bend != item.Value).Select(item => item.Key).ToList();
        if (changed.Count == 0 && bends.Count == old._bends.Count)
        {
            return old;
        }
        var moved = Near(changed, bends);
        var places = Relax(Near(moved, bends), bends);
        return new(bends, roads.ToDictionary(cell => cell, cell => moved.Contains(cell) ? places[cell] : old._at[cell]));
    }

    public bool Has(Cell cell) => _at.ContainsKey(cell);

    /// <summary>The place of this cell of a road in the picture, in metres.</summary>
    public Vector2 At(Cell cell) => _at[cell];

    /// <summary>The cells that the road goes to from here.</summary>
    public IEnumerable<Cell> Next(Cell cell) => NextOf(cell, _bends[cell]);

    private static IEnumerable<Cell> NextOf(Cell cell, Bend bend)
    {
        for (var side = 0; side < Sides.Length; side++)
        {
            if ((bend.Next & (1 << side)) != 0)
            {
                yield return Beside(cell, side);
            }
        }
    }

    private static Cell Beside(Cell cell, int side) => new(cell.C + Sides[side].C, cell.R + Sides[side].R);

    private static Bend BendOf(Cell cell, IReadOnlySet<Cell> roads, Func<Cell, bool> isFixed, Func<Cell, bool> isTaken)
    {
        var (near, next, taken) = (0, 0, 0);
        for (var side = 0; side < Sides.Length; side++)
        {
            var other = Beside(cell, side);
            near |= roads.Contains(other) ? 1 << side : 0;
            taken |= !roads.Contains(other) && isTaken(other) ? 1 << side : 0;
        }
        var isWide = false;
        for (var side = 0; side < 4; side++)
        {
            // The corner 4 + i lies between the sides i and i + 1.
            var (one, two, corner) = (Is(near, side), Is(near, (side + 1) % 4), Is(near, 4 + side));
            next |= one ? 1 << side : 0;
            next |= corner && !one && !two ? 1 << (4 + side) : 0;
            isWide |= one && two && corner;
        }
        return new((byte)next, (byte)taken, isWide || BitOperations.PopCount((uint)next) != 2 || isFixed(cell));
    }

    private static bool Is(int sides, int side) => (sides & (1 << side)) != 0;

    // A cell hears of another one only along the road, one step in each turn.
    private static HashSet<Cell> Near(IReadOnlyCollection<Cell> from, Dictionary<Cell, Bend> bends)
    {
        var found = from.ToHashSet();
        var edge = from;
        for (var turn = 0; turn < Turns && edge.Count > 0; turn++)
        {
            edge = [.. edge.SelectMany(cell => NextOf(cell, bends[cell])).Where(found.Add)];
        }
        return found;
    }

    private static Dictionary<Cell, Vector2> Relax(HashSet<Cell> cells, Dictionary<Cell, Bend> bends)
    {
        Cell[] all = [.. cells];
        var number = all.Index().ToDictionary(item => item.Item, item => item.Index);
        var aside = new Vector2[all.Length];
        // The cells at the edge of this part have a neighbor outside. They stay, and no cell that counts hears of it.
        var free = all.Index().Where(item => !bends[item.Item].IsFixed)
            .Select(item => (At: item.Index, Ends: NextOf(item.Item, bends[item.Item]).ToArray())).Where(item => item.Ends.All(number.ContainsKey))
            .Select(item => (item.At, One: number[item.Ends[0]], Two: number[item.Ends[1]], Middle: (Way(all[item.At], item.Ends[0]) + Way(all[item.At], item.Ends[1])) / 2)).ToArray();
        for (var turn = 0; turn < Turns; turn++)
        {
            var next = (Vector2[])aside.Clone();
            foreach (var (at, one, two, middle) in free)
            {
                var wish = (aside[at] * Keeps) + ((middle + ((aside[one] + aside[two]) / 2)) * (1 - Keeps));
                next[at] = Within(wish, bends[all[at]].Taken);
            }
            aside = next;
        }
        return all.Index().ToDictionary(item => item.Item, item => (new Vector2(item.Item.C + 0.5f, item.Item.R + 0.5f) + aside[item.Index]) * Land.CellSize / 1000);
    }

    private static Vector2 Way(Cell from, Cell to) => new(to.C - from.C, to.R - from.R);

    // The nearest allowed place.
    private static Vector2 Within(Vector2 aside, int taken)
    {
        for (var side = 0; side < Sides.Length; side++)
        {
            if (Is(taken, side))
            {
                var way = Vector2.Normalize(new(Sides[side].C, Sides[side].R));
                aside -= way * Math.Max(0, Vector2.Dot(aside, way) - (side < 4 ? 0 : AtCorner));
            }
        }
        return aside.Length() is var far && far > Farthest ? aside * (Farthest / far) : aside;
    }

    /// <param name="Next">The sides where the road goes on, one bit for each of <see cref="Sides"/>.</param>
    /// <param name="Taken">The sides with something that the road must not touch.</param>
    /// <param name="IsFixed">An end, a crossing, a wide place or a place where something meets the road.</param>
    private readonly record struct Bend(byte Next, byte Taken, bool IsFixed);
}
