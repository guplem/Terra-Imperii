using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>Finds a short way over the land, around the houses and the trees.</summary>
public static class PetWay
{
    private const float Cell = 0.5f;
    private const int MostCells = 6_000;

    private static readonly (int X, int Z)[] Sides = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    /// <summary>The corners of the way, with the goal as the last one, or null when there is none.</summary>
    /// <param name="from">The start. It can be at a place that is not free.</param>
    /// <param name="to">The goal.</param>
    /// <param name="isFree">A pet can be at this place.</param>
    public static List<Vector2>? Find(Vector2 from, Vector2 to, Func<Vector2, bool> isFree)
    {
        if (IsStraight(from, to, isFree))
        {
            return [to];
        }
        var (start, goal) = (CellOf(from), CellOf(to));
        if (!Sides.Any(side => isFree(Middle((goal.X + side.X, goal.Z + side.Z)))))
        {
            // In the middle of a field or a house. The search would go over all the land before it knows that.
            return null;
        }
        var (before, cost) = (new Dictionary<(int, int), (int, int)>(), new Dictionary<(int, int), float> { [start] = 0 });
        var open = new PriorityQueue<(int X, int Z), float>();
        open.Enqueue(start, 0);
        while (open.TryDequeue(out var cell, out _) && cell != goal)
        {
            if (cost.Count > MostCells)
            {
                return null;
            }
            foreach (var (x, z) in Sides)
            {
                var next = (cell.X + x, cell.Z + z);
                var far = cost[cell] + (x != 0 && z != 0 ? 1.414f : 1);
                if (far < cost.GetValueOrDefault(next, float.MaxValue) && (next == goal || isFree(Middle(next))))
                {
                    (cost[next], before[next]) = (far, cell);
                    open.Enqueue(next, far + Vector2.Distance(new(next.Item1, next.Item2), new(goal.Item1, goal.Item2)));
                }
            }
        }
        if (!before.TryGetValue(goal, out var last))
        {
            return null;
        }
        List<Vector2> way = [to];
        for (var cell = last; cell != start; cell = before[cell])
        {
            way.Add(Middle(cell));
        }
        way.Reverse();
        return Pull(from, way, isFree);
    }

    /// <summary>Nothing is on the line between two places.</summary>
    public static bool IsStraight(Vector2 from, Vector2 to, Func<Vector2, bool> isFree)
    {
        var far = Vector2.Distance(from, to);
        for (var at = Cell / 2; at < far; at += Cell / 2)
        {
            if (!isFree(Vector2.Lerp(from, to, at / far)))
            {
                return false;
            }
        }
        return true;
    }

    // Leaves out each corner that a straight line can pass.
    private static List<Vector2> Pull(Vector2 from, List<Vector2> way, Func<Vector2, bool> isFree)
    {
        List<Vector2> pulled = [];
        for (var i = 0; i < way.Count; i++)
        {
            var next = i;
            for (var j = Math.Min(way.Count - 1, i + 60); j > i; j--)
            {
                if (IsStraight(from, way[j], isFree))
                {
                    next = j;
                    break;
                }
            }
            (from, i) = (way[next], next);
            pulled.Add(from);
        }
        return pulled;
    }

    private static (int X, int Z) CellOf(Vector2 at) => ((int)MathF.Floor(at.X / Cell), (int)MathF.Floor(at.Y / Cell));

    private static Vector2 Middle((int X, int Z) cell) => new((cell.X + 0.5f) * Cell, (cell.Z + 0.5f) * Cell);
}
