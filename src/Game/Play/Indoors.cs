using Godot;

namespace Terra.Game.Play;

/// <summary>
/// The ways through one building for the people who visit it: around the tables, through the gate and up the stairs. It
/// reads the triangles of the model once. The rules only know that a visitor is at the building.
/// </summary>
internal sealed class Indoors
{
    // Metres. A body is as wide as twice the radius, and it goes under an awning.
    private const float Cell = 0.2f;
    private const float Radius = 0.22f;
    private const float Height = 1.65f;
    private const float StepUp = 0.35f;
    private const float Ceiling = 3.6f;
    private const float Margin = 1.4f;

    // Around a person who stands there. A way through is as bad as one that is so many times longer.
    private const float Polite = 0.55f;
    private const float Detour = 8;

    private readonly List<(float Low, float High)>?[] _columns;
    private readonly float[] _floors;
    private readonly Vector2 _corner;
    private readonly Rect2 _site;
    private readonly int _wide;
    private readonly int _deep;
    private readonly (int X, int Z)[] _body;
    private Vector2[] _people = [];

    /// <param name="corners">The three corners of each triangle, on the site.</param>
    /// <param name="door">Where people come from.</param>
    public Indoors(Vector3[] corners, Vector3 door)
    {
        var box = corners.Aggregate(new Aabb(door, Vector3.Zero), (all, corner) => all.Expand(corner));
        _site = new(box.Position.X, box.Position.Z, box.Size.X, box.Size.Z);
        box = box.Grow(Margin);
        _corner = new(box.Position.X, box.Position.Z);
        (_wide, _deep) = ((int)(box.Size.X / Cell) + 1, (int)(box.Size.Z / Cell) + 1);
        _columns = new List<(float, float)>?[_wide * _deep];
        _floors = new float[_wide * _deep];
        var reach = Mathf.CeilToInt(Radius / Cell);
        _body = [.. Enumerable.Range(-reach, (2 * reach) + 1).SelectMany(x => Enumerable.Range(-reach, (2 * reach) + 1).Select(z => (x, z)))
            .Where(shift => new Vector2(shift.x, shift.z).Length() * Cell <= Radius)];
        for (var i = 0; i < corners.Length; i += 3)
        {
            Add(corners[i], corners[i + 1], corners[i + 2]);
        }
        Array.Fill(_floors, float.NaN);
        Flood(At(new(door.X, door.Z)));
    }

    /// <summary>The height of the floor at a place, over the site. It is 0 where nobody can walk.</summary>
    public float Floor(Vector2 place) => At(place) is var cell && float.IsNaN(_floors[cell]) ? 0 : _floors[cell];

    /// <summary>A body fits there, and it can come there from the door.</summary>
    public bool IsFree(Vector2 place) => !float.IsNaN(_floors[At(place)]);

    /// <summary>The corners of the shortest way, with the goal as the last one. With no way, it is only the goal.</summary>
    /// <param name="from">The start.</param>
    /// <param name="to">The goal.</param>
    /// <param name="people">The places where others stand. The way goes around them when there is room.</param>
    public List<Vector2> Route(Vector2 from, Vector2 to, IReadOnlyCollection<Vector2>? people = null)
    {
        var (start, goal) = (Nearest(from), Nearest(to));
        _people = [.. (people ?? []).Where(person => (person - from).Length() > Polite && (person - to).Length() > Polite)];
        if (start < 0 || goal < 0 || start == goal || IsStraight(from, to))
        {
            return [to];
        }
        var (before, cost) = (new Dictionary<int, int>(), new Dictionary<int, float> { [start] = 0 });
        var open = new PriorityQueue<int, float>();
        open.Enqueue(start, 0);
        while (open.TryDequeue(out var cell, out _) && cell != goal)
        {
            foreach (var (next, length) in Beside(cell))
            {
                var step = IsTaken(Middle(next)) ? length * Detour : length;
                if (IsStep(cell, next) && cost[cell] + step < cost.GetValueOrDefault(next, float.MaxValue))
                {
                    (cost[next], before[next]) = (cost[cell] + step, cell);
                    open.Enqueue(next, cost[next] + (Middle(next) - Middle(goal)).Length());
                }
            }
        }
        if (!before.ContainsKey(goal))
        {
            return [to];
        }
        List<Vector2> way = [to];
        for (var cell = goal; cell != start; cell = before[cell])
        {
            way.Add(Middle(cell));
        }
        way.Reverse();
        return Pull(from, way);
    }

    /// <summary>
    /// The next point of a way outside, from the door to a place. The way goes around the building and never through it.
    /// </summary>
    public Vector2 Outside(Vector2 from, Vector2 to)
    {
        if (_site.HasPoint(to) || !Crosses(from, to))
        {
            return to;
        }
        if (_site.HasPoint(from))
        {
            // Out over the nearest side first. The door is at one.
            var (left, back) = (from - _site.Position, _site.End - from);
            var least = Mathf.Min(Mathf.Min(left.X, left.Y), Mathf.Min(back.X, back.Y));
            return least == back.Y ? new(from.X, _site.End.Y + Radius) : least == left.Y ? new(from.X, _site.Position.Y - Radius)
                : least == left.X ? new(_site.Position.X - Radius, from.Y) : new(_site.End.X + Radius, from.Y);
        }
        var wide = _site.Grow(Radius);
        Vector2[] corners = [wide.Position, new(wide.End.X, wide.Position.Y), wide.End, new(wide.Position.X, wide.End.Y)];
        float Rest(int corner) => (Crosses(corners[corner], to)
            ? new[] { (corner + 1) % 4, (corner + 3) % 4 }.Min(next => (corners[next] - corners[corner]).Length() + (to - corners[next]).Length() + (Crosses(corners[next], to) ? 100 : 0))
            : (to - corners[corner]).Length()) + (corners[corner] - from).Length();
        // At a corner, the way goes on to the next one.
        var open = Enumerable.Range(0, 4).Where(corner => (corners[corner] - from).Length() > 0.05f && !Crosses(from, corners[corner])).ToList();
        return open.Count == 0 ? to : corners[open.MinBy(Rest)];
    }

    private bool Crosses(Vector2 from, Vector2 to)
    {
        var steps = Mathf.CeilToInt((to - from).Length() / 0.1f);
        return Enumerable.Range(0, steps + 1).Any(i => _site.HasPoint(from.Lerp(to, i / (float)Math.Max(1, steps))));
    }

    // Leaves out each corner that the body can pass on a straight line.
    private List<Vector2> Pull(Vector2 from, List<Vector2> way)
    {
        List<Vector2> pulled = [];
        for (var i = 0; i < way.Count; i++)
        {
            var last = i;
            for (var j = way.Count - 1; j > i; j--)
            {
                if (IsStraight(from, way[j]))
                {
                    last = j;
                    break;
                }
            }
            (from, i) = (way[last], last);
            pulled.Add(from);
        }
        return pulled;
    }

    private bool IsStraight(Vector2 from, Vector2 to)
    {
        var steps = Mathf.CeilToInt((to - from).Length() / (Cell / 8));
        var last = At(from);
        for (var i = 0; i <= steps; i++)
        {
            var cell = At(from.Lerp(to, i / (float)Math.Max(1, steps)));
            if (float.IsNaN(_floors[cell]) || !IsStep(last, cell) || IsTaken(Middle(cell)))
            {
                return false;
            }
            last = cell;
        }
        return true;
    }

    private bool IsTaken(Vector2 place) => _people.Any(person => (person - place).Length() < Polite);

    private bool IsStep(int from, int to) => Math.Abs(_floors[from] - _floors[to]) <= StepUp;

    // A marker can lie a little inside of the air that a body needs, for example before a table.
    private int Nearest(Vector2 place)
    {
        var cell = At(place);
        if (!float.IsNaN(_floors[cell]))
        {
            return cell;
        }
        var (best, nearest) = (-1, 0.8f);
        for (var i = 0; i < _floors.Length; i++)
        {
            if (!float.IsNaN(_floors[i]) && (Middle(i) - place).Length() is var apart && apart < nearest)
            {
                (best, nearest) = (i, apart);
            }
        }
        return best;
    }

    private int At(Vector2 place)
    {
        var at = (place - _corner) / Cell;
        return (Math.Clamp((int)at.X, 0, _wide - 1) * _deep) + Math.Clamp((int)at.Y, 0, _deep - 1);
    }

    private Vector2 Middle(int cell) => _corner + (new Vector2((cell / _deep) + 0.5f, (cell % _deep) + 0.5f) * Cell);

    private IEnumerable<(int Cell, float Step)> Beside(int cell)
    {
        var (x, z) = (cell / _deep, cell % _deep);
        for (var i = 0; i < 9; i++)
        {
            var (nx, nz) = (x + (i / 3) - 1, z + (i % 3) - 1);
            var next = (nx * _deep) + nz;
            // A step aslant needs the two places beside it too, else a shoulder goes through a corner.
            if (i != 4 && nx >= 0 && nz >= 0 && nx < _wide && nz < _deep && !float.IsNaN(_floors[next])
                && !float.IsNaN(_floors[(nx * _deep) + z]) && !float.IsNaN(_floors[(x * _deep) + nz]))
            {
                yield return (next, i % 2 == 0 ? Cell * 1.414f : Cell);
            }
        }
    }

    // From the door over all that a person can step on. Each place keeps the first floor that somebody comes to.
    private void Flood(int door)
    {
        var open = new Queue<int>();
        _floors[door] = Under(door, 0);
        open.Enqueue(door);
        while (open.TryDequeue(out var cell))
        {
            var (x, z) = (cell / _deep, cell % _deep);
            foreach (var (nx, nz) in (ReadOnlySpan<(int, int)>)[(x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1)])
            {
                var next = (nx * _deep) + nz;
                if (nx < 0 || nz < 0 || nx >= _wide || nz >= _deep || !float.IsNaN(_floors[next]))
                {
                    continue;
                }
                var floor = Under(next, _floors[cell]);
                if (_floors[cell] - floor <= StepUp && HasRoom(nx, nz, floor))
                {
                    _floors[next] = floor;
                    open.Enqueue(next);
                }
            }
        }
    }

    private float Under(int cell, float from) =>
        _columns[cell] is { } column ? column.Where(item => item.High <= from + StepUp).Select(item => item.High).Append(0).Max() : 0;

    private bool HasRoom(int x, int z, float floor)
    {
        foreach (var (dx, dz) in _body)
        {
            var (nx, nz) = (x + dx, z + dz);
            if (nx >= 0 && nz >= 0 && nx < _wide && nz < _deep && _columns[(nx * _deep) + nz] is { } column
                && column.Any(item => item.High > floor + StepUp + 0.05f && item.Low < floor + Height))
            {
                return false;
            }
        }
        return true;
    }

    // Small pieces of the triangle, each one in the column below it. A piece is smaller than a column, so none has a hole.
    private void Add(Vector3 a, Vector3 b, Vector3 c)
    {
        if (Mathf.Min(a.Y, Mathf.Min(b.Y, c.Y)) > Ceiling)
        {
            return;
        }
        static float Flat(Vector3 side) => new Vector2(side.X, side.Z).Length();
        var longest = Mathf.Max(Flat(b - a), Mathf.Max(Flat(c - b), Flat(a - c)));
        if (longest > Cell * 0.9f)
        {
            // The longest side in two halves.
            var (p, q, r) = longest == Flat(b - a) ? (a, b, c) : longest == Flat(c - b) ? (b, c, a) : (c, a, b);
            var middle = (p + q) / 2;
            Add(p, middle, r);
            Add(middle, q, r);
            return;
        }
        var (low, high) = (Mathf.Min(a.Y, Mathf.Min(b.Y, c.Y)), Mathf.Max(a.Y, Mathf.Max(b.Y, c.Y)));
        foreach (var cell in (ReadOnlySpan<int>)[At(new(a.X, a.Z)), At(new(b.X, b.Z)), At(new(c.X, c.Z)), At(new((a.X + b.X + c.X) / 3, (a.Z + b.Z + c.Z) / 3))])
        {
            var column = _columns[cell] ??= [];
            if (column.Count == 0 || column[^1] != (low, high))
            {
                column.Add((low, high));
            }
        }
    }
}
