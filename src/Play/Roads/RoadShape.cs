using System.Numerics;
using Terra.Sim.Terrain;

namespace Terra.Play.Roads;

/// <summary>
/// Where the player sees each cell of the roads. The rules build a road from cell to cell, so a road at an angle is a
/// stair. Here each road is pulled tight like a string between its fixed cells, and the stair becomes a straight line. Only the
/// picture uses it: the people still walk from cell to cell, and the line is never so far away that they leave the stones.
/// </summary>
public sealed class RoadShape
{
    /// <summary>
    /// The farthest way of a cell from its place, in cells. A road between 15 and 75 degrees needs nearly all of it, and with
    /// less it has waves. It is a little less than half of the width, so who walks over the middle of a cell is on the stones.
    /// </summary>
    public const float Farthest = 0.6f;

    // So far from a crossing, the cells say where its roads go.
    private const int Arm = 5;

    // Two roads at a crossing are one road when they turn less than 30 degrees.
    private const float Straight = -0.87f;

    // A road between two fixed cells moves as one thing. A change goes on over so many fixed cells: to the crossings near it,
    // and to the roads that they move.
    private const int Hears = Arm + 2;

    // A house at a corner may lose this much of the ground beside it, in cells.
    private const float AtCorner = 0.25f;

    // The first four share a side with the cell, and the others a corner.
    private static readonly (int C, int R)[] Sides = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    private readonly Dictionary<Cell, Bend> _bends;
    private readonly Dictionary<Cell, Vector2> _at;
    private readonly HashSet<Cell> _broad;

    private RoadShape(Dictionary<Cell, Bend> bends, Dictionary<Cell, Vector2> at) =>
        (_bends, _at, _broad) = (bends, at, [.. bends.Where(item => item.Value.Squares > 1).SelectMany(item => Squares(item.Key).Where(square => square.All(bends.ContainsKey))).SelectMany(square => square)]);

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

    /// <summary>The cell belongs to a place where two or more roads lie side by side. One branch of a road does not count.</summary>
    public bool IsBroad(Cell cell) => _broad.Contains(cell);

    /// <summary>Something meets the road here, such as a door or a bridge.</summary>
    public bool IsHeld(Cell cell) => _bends[cell].IsHeld;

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
        var squares = 0;
        for (var side = 0; side < 4; side++)
        {
            // The corner 4 + i lies between the sides i and i + 1.
            var (one, two, corner) = (Is(near, side), Is(near, (side + 1) % 4), Is(near, 4 + side));
            next |= one ? 1 << side : 0;
            next |= corner && !one && !two ? 1 << (4 + side) : 0;
            squares += one && two && corner ? 1 : 0;
        }
        var (ways, isHeld) = (BitOperations.PopCount((uint)next), isFixed(cell));
        return new((byte)next, (byte)taken, (byte)squares, squares > 0 || ways != 2 || isHeld, isHeld, !isHeld && ways > 1 && squares + ways > 2);
    }

    // The four squares of four cells around a cell.
    private static IEnumerable<Cell[]> Squares(Cell cell) =>
        Enumerable.Range(0, 4).Select(side => (Cell[])[cell, Beside(cell, side), Beside(cell, 4 + side), Beside(cell, (side + 1) % 4)]);

    private static bool Is(int sides, int side) => (sides & (1 << side)) != 0;

    // Each cell that a change can move.
    private static HashSet<Cell> Near(IReadOnlyCollection<Cell> from, Dictionary<Cell, Bend> bends)
    {
        var found = from.ToHashSet();
        List<Cell> edge = [.. from];
        for (var turn = 0; turn <= Hears && edge.Count > 0; turn++)
        {
            List<Cell> held = [];
            var open = new Stack<Cell>(edge);
            while (open.TryPop(out var cell))
            {
                foreach (var next in NextOf(cell, bends[cell]).Where(found.Add))
                {
                    if (bends[next].IsFixed)
                    {
                        held.Add(next);
                    }
                    else
                    {
                        open.Push(next);
                    }
                }
            }
            edge = held;
        }
        return found;
    }

    private static Dictionary<Cell, Vector2> Relax(HashSet<Cell> cells, Dictionary<Cell, Bend> bends)
    {
        var at = cells.ToDictionary(cell => cell, Middle);
        var runs = Runs(cells, bends).ToList();
        void Pull()
        {
            foreach (var (run, isRing) in runs)
            {
                var tight = RoadRun.Tighten([.. run.Select(Middle)], at[run[0]], at[run[^1]], isRing, (i, aside) => Within(aside, bends[run[i]].Taken));
                for (var i = isRing ? 0 : 1; i < run.Count - (isRing ? 0 : 1); i++)
                {
                    at[run[i]] = tight[i];
                }
            }
        }

        Pull();
        // The roads are straight now, so they say where a crossing between them lies. Then the rest follows it.
        var crossings = cells.Where(cell => bends[cell].CanCross).Select(cell => (cell, Middle(cell) + Within(Across(cell, at, bends), bends[cell].Taken))).ToList();
        foreach (var (cell, place) in crossings)
        {
            at[cell] = place;
        }
        Pull();
        return at.ToDictionary(item => item.Key, item => item.Value * Land.CellSize / 1000);
    }

    // The roads from one fixed cell to the next one, and the rings with no fixed cell. Each one begins at its smaller end, so
    // a part of the city gives exactly the same places as all of it.
    private static IEnumerable<(List<Cell> Run, bool IsRing)> Runs(HashSet<Cell> cells, Dictionary<Cell, Bend> bends)
    {
        HashSet<Cell> done = [];
        List<Cell> Walk(Cell from, Cell to)
        {
            List<Cell> run = [from];
            while (true)
            {
                run.Add(to);
                // The edge of this part is no end of a road, but no cell that counts is near it.
                if (bends[to].IsFixed || !cells.Contains(to) || to == run[0])
                {
                    return run;
                }
                done.Add(to);
                to = NextOf(to, bends[to]).First(next => next != run[^2]);
            }
        }
        foreach (var start in cells.Where(cell => bends[cell].IsFixed))
        {
            foreach (var next in NextOf(start, bends[start]).Where(next => cells.Contains(next) && !bends[next].IsFixed && !done.Contains(next)).ToList())
            {
                if (done.Contains(next))
                {
                    continue;
                }
                var run = Walk(start, next);
                if (cells.Contains(run[^1]))
                {
                    if (Compare(run[^1], run[0]) < 0 || (run[^1] == run[0] && Compare(run[^2], run[1]) < 0))
                    {
                        run.Reverse();
                    }
                    yield return (run, false);
                }
            }
        }
        foreach (var cell in cells.Where(cell => !bends[cell].IsFixed).OrderBy(cell => cell.C).ThenBy(cell => cell.R))
        {
            if (!done.Contains(cell))
            {
                var run = Walk(cell, NextOf(cell, bends[cell]).First());
                if (run[^1] == cell)
                {
                    done.Add(cell);
                    run.RemoveAt(run.Count - 1);
                    yield return (run, true);
                }
            }
        }
    }

    private static int Compare(Cell one, Cell two) => one.C != two.C ? one.C.CompareTo(two.C) : one.R.CompareTo(two.R);

    private static Vector2 Middle(Cell cell) => new(cell.C + 0.5f, cell.R + 0.5f);

    // The way from a crossing to the road that goes through it. In a wide place there are many, and the nearest one counts.
    private static Vector2 Across(Cell cell, Dictionary<Cell, Vector2> known, Dictionary<Cell, Bend> bends)
    {
        var middle = Middle(cell);
        HashSet<Cell> found = [cell];
        List<Cell> edge = [cell];
        List<Vector2> ends = [];
        for (var step = 0; step < Arm; step++)
        {
            edge = [.. edge.SelectMany(at => NextOf(at, bends[at])).Where(known.ContainsKey).Where(found.Add)];
            // A short road ends before, and its last cells count too.
            ends.AddRange(step < Arm - 2 ? [] : edge.Select(at => known[at]));
        }
        Vector2? best = null;
        for (var i = 0; i < ends.Count; i++)
        {
            for (var j = i + 1; j < ends.Count; j++)
            {
                if (Vector2.Dot(Vector2.Normalize(ends[i] - middle), Vector2.Normalize(ends[j] - middle)) < Straight)
                {
                    var along = Vector2.Normalize(ends[j] - ends[i]);
                    var apart = ends[i] - middle;
                    var way = apart - (along * Vector2.Dot(apart, along));
                    best = best is { } other && other.Length() <= way.Length() ? best : way;
                }
            }
        }
        return best ?? Vector2.Zero;
    }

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
    /// <param name="Squares">How many squares of four cells with a road it belongs to.</param>
    /// <param name="IsFixed">An end, a crossing, a wide place or a place where something meets the road. Its neighbors do not pull it.</param>
    /// <param name="IsHeld">Something meets the road here.</param>
    /// <param name="CanCross">A crossing or a wide place. It goes to the line of a road that goes through it.</param>
    private readonly record struct Bend(byte Next, byte Taken, byte Squares, bool IsFixed, bool IsHeld, bool CanCross);
}
