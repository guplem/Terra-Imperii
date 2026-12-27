using System.Numerics;

namespace Terra.Play.Build;

/// <summary>
/// The work of a bridge of stone arches. People push a floor of logs out over the water. From it, they let the stones of a
/// pier down on ropes, hang wood between the piers, lay the arch on it, and then build the walls. The floor goes on to the
/// next arch, and the wood too. At the end, the logs go home, and the road comes on the whole bridge.
/// </summary>
/// <remarks>Each stone comes on a sled from the pile on the bank, and it waits for the stones below it.</remarks>
public sealed partial class ArchPlan : DeckPlan
{
    /// <summary>The boards of the builders lie so high over the floor.</summary>
    public const float StageHigh = 0.2f;

    private const float Arm = 0.55f;
    private const float Stand = 0.62f;
    private const float Fall = 2; // Metres in a second on a rope.

    private static readonly Vector2 Ahead = new(0, 1);
    private static readonly Vector2 Back = new(0, -1);

    private readonly DeckWork _work;
    private readonly Func<float, float> _bed;
    private readonly Dictionary<DeckItem, ArchStone> _stones = [];
    private readonly Dictionary<DeckItem, DeckPose> _now = [];

    // The job that lays a stone.
    private readonly Dictionary<DeckItem, DeckJob> _lays = [];
    private readonly Dictionary<(DeckPart, int), DeckItem[]> _parts = [];
    private readonly DeckItem[] _loose;

    // The floor of the builders, from the moment at which the plan puts it there. Without it, people stand on the bridge.
    private float? _stage;

    /// <param name="work">The parts of the bridge.</param>
    /// <param name="bed">The height of the lowest ground below a place of the floor. Nobody lays a stone that is in the ground.</param>
    public ArchPlan(DeckWork work, Func<float, float>? bed = null)
    {
        (_work, _bed) = (work, bed ?? (at => at > work.Ends[1] && at < work.Ends[^2] ? -4 : -0.9f));
        foreach (var piece in work.Pieces)
        {
            ArchStone[] stones = [.. ArchStones.Of(work, piece.Part, piece.Span).Where(IsOut)];
            _parts[(piece.Part, piece.Span)] = [.. stones.Select(stone => stone.Item)];
            foreach (var stone in stones)
            {
                _stones[stone.Item] = stone;
            }
        }
        NearBank();
        for (var span = 1; span < work.Spans - 1; span++)
        {
            Span(span);
        }
        Clear();
        Road();
        _loose = [.. Work.SelectMany(job => job.Items).Where(IsLoose).Distinct()];
        Items = [.. _stones.Keys, .. _loose];
    }

    public override IReadOnlyList<DeckItem> Items { get; }

    public override DeckPose Rest(DeckItem item) => _stones[item].Rest;

    public override bool IsLoose(DeckItem item) => item.Part is DeckPart.Centre or DeckPart.Stage or DeckPart.Sled;

    /// <summary>The ends of the logs over the water, or null when they are not there.</summary>
    public static (DeckPose Pose, float From, float To)? StageOf(Func<DeckItem, DeckPose?> poseOf) =>
        poseOf(StageLog(0)) is { } near && poseOf(StageLog(4)) is { } far && Math.Abs(near.Tail.X) < 1 && Math.Abs(far.Tail.X) < 1 && far.Front.Z > 0
            ? (new(near.Tail, far.Front), near.Tail.Z, far.Front.Z) : null;

    public override float FloorTo(Func<DeckItem, bool> isPlaced, Func<DeckItem, DeckPose?> poseOf)
    {
        var floor = 0f;
        for (var span = 0; span < _work.Spans; span++)
        {
            var items = _parts[(DeckPart.Fill, span)];
            var count = 0;
            while (count < items.Length && isPlaced(items[_work.IsLast(span) ? items.Length - 1 - count : count]))
            {
                count++;
            }
            floor = _work.Ends[span] + ((_work.Ends[span + 1] - _work.Ends[span]) * count / items.Length);
            if (count < items.Length)
            {
                break;
            }
        }
        return StageOf(poseOf) is { } stage ? Math.Max(floor, stage.To) : floor;
    }

    public override float Missing(float along, Func<DeckItem, bool> isPlaced)
    {
        var span = 0;
        while (span < _work.Spans - 1 && along >= _work.Ends[span + 1])
        {
            span++;
        }
        var (from, to) = (_work.Ends[span], _work.Ends[span + 1]);
        var share = Math.Clamp((along - from) / (to - from), 0, 0.999f);
        var cells = _parts[(DeckPart.Fill, span)].Length;
        var row = Math.Min((int)((_work.IsLast(span) ? 1 - share : share) * cells), cells - 1);
        return isPlaced(new(DeckPart.Paving, span, (row * 5) + 2)) ? 0 : 0.09f;
    }

    // On the logs, the middle is free: the stones go down beside them.
    public override IEnumerable<Vector2> Spots(float floor, bool isEndBusy) => floor >= _work.Length - 0.1f
        ? [new(-2.9f, -1.6f), new(-2.9f, -2.4f), new(2.9f, -1.6f), new(2.9f, -2.4f)]
        : [new(0, floor - 1.6f), new(0, floor - 3.6f), new(0, floor - 5.6f), new(0, floor - 7.6f)];

    private bool IsOut(ArchStone stone) => stone.Item.Part == DeckPart.Ring || stone.Item.Part is DeckPart.Fill or DeckPart.Paving or DeckPart.Parapet or DeckPart.Head
        || stone.Middle.Y + (stone.Size.Y / 2) > Math.Min(_bed(stone.Middle.Z - (stone.Size.Z / 2)), _bed(stone.Middle.Z + (stone.Size.Z / 2)));

    private IEnumerable<DeckJob> Laid(DeckPart part, int span, Func<int, bool>? which = null) =>
        _parts.GetValueOrDefault((part, span), []).Where(item => which?.Invoke(item.Number) ?? true).Select(item => _lays[item]).Distinct();

    private ArchStone[] StonesOf(DeckPart part, int span) => [.. _parts.GetValueOrDefault((part, span), []).Select(item => _stones[item])];

    // The jobs that no other job waits for. When they are done, all work so far is done.
    private DeckJob[] Ends()
    {
        var known = Work.SelectMany(job => job.Waits).Where(wait => wait.From == 0 && wait.Moment >= wait.Other.Seconds).Select(wait => wait.Other).ToHashSet();
        return [.. Work.Where(job => !known.Contains(job))];
    }

    private float Lift(float along) => _stage is { } tail && along > tail ? StageHigh : 0;

    // The first stones on the bank, from the ground.
    private void NearBank()
    {
        const float front = -1;
        List<Trip> trips = [.. AbutmentTrips(0), .. WallTrips(0)];
        Bring(trips, _ => front, []);
        Pour(0);
    }

    private void Span(int span)
    {
        var before = Ends();
        if (span == 1)
        {
            before = Assemble(before);
        }
        var push = Push(span, before);
        var front = _stage!.Value - 0.35f;
        var isLast = _work.IsLast(span + 1);
        Bring([.. isLast ? AbutmentTrips(span + 1) : PierTrips(span)], _ => front, [push]);
        var hung = Hang(span, [push, .. Laid(isLast ? DeckPart.Abutment : DeckPart.Pier, isLast ? span + 1 : span)]);
        Bring([.. RingTrips(span, hung), .. WallTrips(span), .. isLast ? WallTrips(span + 1) : []], _ => front, [push]);
        Pour(span);
        if (isLast)
        {
            Pour(span + 1);
        }
    }

    private void Road()
    {
        var before = Ends();
        List<Trip> trips = [];
        for (var span = 0; span < _work.Spans; span++)
        {
            trips.AddRange(RoadTrips(span));
        }
        Bring(trips, trip => trip.Stones.Min(stone => stone.Middle.Z) - 1.6f, before);
    }

    private IEnumerable<Trip> AbutmentTrips(int span) => StonesOf(DeckPart.Abutment, span)
        .GroupBy(stone => (Row: stone.Item.Number / 4, Side: stone.Item.Number % 4 / 2))
        .Select(pair => new Trip([.. pair.OrderBy(stone => Math.Abs(stone.Middle.X))], () => Laid(DeckPart.Abutment, span, number => number / 4 == pair.Key.Row - 1), LetDown) { Aside = Step(pair.Key.Row) });

    private IEnumerable<Trip> PierTrips(int span) => StonesOf(DeckPart.Pier, span)
        .GroupBy(stone => (Course: stone.Item.Number / 10, Column: stone.Item.Number % 10 is var k && k >= 8 || stone.Item.Number >= 60 ? 8 + (stone.Item.Number % 2) : k / 2))
        .Select(pair => new Trip([.. pair], () => Laid(DeckPart.Pier, span, number => number / 10 == pair.Key.Course - 1), LetDown) { Aside = 0.7f * ((pair.Key.Column + (4 * pair.Key.Course)) / 2 % 3 - 1) });

    // Two stones side by side. Each wedge leans on the one before it, and the last one holds them all.
    private IEnumerable<Trip> RingTrips(int span, DeckJob[] hung) => StonesOf(DeckPart.Ring, span)
        .GroupBy(stone => (Wedge: stone.Item.Number / 4, Side: stone.Item.Number % 4 / 2))
        .Select(pair => new Trip([.. pair.OrderBy(stone => Math.Abs(stone.Middle.X))], () => hung.Concat(Laid(DeckPart.Ring, span, number => IsBefore(number / 4, pair.Key.Wedge) && number % 4 / 2 == pair.Key.Side)), LetDown) { Aside = Step(pair.Key.Wedge) });

    private static float Step(int number) => number % 2 == 0 ? -0.25f : 0.25f;

    private static bool IsBefore(int one, int wedge) => (wedge <= ArchStones.Wedges / 2 && one == wedge - 1) || (wedge >= ArchStones.Wedges / 2 && one == wedge + 1);

    private IEnumerable<Trip> WallTrips(int span)
    {
        foreach (var row in StonesOf(DeckPart.Wall, span).GroupBy(stone => (Row: stone.Item.Number / 10 % 10, Side: stone.Item.Number / 100)).OrderBy(row => row.Key.Row))
        {
            foreach (var pair in Near(row))
            {
                yield return new(pair, () => row.Key.Row == 0 ? Below(span) : [.. Below(span), .. Laid(DeckPart.Wall, span, number => number / 10 == (row.Key.Side * 10) + row.Key.Row - 1)], LetDown) { Aside = Step(row.Key.Row) };
            }
        }
        foreach (var side in StonesOf(DeckPart.Band, span).GroupBy(stone => stone.Item.Number / 10))
        {
            foreach (var trip in side.Chunk(4))
            {
                yield return new(trip, () => [.. Below(span), .. Laid(DeckPart.Wall, span, number => number / 100 == side.Key)], LetDown);
            }
        }
    }

    private IEnumerable<DeckJob> Below(int span) => _work.IsRamp(span) ? Laid(DeckPart.Abutment, span) : Laid(DeckPart.Ring, span);

    // Two blocks for one person, when they lie side by side.
    private static IEnumerable<ArchStone[]> Near(IEnumerable<ArchStone> row)
    {
        List<ArchStone> pair = [];
        foreach (var stone in row.OrderBy(stone => stone.Middle.Z))
        {
            if (pair.Count == 2 || (pair.Count == 1 && stone.Middle.Z - pair[0].Middle.Z > 1.6f))
            {
                yield return [.. pair];
                pair.Clear();
            }
            pair.Add(stone);
        }
        yield return [.. pair];
    }

    private IEnumerable<Trip> RoadTrips(int span)
    {
        if (span == 0)
        {
            yield return Heads(0, 0);
            yield return Heads(0, 1);
        }
        foreach (var row in StonesOf(DeckPart.Paving, span).GroupBy(stone => stone.Item.Number / 5).OrderBy(row => row.Average(stone => stone.Middle.Z)))
        {
            foreach (var half in row.OrderBy(stone => stone.Middle.X).Chunk(5))
            {
                yield return new(half, () => [], LayAhead);
            }
        }
        foreach (var side in StonesOf(DeckPart.Parapet, span).GroupBy(stone => stone.Item.Number / 20))
        {
            foreach (var trip in side.OrderBy(stone => stone.Middle.Y).ThenBy(stone => stone.Middle.Z).Chunk(4))
            {
                yield return new(trip, () => [.. Laid(DeckPart.Paving, span), .. trip.SelectMany(stone => Under(stone, side))], LayAside);
            }
        }
        if (_work.IsLast(span))
        {
            yield return Heads(span, 0);
            yield return Heads(span, 1);
        }
    }

    private IEnumerable<DeckJob> Under(ArchStone stone, IEnumerable<ArchStone> side) => side
        .Where(other => other.Middle.Y < stone.Middle.Y - 0.1f && Math.Abs(other.Middle.Z - stone.Middle.Z) < (other.Size.Z + stone.Size.Z) / 2 && _lays.ContainsKey(other.Item))
        .Select(other => _lays[other.Item]);

    private Trip Heads(int span, int side) => new([.. StonesOf(DeckPart.Head, span).Where(stone => stone.Item.Number / 3 == side)], () => [], LayAside);

    // The stones hang beside the logs, go down, and come in to their place. Two of one wedge hang side by side.
    private void LetDown(DeckJob job, Trip trip)
    {
        var stones = trip.Stones;
        var side = MathF.Sign(stones.Sum(stone => stone.Middle.X));
        var along = stones.Average(stone => stone.Middle.Z) + trip.Aside;
        along = _stage is { } tail ? Math.Min(along, _work.IsLast(stones[0].Item.Span) ? along : tail + StageLength - 0.4f) : Math.Min(along, _work.Ends[1] - 0.7f);
        Carry(job, stones, new(side * Stand, along), new(side, 0));
        var lift = Lift(along);
        var inner = stones.Min(stone => Math.Abs(stone.Middle.X));
        float Edge(ArchStone stone) => lift + 0.1f + (stone.Size.Y / 2);
        DeckPose Out(ArchStone stone, float high)
        {
            var x = Math.Abs(stone.Middle.X);
            var half = stone.Size.Z / 2;
            return Lying(new(side * (x < 1.7f ? 1.65f + (x - inner) : x), high, stone.Middle.Z), half);
        }
        job.Do(0.45f, DeckHands.Arms, new(side, 0), [.. stones.Select(stone => Out(stone, Edge(stone)))]);
        var way = stones.Max(stone => Edge(stone) - stone.Middle.Y - 0.25f);
        job.Do(Math.Max(0.3f, way / Fall), DeckHands.Lower, new(side, 0), [.. stones.Select(stone => Out(stone, stone.Middle.Y + 0.25f))]);
        job.Do(0.6f, DeckHands.Lower, new(side, 0), [.. stones.Select(stone => stone.Rest)]);
    }

    // The road goes down before the feet.
    private void LayAhead(DeckJob job, Trip trip)
    {
        var stones = trip.Stones;
        var feet = new Vector2(stones.Average(stone => stone.Middle.X), stones.Average(stone => stone.Middle.Z) - 0.95f);
        Carry(job, stones, feet, Ahead);
        job.Do(0.5f, DeckHands.Down, Ahead, [.. stones.Select(stone => stone.Rest.Moved(new(0, 0.12f, 0)))]);
        job.Do(0.5f, DeckHands.Down, Ahead, [.. stones.Select(stone => stone.Rest)]);
    }

    private void LayAside(DeckJob job, Trip trip)
    {
        var stones = trip.Stones;
        var side = MathF.Sign(stones[0].Middle.X);
        var feet = new Vector2(side * 1.15f, stones.Average(stone => stone.Middle.Z));
        Carry(job, stones, feet, new(side, 0));
        job.Do(0.5f, DeckHands.Arms, new(side, 0), [.. stones.Select(stone => stone.Rest.Moved(new(0, 0.3f, 0)))]);
        job.Do(0.35f, DeckHands.Down, new(side, 0), [.. stones.Select(stone => stone.Rest)]);
    }

    private static DeckPose Lying(Vector3 middle, float half) => new(middle with { Z = middle.Z - half }, middle with { Z = middle.Z + half });
}
