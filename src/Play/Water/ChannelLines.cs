using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Play.Water;

/// <summary>One short straight piece of the middle line of a ditch.</summary>
/// <param name="From">The first point.</param>
/// <param name="To">The last point.</param>
/// <param name="HasWater">Water flows here.</param>
/// <param name="Since">When people were ready at the first point, and when its water came.</param>
/// <param name="Then">The same at the last point.</param>
/// <param name="Walls">People still dig behind the first point or the last one, so the ditch ends there with a wall.</param>
internal readonly record struct ChannelLine(
    ChannelNode From, ChannelNode To, bool HasWater, ChannelTimes Since, ChannelTimes Then, (bool AtFrom, bool AtTo) Walls)
{
    // A place behind the wall counts as this many times farther away.
    private const double Steep = 4;

    /// <summary>The ditch at a place. Its side counts in widths of the ditch, so that a wide part has the same form.</summary>
    public ChannelPoint At(double x, double z)
    {
        var (dx, dz) = (To.X - From.X, To.Z - From.Z);
        var length = Math.Sqrt((dx * dx) + (dz * dz));
        var along = length == 0 ? 0 : (((x - From.X) * dx) + ((z - From.Z) * dz)) / (length * length);
        var share = Math.Clamp(along, 0, 1);
        var here = From.Toward(To, share);
        var behind = (along < 0 && Walls.AtFrom) || (along > 1 && Walls.AtTo) ? Math.Abs(along - share) * length * Steep : 0;
        var side = Math.Sqrt(Math.Pow(x - here.X, 2) + Math.Pow(z - here.Z, 2) + (behind * behind)) / here.Wide;
        var way = length == 0 ? 0 : Math.Sign(To.Order - From.Order) / length;
        return new(side, here.Level, HasWater, dx * way, dz * way, here.Deep, Mix(Since.Dug, Then.Dug), Mix(Since.Wet, Then.Wet), here.Own);

        double Mix(double from, double to) => from + ((to - from) * share);
    }
}

/// <summary>What the ditch is like at one point of its middle line.</summary>
internal readonly record struct ChannelNode(double X, double Z, double Level, double Order, double Wide, double Deep, double Own)
{
    public ChannelNode Toward(ChannelNode other, double share)
    {
        double Mix(double from, double to) => from + ((to - from) * share);
        return new(
            Mix(X, other.X), Mix(Z, other.Z), Mix(Level, other.Level), Mix(Order, other.Order),
            Mix(Wide, other.Wide), Mix(Deep, other.Deep), Mix(Own, other.Own));
    }
}

/// <summary>One cell of a ditch.</summary>
/// <param name="Ways">Where the ready ditch goes on.</param>
/// <param name="Level">The height of the water in metres.</param>
/// <param name="HasWater">Water flows here.</param>
/// <param name="Order">The number of cells from the river. A cell of the river has a negative one.</param>
internal readonly record struct ChannelPart(Ways Ways, double Level, bool HasWater, int Order);

/// <summary>
/// Makes one soft line from the cells of a canal. The points of the line are the middles of the borders between two cells.
/// Each one goes towards its neighbors, then to the side in slow waves, and the pieces between them are curves.
/// </summary>
internal sealed class ChannelLines
{
    private const double Size = Land.CellSize / 1000.0;

    // The line stays this near to the middles of the borders, so that the ditch stays in its cells. A house or a bridge
    // leaves it less room.
    private const double Most = 0.45;
    private const double MostBesideHouse = 0.12;
    private const int Softer = 8;

    // Each half of a curve has this many straight pieces.
    private const int Pieces = 3;

    // The width at the river, and how many points of the line it needs to become a usual one.
    private const double MouthWide = 1.75;
    private const int MouthLength = 5;

    // The width and the depth of the last points, from the end.
    private static readonly double[] EndWide = [0.42, 0.72, 0.92];
    private static readonly double[] EndDeep = [0.40, 0.72, 0.94];
    private const double EndReach = 0.8;
    private const double EndRise = 0.1;

    private readonly IReadOnlyDictionary<Cell, ChannelPart> _parts;
    private readonly ChannelPlan _plan;
    private readonly Dictionary<(int X, int Z), List<(int X, int Z)>> _next = [];
    private readonly List<(Cell Cell, (int X, int Z) From, (int X, int Z) To)> _links = [];
    private readonly Dictionary<(int X, int Z), ChannelNode> _nodes = [];
    private readonly List<ChannelEnd> _ends = [];

    /// <param name="parts">The ready cells, and those of the river where they open.</param>
    /// <param name="plan">What else the line must know.</param>
    /// <param name="hasEnds">A canal gets thin at its end. The picture of a button shows only a piece, which has none.</param>
    public ChannelLines(IReadOnlyDictionary<Cell, ChannelPart> parts, ChannelPlan plan, bool hasEnds)
    {
        (_parts, _plan) = (parts, plan);
        foreach (var cell in parts.Keys.Concat(plan.Planned.Where(cell => !parts.ContainsKey(cell))))
        {
            Link(cell);
        }
        var places = Soften();
        var toRiver = StepsFrom(_next.Keys.Where(IsInRiver));
        var toOpen = StepsFrom(_next.Keys.Where(point => IsInRiver(point) && _next[point].Count == 1));
        var toShore = StepsFrom(_next.Keys.Where(point => CellsAt(point) is var (one, other) && IsRiver(one) != IsRiver(other)));
        var toEnd = StepsFrom(hasEnds ? _next.Keys.Where(IsEnd) : []);
        foreach (var point in _next.Keys)
        {
            _nodes[point] = Node(point, places[point], toRiver.GetValueOrDefault(point, 99), toEnd.GetValueOrDefault(point, 99)) with
            {
                Own = IsInRiver(point) && toOpen.TryGetValue(point, out var open) ? open / (double)Math.Max(1, open + toShore.GetValueOrDefault(point)) : 1,
            };
        }
        LevelPlanned();
        foreach (var point in toEnd.Where(item => item.Value == 0).Select(item => item.Key))
        {
            Finish(point);
        }
    }

    public IReadOnlyList<ChannelEnd> Ends => _ends;

    /// <summary>The pieces of all ready cells.</summary>
    public IEnumerable<ChannelLine> Lines()
    {
        foreach (var (cell, from, to) in _links)
        {
            if (!_parts.TryGetValue(cell, out var part))
            {
                continue;
            }
            var middle = _nodes[from].Toward(_nodes[to], 0.5);
            var last = Top(from);
            var (since, then) = (TimesAt(cell, from), TimesAt(cell, to));
            var (isWallAtFrom, isWallAtTo) = (IsWall(from), IsWall(to));
            for (var i = 1; i <= Pieces * 2; i++)
            {
                var share = i <= Pieces ? i / (double)Pieces : 2 - (i / (double)Pieces);
                var next = Curve(i <= Pieces ? from : to, middle, share);
                yield return new(
                    last, next, part.HasWater, Between(since, then, (i - 1) / (Pieces * 2.0)), Between(since, then, i / (Pieces * 2.0)),
                    (isWallAtFrom && i == 1, isWallAtTo && i == Pieces * 2));
                last = next;
            }
        }
    }

    private static ChannelTimes Between(ChannelTimes from, ChannelTimes to, double share) =>
        new(from.Dug + ((to.Dug - from.Dug) * share), from.Wet + ((to.Wet - from.Wet) * share));

    // The moments of a ready cell at one of its points.
    private ChannelTimes TimesAt(Cell cell, (int X, int Z) point)
    {
        var (one, other) = CellsAt(point);
        var beside = one == cell ? other : one;
        return ChannelClock.Border(TimesOf(cell), TimesOf(_parts.ContainsKey(beside) ? beside : cell));
    }

    // The river was always there, but its mouth opens with the first cell of the canal.
    private ChannelTimes TimesOf(Cell cell)
    {
        while (IsRiver(cell))
        {
            var (ways, order) = (_parts[cell].Ways, _parts[cell].Order);
            cell = ChannelShape.Sides.Where(side => ways.HasFlag(side.Way)).Select(side => ChannelShape.Beside(cell, side))
                .First(next => _parts.TryGetValue(next, out var part) && part.Order > order);
        }
        return _plan.Since(cell);
    }

    // The border between a ready cell and one where people still dig.
    private bool IsWall((int X, int Z) point) => CellsAt(point) is var (one, other) && _parts.ContainsKey(one) != _parts.ContainsKey(other)
        && (_plan.Planned.Contains(one) || _plan.Planned.Contains(other));

    // From the top of the curve at a point (0) to the middle of the way to the next point (1).
    private ChannelNode Curve((int X, int Z) point, ChannelNode middle, double share)
    {
        var bend = _nodes[point].Toward(middle, 0.5);
        return Top(point).Toward(bend, share).Toward(bend.Toward(middle, share), share);
    }

    // A point with two neighbors is the middle of one curve. All lines of a crossing meet in its point.
    private ChannelNode Top((int X, int Z) point) => _next[point] is [var one, var other]
        ? _nodes[one].Toward(_nodes[other], 0.5).Toward(_nodes[point], 0.5)
        : _nodes[point];

    private bool IsDitch(Cell cell) => _parts.ContainsKey(cell) || _plan.Planned.Contains(cell);

    // The points have twice the numbers of the cells, so the middle of a border is a whole number too.
    private void Link(Cell cell)
    {
        var ways = _parts.TryGetValue(cell, out var part) ? part.Ways : Ways.None;
        var middle = ((cell.C * 2) + 1, (cell.R * 2) + 1);
        (int X, int Z)[] borders = [.. ChannelShape.Sides.Where(side => ways.HasFlag(side.Way) || (IsDitch(ChannelShape.Beside(cell, side)) && !IsRiver(cell) && !IsRiver(ChannelShape.Beside(cell, side))))
            .Select(side => (middle.Item1 + side.C, middle.Item2 + side.R))];
        if (borders.Length == 2)
        {
            Join(cell, borders[0], borders[1]);
            return;
        }
        _next.TryAdd(middle, []);
        foreach (var border in borders)
        {
            Join(cell, middle, border);
        }
        if (borders.Length == 0)
        {
            _links.Add((cell, middle, middle));
        }
    }

    private bool IsRiver(Cell cell) => _parts.TryGetValue(cell, out var part) && part.Order < 0;

    private void Join(Cell cell, (int X, int Z) from, (int X, int Z) to)
    {
        _links.Add((cell, from, to));
        foreach (var (one, other) in ((ReadOnlySpan<((int, int), (int, int))>)[(from, to), (to, from)]))
        {
            if (!_next.TryGetValue(one, out var next))
            {
                _next[one] = next = [];
            }
            next.Add(other);
        }
    }

    // The two cells of a border, or two times the same cell.
    private static (Cell One, Cell Other) CellsAt((int X, int Z) point) =>
        (new((point.X - 1) >> 1, (point.Z - 1) >> 1), new(point.X >> 1, point.Z >> 1));

    private bool IsInRiver((int X, int Z) point) => CellsAt(point) is var (one, other) && (IsRiver(one) || IsRiver(other));

    private bool IsEnd((int X, int Z) point) => _next[point].Count == 1 && point.X % 2 != 0 && point.Z % 2 != 0 && !IsInRiver(point);

    private Dictionary<(int X, int Z), (double X, double Z)> Soften()
    {
        var places = Averaged(_next.Keys.ToDictionary(point => point, Middle), Softer)
            .ToDictionary(item => item.Key, item => Kept(item.Key, (item.Value.X + Wave(item.Value.Z, item.Value.X), item.Value.Z + Wave(item.Value.X, item.Value.Z)), Most));
        // The limit makes new corners.
        return Averaged(places, 2).ToDictionary(item => item.Key, item => IsBesideHouse(item.Key) ? Kept(item.Key, item.Value, MostBesideHouse) : item.Value);
    }

    private static (double X, double Z) Middle((int X, int Z) point) => (point.X * Size / 2, point.Z * Size / 2);

    // Each point goes half of the way to the middle between its two neighbors, some times.
    private Dictionary<(int X, int Z), (double X, double Z)> Averaged(Dictionary<(int X, int Z), (double X, double Z)> places, int times)
    {
        for (var i = 0; i < times; i++)
        {
            var before = places;
            places = before.ToDictionary(item => item.Key, item =>
            {
                if (_next[item.Key] is not [var one, var other])
                {
                    return item.Value;
                }
                var (a, b) = (before[one], before[other]);
                return ((item.Value.X / 2) + ((a.X + b.X) / 4), (item.Value.Z / 2) + ((a.Z + b.Z) / 4));
            });
        }
        return places;
    }

    private static (double X, double Z) Kept((int X, int Z) point, (double X, double Z) place, double most)
    {
        var (x, z) = Middle(point);
        var (dx, dz) = (place.X - x, place.Z - z);
        var part = Math.Min(1, most / Math.Max(Math.Sqrt((dx * dx) + (dz * dz)), 0.001));
        return (x + (dx * part), z + (dz * part));
    }

    // Nobody digs a straight line. The sum of two waves does not repeat for the eye.
    private static double Wave(double along, double across) =>
        (0.17 * Math.Sin((along * 0.36) + (across * 0.11))) + (0.10 * Math.Sin((along * 0.83) + 1.7));

    private bool IsBesideHouse((int X, int Z) point)
    {
        for (var r = (point.Z - 2) >> 1; r <= (point.Z + 1) >> 1; r++)
        {
            for (var c = (point.X - 2) >> 1; c <= (point.X + 1) >> 1; c++)
            {
                if (_plan.Firm.Contains(new(c, r)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private Dictionary<(int X, int Z), int> StepsFrom(IEnumerable<(int X, int Z)> starts)
    {
        var steps = starts.ToDictionary(point => point, _ => 0);
        var open = new Queue<(int X, int Z)>(steps.Keys);
        while (open.TryDequeue(out var point))
        {
            foreach (var next in _next[point].Where(next => steps.TryAdd(next, steps[point] + 1)))
            {
                open.Enqueue(next);
            }
        }
        return steps;
    }

    // A planned cell has no water yet, but the curve of the ready cell before it looks at its points too. So each one takes the
    // height of the nearest ready point, else the ditch would fall into a pit there.
    private void LevelPlanned()
    {
        var known = _next.Keys.Where(point => CellsAt(point) is var (one, other) && (_parts.ContainsKey(one) || _parts.ContainsKey(other))).ToHashSet();
        var open = new Queue<(int X, int Z)>(known);
        while (open.TryDequeue(out var point))
        {
            foreach (var next in _next[point].Where(known.Add))
            {
                _nodes[next] = _nodes[next] with { Level = _nodes[point].Level, Order = _nodes[point].Order };
                open.Enqueue(next);
            }
        }
    }

    private ChannelNode Node((int X, int Z) point, (double X, double Z) place, int toRiver, int toEnd)
    {
        var (one, other) = CellsAt(point);
        var (isOne, isOther) = (_parts.TryGetValue(one, out var a), _parts.TryGetValue(other, out var b));
        // Only a planned cell is here: `LevelPlanned` gives this point its height.
        (a, b) = (isOne ? a : b, isOther ? b : a);
        var wide = 1 + ((IsBesideHouse(point) ? 0 : MouthWide - 1) * ChannelShape.Soft(MouthLength, 0, toRiver));
        return new(
            place.X, place.Z,
            // The river stays flat, so the water goes down only behind the mouth.
            b.Order < 0 ? b.Level : a.Order < 0 ? a.Level : (a.Level + b.Level) / 2,
            (a.Order + b.Order) / 2.0,
            wide * (toEnd < EndWide.Length ? EndWide[toEnd] : 1),
            toEnd < EndDeep.Length ? EndDeep[toEnd] : 1,
            1);
    }

    // The last point goes to the border of the next cell, where a field can begin.
    private void Finish((int X, int Z) point)
    {
        var cell = CellsAt(point).One;
        var before = _next[point][0];
        var (wayX, wayZ) = (point.X - before.X, point.Z - before.Z);
        var node = _nodes[point];
        var reach = _plan.Firm.Contains(new(cell.C + wayX, cell.R + wayZ)) ? 0 : EndReach;
        _nodes[point] = node = node with { X = node.X + (wayX * reach), Z = node.Z + (wayZ * reach), Level = node.Level + EndRise };
        if (_parts.TryGetValue(cell, out var part))
        {
            _ends.Add(new(cell, node.X, node.Z, wayX, wayZ, node.Level, part.HasWater, _plan.Since(cell).Wet));
        }
    }
}
