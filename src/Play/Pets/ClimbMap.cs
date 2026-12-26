using System.Numerics;

namespace Terra.Play.Pets;

/// <summary>A flat place on a wall or a roof where a cat can lie, and the way up to it.</summary>
/// <param name="Start">The place on the ground where the way begins.</param>
/// <param name="Up">The way from there. The last point is the place itself.</param>
/// <param name="Side">The way along the wall, 1 long. The cat lies along it.</param>
/// <param name="Building">The number of the building, or 0 for a place on a model.</param>
public sealed record Perch(Spot Start, IReadOnlyList<Spot> Up, Vector2 Side, int Building = 0)
{
    public Spot Top => Up[^1];
}

/// <summary>
/// The walls and roofs of one building that a cat reaches. It sees the building from above: each small square has the
/// height of its highest thing. The cat walks from square to square, and it jumps on a thing that is not too high.
/// </summary>
public sealed class ClimbMap
{
    // All in metres.
    private const float Cell = 0.2f;
    private const float Margin = 1;
    private const float Walks = 0.28f;
    private const float JumpsUp = 2.07f; // a strong cat reaches this from the earth of a yard, without a step between
    private const int JumpsFar = 5; // squares
    private const float FromWall = 0.38f; // from the middle of a cat to the end of its tail, with some air
    private const float MostEdge = 0.45f; // from the feet to the edge that it jumps over
    private const float Flat = 0.07f;
    private const float LeastHigh = 0.7f;
    private const float Apart = 1.6f;
    private const float JumpCost = 3;

    // The body of a cat that lies, with its feet, and the air beside it.
    private const float Fine = 0.05f;
    private const float HalfLong = 0.26f;
    private const float HalfWide = 0.055f;
    private const float Beside = 0.13f;
    private const float Level = 0.035f;

    private readonly int _wide;
    private readonly int _deep;
    private readonly HeightMap _tops;
    private readonly HeightMap _fine;
    private readonly bool[] _closed;
    private readonly int[] _before;

    // Where the cat stands in each square, or null on the ground and where no foot has a place.
    private readonly Vector3?[] _feet;

    /// <param name="corners">The three corners of each triangle of the walls, around the middle of the site.</param>
    /// <param name="cover">The same for the parts that go away when the player looks inside. No cat goes there.</param>
    public ClimbMap(IReadOnlyList<Vector3> corners, IReadOnlyList<Vector3> cover)
    {
        var (least, most) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var corner in corners)
        {
            (least, most) = (Vector2.Min(least, new(corner.X, corner.Z)), Vector2.Max(most, new(corner.X, corner.Z)));
        }
        (least, most) = (least - new Vector2(Margin), most + new Vector2(Margin));
        (_tops, _fine) = (new(least, most, Cell, corners), new(least, most, Fine, corners));
        var over = new HeightMap(least, most, Cell, cover);
        (_wide, _deep) = (_tops.Wide, _tops.Deep);
        (_closed, _before) = (new bool[_tops.Count], new int[_tops.Count]);
        for (var i = 0; i < over.Count; i++)
        {
            _closed[i] = over[i] > _tops[i] + 0.05f;
        }
        _feet = [.. Enumerable.Range(0, _tops.Count).Select(cell => _tops[cell] < 0.02f ? null : Foot(cell))];
        Array.Fill(_before, -1);
        Climb();
        Perches = [.. Find()];
    }

    /// <summary>The best places, the highest one first. They are not near each other.</summary>
    public IReadOnlyList<Perch> Perches { get; }

    /// <summary>The height of the highest thing at a place, or 0 on the ground.</summary>
    public float TopAt(Vector2 at) => _tops.At(at);

    /// <summary>The same with squares of 5 centimetres.</summary>
    public float FineTopAt(Vector2 at) => _fine.At(at);

    private bool IsRim(int cell) => cell / _deep is var x && cell % _deep is var z && (x == 0 || z == 0 || x == _wide - 1 || z == _deep - 1);

    // The shortest way from the free ground around the building to each square.
    private void Climb()
    {
        var cost = new float[_tops.Count];
        Array.Fill(cost, float.MaxValue);
        var open = new PriorityQueue<int, float>();
        for (var i = 0; i < _tops.Count; i++)
        {
            if (IsRim(i))
            {
                (cost[i], _before[i]) = (0, i);
                open.Enqueue(i, 0);
            }
        }
        while (open.TryDequeue(out var cell, out var reached))
        {
            if (reached > cost[cell])
            {
                continue;
            }
            foreach (var (next, far, jumps) in Next(cell))
            {
                var total = reached + far + (jumps ? JumpCost : 0);
                if (total < cost[next])
                {
                    (cost[next], _before[next]) = (total, cell);
                    open.Enqueue(next, total);
                }
            }
        }
    }

    private IEnumerable<(int Cell, float Far, bool Jumps)> Next(int cell)
    {
        var (x, z) = (cell / _deep, cell % _deep);
        for (var dx = -JumpsFar; dx <= JumpsFar; dx++)
        {
            for (var dz = -JumpsFar; dz <= JumpsFar; dz++)
            {
                var (nx, nz) = (x + dx, z + dz);
                if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= _wide || nz >= _deep)
                {
                    continue;
                }
                var next = (nx * _deep) + nz;
                var (up, far) = (_tops[next] - _tops[cell], MathF.Sqrt((dx * dx) + (dz * dz)));
                if (_closed[next] || (_tops[next] >= 0.02f && _feet[next] is null))
                {
                    continue;
                }
                if (Math.Max(Math.Abs(dx), Math.Abs(dz)) == 1 && Math.Abs(up) <= Walks && IsNear(cell, (nx * _deep) + z) && IsNear(cell, (x * _deep) + nz))
                {
                    yield return (next, far * Cell, false);
                }
                else if (up is > Walks and <= JumpsUp && far is >= 2 and <= JumpsFar && Stands(next) && Stands(cell) && IsFreeOver(x, z, nx, nz) && HasAir(cell, next))
                {
                    yield return (next, far * Cell, true);
                }
            }
        }
    }

    // A step aslant needs the two squares beside it too, else it goes over a hole.
    private bool IsNear(int cell, int beside) => !_closed[beside] && Math.Abs(_tops[beside] - _tops[cell]) <= Walks;

    // A cat needs a flat place for its four feet, at least along one side.
    private bool Stands(int cell) => _tops[cell] < 0.02f || (_feet[cell] is not null && (Runs(cell / _deep, cell % _deep, 1, 0) >= 3 || Runs(cell / _deep, cell % _deep, 0, 1) >= 3));

    // How many squares in a line have the same height.
    private int Runs(int x, int z, int dx, int dz)
    {
        var (high, count) = (_tops[(x * _deep) + z], 1);
        for (var side = -1; side <= 1; side += 2)
        {
            for (var i = 1; i <= 4; i++)
            {
                var (nx, nz) = (x + (dx * i * side), z + (dz * i * side));
                if (nx < 0 || nz < 0 || nx >= _wide || nz >= _deep || _closed[(nx * _deep) + nz] || Math.Abs(_tops[(nx * _deep) + nz] - high) > Flat)
                {
                    break;
                }
                count++;
            }
        }
        return count;
    }

    // Nothing between the two places is higher than the arc.
    private bool IsFreeOver(int x, int z, int nx, int nz)
    {
        var most = Math.Max(_tops[(x * _deep) + z], _tops[(nx * _deep) + nz]) + 0.05f;
        for (var i = 1; i < JumpsFar; i++)
        {
            var share = i / (float)JumpsFar;
            var cell = ((int)MathF.Round(float.Lerp(x, nx, share)) * _deep) + (int)MathF.Round(float.Lerp(z, nz, share));
            if (_tops[cell] > most || _closed[cell])
            {
                return false;
            }
        }
        return true;
    }

    // At the lower end, the tail or the nose does not reach into the thing where the cat jumps to or from. At the upper
    // end, the edge is near and nothing higher stands behind the cat.
    private bool HasAir(int low, int high)
    {
        var (from, to) = (SpotOf(low).Flat, SpotOf(high).Flat);
        var way = Vector2.Normalize(to - from);
        for (var far = Fine; far < Math.Max(FromWall, Vector2.Distance(from, to) - MostEdge); far += Fine)
        {
            if (_fine.At(from + (way * far)) > _tops[low] + 0.1f || (far < FromWall - 0.07f && _fine.At(to + (way * far)) > _tops[high] + 0.1f))
            {
                return false;
            }
        }
        return true;
    }

    private IEnumerable<Perch> Find()
    {
        List<Vector2> chosen = [];
        foreach (var cell in Enumerable.Range(0, _tops.Count).Where(cell => _tops[cell] >= LeastHigh && _before[cell] >= 0 && !_closed[cell])
            .OrderByDescending(cell => MathF.Round(_tops[cell])).ThenByDescending(cell => Runs(cell / _deep, cell % _deep, 1, 0) + Runs(cell / _deep, cell % _deep, 0, 1)))
        {
            if (chosen.Count >= 8 || chosen.Any(other => Vector2.Distance(other, Middle(cell)) < Apart) || Bed(cell) is not var (bed, side))
            {
                continue;
            }
            chosen.Add(bed.Flat);
            var (start, way) = WayTo(cell);
            way[^1] = bed with { Jump = way[^1].Jump };
            yield return new(start, way, side);
        }
    }

    // The place in this square, or just beside it, where the whole body lies on the thing and touches nothing higher.
    private (Spot Spot, Vector2 Side)? Bed(int cell)
    {
        foreach (var at in Around(cell))
        {
            foreach (var side in (ReadOnlySpan<Vector2>)[Vector2.UnitX, Vector2.UnitY])
            {
                if (Lies(at, side, _tops[cell]))
                {
                    return (new(new(at.X, _fine.At(at), at.Y), true), side);
                }
            }
        }
        return null;
    }

    private bool Lies(Vector2 at, Vector2 side, float tall)
    {
        var (high, across) = (_fine.At(at), new Vector2(side.Y, side.X));
        if (high < LeastHigh || Math.Abs(high - tall) > Walks / 2)
        {
            return false;
        }
        for (var x = -HalfLong; x <= HalfLong + 0.01f; x += Fine)
        {
            for (var z = -Beside; z <= Beside + 0.01f; z += Fine)
            {
                var up = _fine.At(at + (side * x) + (across * z)) - high;
                if (up > Level || (up < -Level && Math.Abs(z) <= HalfWide))
                {
                    return false;
                }
            }
        }
        return true;
    }

    // The middle of the square first, and then the places around it.
    private IEnumerable<Vector2> Around(int cell)
    {
        var steps = Enumerable.Range(-2, 5).SelectMany(x => Enumerable.Range(-2, 5).Select(z => new Vector2(x, z) * Fine));
        return steps.OrderBy(step => step.LengthSquared()).Select(step => Middle(cell) + step);
    }

    // The place in this square, or just beside it, that has the most ground for the feet, or null when they would hang in the air.
    private Vector3? Foot(int cell)
    {
        int Holds(Vector2 at)
        {
            if (Math.Abs(_fine.At(at) - _tops[cell]) > Walks / 2)
            {
                return 0;
            }
            var count = 0;
            for (var x = -1; x <= 1; x++)
            {
                for (var z = -1; z <= 1; z++)
                {
                    count += Math.Abs(_fine.At(at + (new Vector2(x, z) * Fine)) - _tops[cell]) < Walks / 2 ? 1 : 0;
                }
            }
            return count;
        }
        var (best, most) = (default(Vector2), 5);
        foreach (var at in Around(cell))
        {
            if (Holds(at) is var count && count > most)
            {
                (best, most) = (at, count);
            }
        }
        return most == 5 ? null : new(best.X, _fine.At(best), best.Y);
    }

    private (Spot Start, List<Spot> Way) WayTo(int goal)
    {
        List<int> cells = [goal];
        while (_before[cells[^1]] != cells[^1])
        {
            cells.Add(_before[cells[^1]]);
        }
        cells.Reverse();
        List<Spot> way = [];
        for (var i = 1; i < cells.Count; i++)
        {
            if (IsJump(cells[i - 1], cells[i]))
            {
                way.Add(SpotOf(cells[i]) with { Jump = true });
                continue;
            }

            // The last square of a straight line of steps with one slope.
            var last = i;
            for (var j = i; j < cells.Count && !IsJump(cells[j - 1], cells[j]); j++)
            {
                last = IsLine(cells, i - 1, j) ? j : last;
            }
            way.Add(SpotOf(cells[last]));
            i = last;
        }
        return (SpotOf(cells[0]), way);
    }

    private bool IsJump(int from, int to) =>
        Math.Max(Math.Abs((from / _deep) - (to / _deep)), Math.Abs((from % _deep) - (to % _deep))) > 1 || Math.Abs(_tops[from] - _tops[to]) > Walks;

    // The straight line between two squares lies on the surface, so the cat does not go through a step or over a hole.
    private bool IsLine(List<int> cells, int from, int to)
    {
        var (a, b) = (Middle(cells[from]), Middle(cells[to]));
        var (low, high) = (_tops[cells[from]], _tops[cells[to]]);
        var steps = Math.Max(1, (int)(Vector2.Distance(a, b) / (Cell / 2)));
        for (var i = 0; i <= steps; i++)
        {
            var share = i / (float)steps;
            var place = Vector2.Lerp(a, b, share);
            var cell = _tops.CellAt(place);
            if (_closed[cell] || Math.Abs(_tops[cell] - float.Lerp(low, high, share)) > 0.12f)
            {
                return false;
            }
        }
        return true;
    }

    private Spot SpotOf(int cell) => _feet[cell] is { } foot ? new(foot, true) : new(new(Middle(cell).X, _tops[cell], Middle(cell).Y));

    private Vector2 Middle(int cell) => _tops.Middle(cell);
}
