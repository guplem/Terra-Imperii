using Terra.Sim.Terrain;
using Terra.Sim.Water;

namespace Terra.Play.Water;

/// <summary>The sides to which the ditch of a cell goes on. The shader of the ground reads the same numbers.</summary>
[Flags]
public enum Ways : byte
{
    None = 0,
    North = 1,
    East = 2,
    South = 4,
    West = 8,
}

/// <summary>What the ditch is like at one place, in metres.</summary>
/// <param name="Side">The distance to the middle line of the ditch. In a wide part it counts less, and in a thin part more.</param>
/// <param name="Level">The height of the water, or of the place for it.</param>
/// <param name="HasWater">Water flows here.</param>
/// <param name="FlowX">The way of the water to the east.</param>
/// <param name="FlowZ">The way of the water to the south.</param>
/// <param name="Deep">The part of the usual depth. The end of a canal is shallow.</param>
/// <param name="DugSince">When people were ready with this place: see <see cref="ChannelTimes"/>.</param>
/// <param name="WetSince">When the water came.</param>
/// <param name="Own">1 in the canal. It goes down to 0 where the ditch ends in the river, so that nobody sees that end.</param>
public readonly record struct ChannelPoint(
    double Side, double Level, bool HasWater, double FlowX, double FlowZ, double Deep = 1, double DugSince = 0, double WetSince = 0, double Own = 1);

/// <summary>
/// The form of all ready canals. The rules know only cells. Here they become soft lines: <see cref="ChannelLines"/> makes
/// the bends, the water has the same height on both sides of each border, and the first cell opens into the river.
/// </summary>
public sealed class ChannelShape
{
    /// <summary>The ground of the land ends at this distance from the middle line, and the ditch begins.</summary>
    public const double Cut = 1.04;

    /// <summary>The edge of the bank, where the ditch lies on the ground again.</summary>
    public const double Edge = 1.5;

    /// <summary>From the water down to the bed.</summary>
    public const double Depth = 0.38;

    // In a deep ditch nobody sees the water. So the picture lifts it to this distance below the ground, so slowly that nobody
    // sees a slope: in metres for each cell. The rules do not know this.
    private const double Freeboard = 0.24;
    private const double Lift = 0.07;

    private const double Bed = 0.40;
    private const double Lip = 0.08;

    // The edge of the bank goes in and out by this part of the width.
    private const double Rough = 0.10;

    // A place this far outside the bank still knows the ditch, so that the mesh finds all corners of its squares.
    private const double Beyond = 0.6;
    private const double Size = Land.CellSize / 1000.0;

    // The river has thin water at its bank, and holes in it. So a mouth goes on to where the river is this deep.
    private const double MouthDepth = 0.55;
    private const int LongestMouth = 5;

    internal static readonly (Ways Way, int C, int R)[] Sides = [(Ways.North, 0, -1), (Ways.East, 1, 0), (Ways.South, 0, 1), (Ways.West, -1, 0)];

    private readonly Land? _land;
    private readonly Dictionary<Cell, ChannelPart> _parts = [];

    // The pieces of the lines that a place in this cell can be near to.
    private readonly Dictionary<Cell, List<ChannelLine>> _near = [];

    /// <param name="land">The land, or null for a picture of a ditch with no river.</param>
    /// <param name="channels">Each ready canal.</param>
    /// <param name="plan">What is around the canals, or null for nothing.</param>
    public ChannelShape(Land? land, IReadOnlyDictionary<Cell, Channel> channels, ChannelPlan? plan = null)
    {
        _land = land;
        var levels = land is null ? channels.ToDictionary(item => item.Key, item => item.Value.Level / 1000.0) : Seen(land, channels);
        var order = land is null ? [] : Order(land, channels);
        foreach (var (cell, channel) in channels)
        {
            var ways = Sides.Where(side => channels.ContainsKey(Beside(cell, side))).Aggregate(Ways.None, (all, side) => all | side.Way);
            _parts[cell] = new(ways, levels[cell], channel.HasWater, order.GetValueOrDefault(cell, int.MaxValue / 2));
        }
        foreach (var cell in land is null ? [] : Mouths(land, channels))
        {
            Open(cell);
        }
        var lines = new ChannelLines(_parts, plan ?? new(), land is not null);
        Ends = lines.Ends;
        foreach (var line in lines.Lines())
        {
            Know(line);
        }
    }

    /// <summary>Where the canals end, away from the river. A part with more work behind it has no end yet.</summary>
    public IReadOnlyList<ChannelEnd> Ends { get; }

    /// <summary>Each cell with a ditch, also the ones of the mouths, and where it goes on.</summary>
    public IEnumerable<(Cell Cell, Ways Ways)> Cells => _parts.Select(part => (part.Key, part.Value.Ways));

    public bool Has(Cell cell) => _parts.ContainsKey(cell);

    public Ways WaysOf(Cell cell) => _parts.TryGetValue(cell, out var part) ? part.Ways : Ways.None;

    /// <summary>The number of cells from the river.</summary>
    public int OrderOf(Cell cell) => _parts.TryGetValue(cell, out var part) ? part.Order : int.MaxValue;

    /// <summary>A number that changes when the ditch in or beside this cell looks different.</summary>
    public int MarkOf(Cell cell) => _near.TryGetValue(cell, out var lines) ? lines.Aggregate(lines.Count, HashCode.Combine) : 0;

    /// <summary>The sides to which the water goes. A new mouth can turn it around with no change of its height.</summary>
    public Ways FlowOf(Cell cell) => !_parts.TryGetValue(cell, out var part) ? Ways.None
        : Sides.Where(side => _parts.TryGetValue(Beside(cell, side), out var next) && next.Order > part.Order).Aggregate(Ways.None, (all, side) => all | side.Way);

    /// <summary>The nearest part of the ditch, or null when none is near.</summary>
    public ChannelPoint? At(double x, double z)
    {
        ChannelPoint? best = null;
        if (_near.TryGetValue(CellAt(x, z), out var lines))
        {
            foreach (var line in lines)
            {
                var point = line.At(x, z);
                // At a border both cells are equally near. The old one must not change there.
                best = best is not { } old || (Math.Abs(old.Side - point.Side) < 0.01 ? point.DugSince < old.DugSince : point.Side < old.Side) ? point : old;
            }
        }
        return best is { } found ? found with { Side = Math.Max(0, found.Side + (Rough * Uneven(x, z) * Soft(0.2, 0.8, found.Side))) } : null;
    }

    /// <summary>The height of the bed, of the wall or of the bank over the ground at this place.</summary>
    /// <param name="point">The ditch here.</param>
    /// <param name="ground">The height of the ground.</param>
    public static double HeightOf(ChannelPoint point, double ground)
    {
        // Under the water of the river there is no bank.
        var lip = Lip * Soft(-0.05, 0.25, ground - point.Level);
        var bed = point.Level - (Depth * point.Deep);
        var height = point.Side < 1
            ? bed + ((ground + lip - bed) * Soft(Bed, 1, point.Side))
            : ground + lip - ((lip + 0.08) * Soft(1.12, Edge, point.Side));
        // Two faces in one plane would flicker, so its edge goes under the bed of the river.
        return ground < point.Level ? Math.Min(height, ground - (0.03 * Soft(Cut, 1.12, point.Side))) : height;
    }

    /// <summary>The ground of a person, or null outside a ditch. A new cell is still on its way down.</summary>
    /// <param name="x">In metres to the east.</param>
    /// <param name="z">In metres to the south.</param>
    /// <param name="ground">The height of the ground.</param>
    /// <param name="now">The moment on the clock of <see cref="ChannelTimes"/>. Without one, all is ready.</param>
    public double? FloorAt(double x, double z, double ground, double now = double.MaxValue) =>
        At(x, z) is { Side: < Edge } point ? ground + ((HeightOf(point, ground) - ground) * ChannelClock.DugAt(now, point.DugSince)) : null;

    /// <summary>The height of the water that the player sees now, or null where there is none yet.</summary>
    public double? WaterAt(double x, double z, double now = double.MaxValue) =>
        At(x, z) is { Side: < Edge, HasWater: true } point && ChannelClock.FilledAt(now, point.WetSince) is > 0 and var filled
            ? point.Level - (ChannelClock.Rise * (1 - filled)) : null;

    internal static Cell Beside(Cell cell, (Ways Way, int C, int R) side) => new(cell.C + side.C, cell.R + side.R);

    private static Ways Back(Ways way) => way switch { Ways.North => Ways.South, Ways.East => Ways.West, Ways.South => Ways.North, _ => Ways.East };

    internal static double Soft(double low, double high, double value)
    {
        var t = Math.Clamp((value - low) / (high - low), 0, 1);
        return t * t * (3 - (2 * t));
    }

    private static Dictionary<Cell, double> Seen(Land land, IReadOnlyDictionary<Cell, Channel> channels)
    {
        var levels = new Dictionary<Cell, double>();
        var next = new PriorityQueue<Cell, double>();
        foreach (var (cell, channel) in channels)
        {
            var low = Enumerable.Range(0, 4).Min(i => land.CornerHeight(cell.C + (i % 2), cell.R + (i / 2))) / 1000.0;
            var level = channel.Level / 1000.0;
            next.Enqueue(cell, Canals.RiverBeside(land, cell) is null ? Math.Max(level, low - Freeboard) : level);
        }
        // The lowest water comes first, and each neighbor is only a little higher.
        while (next.TryDequeue(out var cell, out var level))
        {
            if (levels.TryAdd(cell, Math.Max(level, channels[cell].Level / 1000.0)))
            {
                foreach (var side in Sides.Where(side => channels.ContainsKey(Beside(cell, side)) && !levels.ContainsKey(Beside(cell, side))))
                {
                    next.Enqueue(Beside(cell, side), levels[cell] + Lift);
                }
            }
        }
        return levels;
    }

    // The number of cells from the river. The water goes from a low number to a high one.
    private static Dictionary<Cell, int> Order(Land land, IReadOnlyDictionary<Cell, Channel> channels)
    {
        var order = new Dictionary<Cell, int>();
        var next = new Queue<Cell>();
        foreach (var cell in channels.Keys.Where(cell => channels[cell].HasWater && Canals.RiverBeside(land, cell) is not null))
        {
            order[cell] = 0;
            next.Enqueue(cell);
        }
        while (next.TryDequeue(out var cell))
        {
            foreach (var side in Sides)
            {
                if (channels.ContainsKey(Beside(cell, side)) && order.TryAdd(Beside(cell, side), order[cell] + 1))
                {
                    next.Enqueue(Beside(cell, side));
                }
            }
        }
        return order;
    }

    // An end of a canal beside the river. A canal that runs along the river opens once, also when no end is there.
    private static List<Cell> Mouths(Land land, IReadOnlyDictionary<Cell, Channel> channels)
    {
        List<Cell> mouths = [];
        var seen = new HashSet<Cell>();
        foreach (var start in channels.Keys.Where(seen.Add))
        {
            List<Cell> all = [start];
            for (var i = 0; i < all.Count; i++)
            {
                all.AddRange(Sides.Select(side => Beside(all[i], side)).Where(cell => channels.ContainsKey(cell) && seen.Add(cell)));
            }
            var banks = all.Where(cell => channels[cell].HasWater && Canals.RiverBeside(land, cell) is not null).ToList();
            var ends = banks.Where(cell => Sides.Count(side => channels.ContainsKey(Beside(cell, side))) <= 1).ToList();
            mouths.AddRange(ends.Count > 0 ? ends : banks.Take(1));
        }
        return mouths;
    }

    private void Open(Cell cell)
    {
        var part = _parts[cell];
        // Straight on is the best way into the river.
        var side = Sides.Where(side => !_parts.ContainsKey(Beside(cell, side)) && RiverIn(Beside(cell, side)) is not null)
            .OrderByDescending(side => part.Ways == Back(side.Way)).FirstOrDefault();
        if (side.Way == Ways.None)
        {
            return;
        }
        _parts[cell] = part with { Ways = part.Ways | side.Way };
        var at = cell;
        for (var i = 1; i <= LongestMouth; i++)
        {
            at = Beside(at, side);
            if (_parts.ContainsKey(at) || RiverIn(at) is not { } river)
            {
                return;
            }
            _parts[at] = new(side.Way | Back(side.Way), river.Level, true, -i);
            if (river.Depth > MouthDepth)
            {
                return;
            }
        }
    }

    // The river in a cell with at least one wet corner: its height, and how much water is over the highest corner.
    private (double Level, double Depth)? RiverIn(Cell cell)
    {
        var (level, high) = (int.MinValue, int.MinValue);
        if (_land is null)
        {
            return null;
        }
        for (var i = 0; i < 4; i++)
        {
            var (c, r) = (cell.C + (i % 2), cell.R + (i / 2));
            var height = _land.CornerHeight(c, r);
            high = Math.Max(high, height);
            if (_land.CornerWater(c, r) > height && _land.GroundAt(c * Land.CellSize, r * Land.CellSize) == Ground.River)
            {
                level = Math.Max(level, _land.CornerWater(c, r));
            }
        }
        return level == int.MinValue ? null : (level / 1000.0, (level - high) / 1000.0);
    }

    private static Cell CellAt(double x, double z) => new((int)Math.Floor(x / Size), (int)Math.Floor(z / Size));

    // From -1 to 1. Three waves that cross give places as large as a spade makes them.
    private static double Uneven(double x, double z) =>
        (Math.Sin((x * 2.3) + (z * 0.9)) + Math.Sin((z * 2.9) - (x * 1.3) + 2) + Math.Sin((x * 4.7) + (z * 4.1) + 4)) / 3;

    private void Know(ChannelLine line)
    {
        var reach = ((Edge + Rough) * Math.Max(line.From.Wide, line.To.Wide)) + Beyond;
        var low = CellAt(Math.Min(line.From.X, line.To.X) - reach, Math.Min(line.From.Z, line.To.Z) - reach);
        var high = CellAt(Math.Max(line.From.X, line.To.X) + reach, Math.Max(line.From.Z, line.To.Z) + reach);
        for (var r = low.R; r <= high.R; r++)
        {
            for (var c = low.C; c <= high.C; c++)
            {
                if (!_near.TryGetValue(new(c, r), out var lines))
                {
                    _near[new(c, r)] = lines = [];
                }
                lines.Add(line);
            }
        }
    }
}
