using System.Numerics;

namespace Terra.Play.Build;

/// <summary>
/// The work of a bridge of wood. The pieces of a span come as one load on its two long piles. Then
/// people take each piece from the load, and bring it to its place.
/// </summary>
/// <remarks>The order of the load is the order of the work: the rails of the span before lie on top, and the piles below.</remarks>
public sealed class LogPlan : DeckPlan
{
    /// <summary>The load stops this far before the end of the floor, so that people can go around it.</summary>
    public const float Gap = 0.9f;

    /// <summary>The length of the longest load.</summary>
    public const float LoadLength = DeckPlaces.PileLength;

    /// <summary>The middle line of the wood on the bank. Each load begins there.</summary>
    public const float Store = -3.2f;

    // The front of a load that waits on the bank.
    private const float OnBank = -1.2f;

    // Behind a load, somebody needs room to push out a pile.
    private const float Behind = 8;
    private const float Hands = 1;
    private const float Shoulder = 1.45f;
    private const float Arm = 0.4f;
    private const int BoardsAtOnce = 5;
    private const int Strokes = 3;

    private static readonly Vector2 Ahead = new(0, 1);

    private readonly DeckWork _work;
    private readonly DeckPlaces _places;
    private readonly Func<float, float> _bed;

    // The jobs with the boards of the span that the plan writes now.
    private readonly List<DeckJob> _floors = [];

    // The moment at which the person with the boards is at the end of the floor.
    private readonly Dictionary<DeckJob, float> _away = [];

    // The moment at which the last board of a job lies.
    private readonly Dictionary<DeckJob, float> _laid = [];

    // The moment at which the thing of a job is away from its load.
    private readonly Dictionary<DeckJob, float> _taken = [];

    /// <param name="work">The parts of the bridge.</param>
    /// <param name="bed">The height of the ground below a place of the floor. It is negative.</param>
    public LogPlan(DeckWork work, Func<float, float>? bed = null)
    {
        (_work, _places, _bed) = (work, new(work), bed ?? (_ => -2.5f));
        for (var span = 0; span < work.Spans; span++)
        {
            Plan(span);
        }
        Items = [.. Work.Where(job => job.Items.Count > 0 && job.IsHaul).SelectMany(job => job.Items)];
    }

    public override IReadOnlyList<DeckItem> Items { get; }

    public override DeckPose Rest(DeckItem item) => _places.Rest(item);

    /// <summary>The front of the load of a span when it is at its place.</summary>
    public float FrontOf(int span) => _work.Ends[span] - Gap;

    public override float FloorTo(Func<DeckItem, bool> isPlaced, Func<DeckItem, DeckPose?> poseOf) =>
        _work.FloorTo((span, board) => isPlaced(new(DeckPart.Floor, span, board)));

    public override IEnumerable<Vector2> Spots(float floor, bool isEndBusy)
    {
        var from = _work.Ends.Last(end => end <= floor && end < _work.Length);
        Vector2[] ends = [new(0.33f, floor - 0.65f), new(-0.33f, floor - 0.65f), new(0.33f, floor - 1.3f), new(-0.33f, floor - 1.3f)];

        // Before the load, between it and the next one, and behind that one.
        Vector2[] others = [new(0, from - 0.3f), new(0, from - 7.3f), new(0, from - 8.1f), new(0, from - 15.3f)];
        return isEndBusy ? others : [.. ends.Where(spot => spot.Y > from), .. others];
    }

    private void Plan(int span)
    {
        var (from, to) = (_work.Ends[span], _work.Ends[span + 1]);
        var last = _work.IsLast(span);
        List<DeckItem> items = [];
        for (var side = 0; side < 2 && span > 0; side++)
        {
            items.Add(new(DeckPart.Rail, span - 1, side));
        }
        for (var side = 0; side < 2 && last; side++)
        {
            items.Add(new(DeckPart.Rail, span, side));
        }
        items.AddRange(Enumerable.Range(0, 3).Select(i => new DeckItem(DeckPart.Beams, span, i)));
        items.AddRange(Enumerable.Range(0, _work.Boards(span)).Select(i => new DeckItem(DeckPart.Floor, span, i)));
        if (!last)
        {
            items.AddRange([new(DeckPart.Piles, span, 0), new(DeckPart.Piles, span, 1), new(DeckPart.Cap, span, 0)]);
        }

        var before = Work.LastOrDefault(job => job.Items[0].Part == DeckPart.Cap);
        var haul = Haul(span, items, before);
        DeckJob[] rails = [.. items.Where(item => item.Part == DeckPart.Rail && item.Span < span).Select(item => Rail(item, span, [haul]))];

        // One person takes the log of one side, and another person the two others.
        DeckJob[] logs = [Logs(span, [0], haul, rails, before), Logs(span, [2, 1], haul, rails, before)];
        _floors.Clear();
        var floors = _floors;
        var boards = _work.Boards(span);
        for (var first = 0; first < boards; first += BoardsAtOnce)
        {
            floors.Add(Boards(span, first, Math.Min(BoardsAtOnce, boards - first), logs, floors.LastOrDefault()));
        }
        if (last)
        {
            _ = Rail(new(DeckPart.Rail, span, 0), span, floors);
            _ = Rail(new(DeckPart.Rail, span, 1), span, floors);
            return;
        }
        DeckJob[] piles = [Pile(new(DeckPart.Piles, span, 0), to, floors), Pile(new(DeckPart.Piles, span, 1), to, floors)];
        Cap(new(DeckPart.Cap, span, 0), to, piles);
    }

    private DeckPose Loaded(DeckItem item, int load, float side, float front) => _places.InLoad(item, load).Moved(new(side, 0, front));

    // Somebody pulls the pieces out of the wood on the bank, takes the rope, and brings them to the end of the floor.
    private DeckJob Haul(int span, List<DeckItem> items, DeckJob? before)
    {
        DeckPose[] At(float side, float front) => [.. items.Select(item => Loaded(item, span, side, front))];
        var middle = OnBank - (LoadLength / 2);
        var other = Work.LastOrDefault(job => job.IsHaul);
        var job = Job(span, items, new(Store + 0.9f, middle), item => Loaded(item, span, Store, OnBank));
        (job.IsHaul, job.IsLoad) = (true, true);
        if (other is not null)
        {
            // The load before must be away from the bank, and all people who work at it.
            job.Wait(other);
            if (before is not null && FrontOf(span - 1) - LoadLength < 1)
            {
                job.Wait(before, _taken[before]);
            }
        }
        job.Walk(new(0.9f, middle), 2, DeckHands.Hold, new(-1, 0), At(0, OnBank));
        job.IsOutAt = job.Seconds;
        job.Walk(new(0.9f, OnBank + 0.3f), DeckJob.Fast, DeckHands.Free, null, null);
        job.Walk(new(0, OnBank + 0.75f), DeckJob.Fast, DeckHands.Free, null, null);
        var wait = span > 0 ? FrontOf(span - 1) - Behind : OnBank;
        if (wait > OnBank)
        {
            job.Walk(new(0, wait + 0.75f), DeckJob.Loaded, DeckHands.Rope, Ahead, At(0, wait));
        }
        if (before is not null)
        {
            // The beam is the last piece of the load before. Then its person leaves the end of the floor.
            job.Wait(before, before.Seconds - 0.8f);
        }
        job.Walk(new(0, FrontOf(span) + 0.75f), DeckJob.Loaded, DeckHands.Rope, Ahead, At(0, FrontOf(span)));
        return job;
    }

    // The person holds the near end. The rail goes over the load and out, and its post goes down outside the floor.
    private DeckJob Rail(DeckItem item, int load, IReadOnlyList<DeckJob> needs)
    {
        var rest = Rest(item);
        var side = MathF.Sign(rest.Tail.X);
        var start = Loaded(item, load, 0, FrontOf(load));
        var job = Job(load, [item], new(side * Lane, start.Tail.Z - Arm), _ => start);
        job.Wait(needs);
        var high = start.Moved(new(0, 1.5f - start.Tail.Y, 0));
        job.Do(0.5f, DeckHands.Hold, Ahead, high);
        var over = rest.Moved(new(side * 0.12f, 1, 0));
        job.Walk(new(side * 0.6f, rest.Tail.Z - Arm), DeckJob.Loaded, DeckHands.Hold, Ahead, [over], 0.7f);
        _taken[job] = 0.5f;
        job.Do(0.6f, DeckHands.Hold, Ahead, rest);
        return job;
    }

    // The far end slides on the floor and then out over the river. The near end is in the hands until the log lies below.
    private DeckJob Logs(int span, int[] numbers, DeckJob haul, DeckJob[] rails, DeckJob? before)
    {
        const int steps = 6;
        const float on = 0.12f;
        var (from, to) = (_work.Ends[span], _work.Ends[span + 1]);
        var length = to - from;
        DeckItem[] items = [.. numbers.Select(number => new DeckItem(DeckPart.Beams, span, number))];
        var lane = numbers[0] == 0 ? -0.66f : 0.66f;
        var first = Loaded(items[0], span, 0, FrontOf(span)).Tail.Z;
        var job = Job(span, items, new(lane, first - Arm), item => Loaded(item, span, 0, FrontOf(span)));
        job.Wait(haul);
        foreach (var rail in rails)
        {
            job.Wait(rail, _taken[rail] + 0.7f);
        }

        // At the end of the floor, the log rests on the last board, so the hands go down with the near end.
        DeckPose At(float x, float tail)
        {
            var left = from - tail;
            var most = MathF.Min(Hands - on, 0.22f * length);
            var hands = on + (most * MathF.Min(1, left / length));
            var way = Vector3.Normalize(new(0, on - hands, left >= length ? MathF.Sqrt((length * length) - (most * most)) : MathF.Max(left, 0.01f)));
            return new(new(x, hands, tail), new Vector3(x, hands, tail) + (way * length));
        }

        // A second log lies on the first one, near the middle.
        DeckPose[] Both(float x, float tail) => [.. items.Select((_, i) => At(x - (i * MathF.Sign(x) * 0.22f), tail).Moved(new(0, i * 0.06f, 0)))];
        job.Do(0.5f, DeckHands.Hold, Ahead, Both(lane, first));
        _taken[job] = job.Seconds;
        if (before is not null)
        {
            // The logs lie on the beam of the span before.
            job.Wait(before);
        }
        var end = from - 0.5f;
        for (var i = 1; i <= steps; i++)
        {
            var tail = first + ((end - first) * i / steps);
            job.Walk(new(lane, tail - Arm), DeckJob.Loaded, DeckHands.Hold, Ahead, Both(lane, tail));
        }
        DeckPose[] rest = [.. items.Select(Rest)];
        DeckPose[] Down(float tail) => [.. rest.Select(pose => At(pose.Tail.X, tail))];
        job.Walk(new(lane * 0.8f, end - Arm + 0.12f), DeckJob.Loaded, DeckHands.Hold, Ahead, Down(end + 0.1f), 0.3f);
        job.Do(0.35f, DeckHands.Down, Ahead, Down(from + 0.02f));
        job.Do(0.35f, DeckHands.Down, Ahead, rest);
        return job;
    }

    // Some boards on the shoulder. Each one goes down before the last one, and then the hammer nails them.
    private DeckJob Boards(int span, int first, int count, DeckJob[] logs, DeckJob? before)
    {
        DeckItem[] items = [.. Enumerable.Range(first, count).Select(i => new DeckItem(DeckPart.Floor, span, i))];
        var (from, step) = (_work.Ends[span], (_work.Ends[span + 1] - _work.Ends[span]) / _work.Boards(span));
        var front = FrontOf(span);
        var turn = first / BoardsAtOnce;
        var side = turn % 2 == 0 ? 1 : -1;

        // The third one stands behind the first one, with a place for the long boards between them.
        var feet = new Vector2(side * Lane, front - 1.2f - (turn / 2));
        var job = Job(span, items, feet, item => Loaded(item, span, 0, front));
        foreach (var log in logs)
        {
            // No log goes past the hands now.
            job.Wait(log, log.Seconds - 0.7f);
        }
        DeckPose Carried(int i, Vector2 feet) => new(
            new(feet.X - 0.2f, Shoulder + ((count - 1 - i) * 0.067f), feet.Y - 1.04f), new(feet.X - 0.2f, Shoulder + ((count - 1 - i) * 0.067f), feet.Y + 1.04f));
        DeckPose[] All(Func<int, DeckPose> at) => [.. Enumerable.Range(0, count).Select(at)];

        if (turn > 1)
        {
            job.Wait(_floors[turn - 2], _taken[_floors[turn - 2]] + 0.7f);
        }
        job.Do(0.6f, DeckHands.Shoulder, Ahead, All(i => Carried(i, feet)));
        _taken[job] = job.Seconds;
        job.Wait(logs);
        feet = new(side * Lane, from - 0.4f - (turn / 2 * 2.2f));
        job.Walk(feet, DeckJob.Loaded, DeckHands.Shoulder, Ahead, All(i => Carried(i, feet)));
        if (before is not null)
        {
            // The next boards come while the hammer still nails these ones.
            job.Wait(before, _laid[before]);
        }
        var edge = from + (first * step);
        var stand = side * 0.3f;
        feet = new(side * Lane, edge - 0.35f);
        job.Walk(feet, DeckJob.Loaded, DeckHands.Shoulder, Ahead, All(i => Carried(i, feet)));

        _away[job] = job.Seconds;

        // The boards that are not down yet lie across the arms.
        DeckPose Across(int i, int down) => new(
            new(-1.04f, 0.8f + ((count - 1 - i) * 0.067f), edge + 0.35f + (down * step)), new(1.04f, 0.8f + ((count - 1 - i) * 0.067f), edge + 0.35f + (down * step)));
        job.Walk(new(stand, edge - 0.35f), DeckJob.Loaded, DeckHands.Hold, Ahead, All(i => Across(i, 0)), 0.6f);
        for (var down = 1; down <= count; down++)
        {
            job.Walk(new(stand, edge - 0.35f + ((down - 1) * step)), DeckJob.Loaded, DeckHands.Hold, Ahead, All(i => i < down ? Rest(items[i]) : Across(i, down)), 0.22f);
        }
        _laid[job] = job.Seconds;
        job.Strike(DeckHands.Nail, new(stand, edge - 0.35f + ((count - 1) * step)), Ahead, 1, null);
        return job;
    }

    // The pile slides over the end of the floor with its foot first, stands up in the hands, and goes into the bed.
    private DeckJob Pile(DeckItem item, float to, List<DeckJob> floors)
    {
        const int steps = 8;
        var from = _work.Ends[item.Span];
        var rest = Rest(item);
        var side = MathF.Sign(rest.Tail.X);
        var lane = side * Lane;
        var front = FrontOf(item.Span);
        var start = Loaded(item, item.Span, 0, front);
        var job = Job(item.Span, [item], new(lane, start.Tail.Z - Arm), _ => start);
        foreach (var floor in floors)
        {
            // Nobody stands beside the load any more.
            job.Wait(floor, _away[floor]);
        }
        var tail = start.Tail.Z;
        var flat = MathF.Sqrt((LoadLength * LoadLength) - ((Hands - DeckPlaces.Radius) * (Hands - DeckPlaces.Radius)));
        DeckPose Flat(float z) => new(new(lane, Hands, z), new(lane, DeckPlaces.Radius, z + flat), side * 0.4f);
        job.Do(0.5f, DeckHands.Hold, Ahead, Flat(tail));
        _taken[job] = job.Seconds;

        // The foot waits before the new boards. Then it goes over them, and the last one carries the pile.
        var ready = from - 0.3f;
        job.Walk(new(lane, ready - flat - Arm), DeckJob.Loaded, DeckHands.Hold, Ahead, [Flat(ready - flat)]);
        job.Wait(floors[^1], _laid[floors[^1]]);
        if (side > 0)
        {
            // Two people never do the same thing at the same moment.
            job.Do(0.9f, DeckHands.Hold, Ahead, Flat(ready - flat));
        }
        var edge = new Vector3(lane, DeckPlaces.Radius, to + 0.17f);
        job.Walk(new(lane, edge.Z - flat - Arm), side > 0 ? DeckJob.Loaded : DeckJob.Loaded * 1.12f, DeckHands.Hold, Ahead, [Flat(edge.Z - flat)]);
        DeckPose Over(float behind, float turn)
        {
            var way = new Vector3(0, -MathF.Sin(turn), MathF.Cos(turn));
            return new(edge - (way * behind), edge + (way * (LoadLength - behind)), side * 0.4f);
        }

        var (near, lean) = (2.4f, MathF.Asin((Hands - DeckPlaces.Radius) / 2.4f));
        for (var i = 1; i <= steps; i++)
        {
            var behind = LoadLength + ((near - LoadLength) * i / steps);
            var turn = MathF.Asin((Hands - DeckPlaces.Radius) / behind);
            job.Walk(new(lane, edge.Z - (MathF.Cos(turn) * behind) - Arm), DeckJob.Loaded, DeckHands.Hold, Ahead, [Over(behind, turn)]);
        }

        // The hammer on the last board needs the same place.
        job.Wait(floors[^1]);

        // It stands on the bed of the river, and so much of it is still too high.
        var high = Math.Clamp(_bed(to) - DeckPlaces.Deep, 0.6f, 3.4f);
        for (var i = 1; i <= steps; i++)
        {
            var share = i / (float)steps;
            var turn = lean + (((MathF.PI / 2) - lean) * share);
            var hand = i == steps ? 0 : (Hands - DeckPlaces.Radius) / MathF.Tan(turn);

            // The top comes up over the place of the hands, so the person goes beside the pile.
            job.Walk(new(side * MathF.Max(0.34f, Lane - (0.38f * i)), edge.Z - hand - Arm), DeckJob.Loaded, DeckHands.Hold, Ahead, [Over(near + ((DeckPlaces.Top + high - DeckPlaces.Radius - near) * share), turn)], 0.16f);
        }
        DeckPose Standing(float over, float roll) => rest.Moved(new(0, over, 0)) with { Roll = side * roll };
        var spot = new Vector2(side * 0.38f, to - 0.25f);
        job.Walk(new(side * 0.36f, to - 0.25f), DeckJob.Loaded, DeckHands.Hold, Ahead, [Standing(high, 0.4f).Moved(new(0, 0, 0.17f))], 0.5f);
        job.Walk(spot, DeckJob.Loaded, DeckHands.Hold, new(side, 0), [Standing(high, 0.4f)], 0.4f);
        job.Strike(DeckHands.Hammer, spot, new(side, 0), Strokes, stroke => [Standing(high * (1 - MathF.Pow(stroke / (float)Strokes, 0.8f)), 0.4f * (1 - (stroke / (float)Strokes)))]);
        return job;
    }

    // The beam comes on the shoulder. It turns before the end of the floor, goes down, and comes back below the logs.
    private DeckJob Cap(DeckItem item, float to, DeckJob[] piles)
    {
        var rest = Rest(item);
        var front = FrontOf(item.Span);
        var start = Loaded(item, item.Span, 0, front);
        var middle = (start.Tail.Z + start.Front.Z) / 2;
        var job = Job(item.Span, [item], new(0.35f, middle), _ => start);
        foreach (var pile in piles)
        {
            // Both piles are out of the way.
            job.Wait(pile, _taken[pile] + 1);
        }
        DeckPose Carried(Vector2 feet) => new(new(feet.X - 0.2f, Shoulder, feet.Y - 1.45f), new(feet.X - 0.2f, Shoulder, feet.Y + 1.45f), MathF.PI);
        var feet = new Vector2(0.35f, middle);
        job.Do(0.6f, DeckHands.Shoulder, Ahead, Carried(feet));
        _taken[job] = job.Seconds;
        feet = new(0.1f, to - 2.3f);
        job.Walk(feet, DeckJob.Loaded, DeckHands.Shoulder, Ahead, [Carried(feet)]);
        job.Wait(piles);
        feet = new(0.1f, to - 0.2f);
        job.Walk(feet, DeckJob.Loaded, DeckHands.Shoulder, Ahead, [Carried(feet)]);
        job.Do(0.5f, DeckHands.Hold, Ahead, rest.Moved(new(0, 1.5f, 0.32f)) with { Roll = MathF.PI });
        job.Do(0.4f, DeckHands.Hold, Ahead, rest.Moved(new(0, 1.3f, 0.32f)));
        job.Do(0.5f, DeckHands.Down, Ahead, rest.Moved(new(0, 0, 0.32f)));
        job.Do(0.3f, DeckHands.Down, Ahead, rest);
        return job;
    }
}
