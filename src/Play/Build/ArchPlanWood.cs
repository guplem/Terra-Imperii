using System.Numerics;

namespace Terra.Play.Build;

// The wood that people need only during the work: the floor of logs, the forms below the arches, and the rubble in baskets.
public sealed partial class ArchPlan
{
    /// <summary>The length of the floor of logs.</summary>
    public const float StageLength = 13;

    // The joints of the logs do not lie side by side, so the floor is one strong thing.
    private const float LongLog = 8;
    private const int Logs = 8;
    private const int Boards = 8;
    private const float Over = 0.9f;
    private const float FrameOut = 3.9f;

    // The floor of logs lies here on the bank while people put it together.
    private const float Yard = -0.6f;

    private static DeckItem StageLog(int number) => new(DeckPart.Stage, 0, number);

    private static readonly DeckItem[] StageItems = [.. Enumerable.Range(0, Logs + Boards).Select(StageLog)];

    /// <summary>The near end of one thing of the floor: to the side, and along.</summary>
    public static Vector2 InStage(int number) => StagePose(number, StageLength).Tail is var tail ? new(tail.X, tail.Z) : default;

    // Four logs lie side by side, and four more go on from their ends. Eight groups of boards lie on them.
    private static DeckPose StagePose(int number, float front)
    {
        const float low = -0.06f; // The road is not there yet.
        var tail = front - StageLength;
        if (number < Logs)
        {
            var x = (number % 4) switch { 0 => -0.8f, 1 => -0.27f, 2 => 0.27f, _ => 0.8f };
            var joint = number % 4 is 0 or 3 ? LongLog : StageLength - LongLog;
            return number < 4 ? new(new(x, low, tail), new(x, low, tail + joint)) : new(new(x, low, tail + joint), new(x, low, front));
        }
        var (at, size) = (tail + ((number - Logs) * StageLength / Boards), StageLength / Boards);
        return new(new(0, low, at), new(0, low, at + size));
    }

    // From the wood on the bank. The boards of a group lie on the shoulder as one.
    private DeckJob[] Assemble(DeckJob[] needs)
    {
        DeckJob[] logs = [.. Enumerable.Range(0, Logs / 2).Select(i => Fetch([StageLog(i * 2), StageLog((i * 2) + 1)], needs, i))];
        return [.. Enumerable.Range(0, Boards).Select(i => Fetch([StageLog(Logs + i)], logs, i))];
    }

    // Two people of one pair of logs stand on different sides, and nobody takes the wood at the place of another one.
    private Vector2 AtStack(int number) => new(_work.Store + 0.8f, -2.4f - (number % 4 * 0.6f));

    private static Vector2 AtStage(float along, int number) => new(number % 2 == 0 ? -1.9f : 1.9f, along);

    private DeckJob Fetch(DeckItem[] items, DeckJob[] needs, int number)
    {
        DeckPose[] rests = [.. items.Select(item => StagePose(item.Number, Yard))];
        var along = (rests[0].Tail.Z + rests[0].Front.Z) / 2;
        var (at, goal) = (AtStack(number), AtStage(along, number));
        var side = new Vector2(-MathF.Sign(goal.X), 0);
        var stack = new Vector3(_work.Store, 0.4f, at.Y);
        DeckPose Near(int i, Vector3 at) => rests[i].Moved(at - new Vector3(rests[0].Tail.X, 0, along));
        var job = Job(0, items, at, item => Near(Array.IndexOf(items, item), stack));
        job.Wait(needs);
        DeckPose[] Held(Vector2 feet) => [.. items.Select((_, i) => Near(i, new(feet.X, 0.9f, feet.Y)))];
        job.Do(0.5f, DeckHands.Hold, new(-1, 0), Held(job.End - new Vector2(0.5f, 0)));
        if (goal.X > 0)
        {
            // Around the end of the logs, not over them.
            var around = new Vector2(goal.X, 0.2f + Yard);
            job.Walk(around, DeckJob.Loaded, DeckHands.Hold, side, Held(around + (side * 0.5f)));
        }
        job.Walk(goal, DeckJob.Loaded, DeckHands.Hold, side, Held(goal + (side * 0.5f)));
        job.Do(0.6f, DeckHands.Hold, side, [.. rests.Select(rest => rest.Moved(new(0, 0.3f, 0)))]);
        job.Do(0.3f, DeckHands.Down, side, rests);
        Remember(job);
        return job;
    }

    // The end of the logs goes out over the water, as long as more than half of the weight is behind.
    private DeckJob Push(int span, DeckJob[] before)
    {
        var from = _stage is { } old ? old + StageLength : Yard;
        var to = _work.Ends[span + 1] + Over;
        var job = Job(0, StageItems, new(0, from - StageLength - 0.4f), item => _now[item]);
        job.IsHaul = true;
        job.Wait(before);
        Slide(job, from, to, Ahead);
        Remember(job);
        _stage = to - StageLength;
        return job;
    }

    private static void Slide(DeckJob job, float from, float to, Vector2 face)
    {
        // Short steps, because the bridge is not flat.
        var steps = (int)MathF.Ceiling(MathF.Abs(to - from));
        for (var i = 1; i <= steps; i++)
        {
            var front = from + ((to - from) * i / steps);
            job.Walk(new(0, front - StageLength - 0.4f), 1.6f, DeckHands.Hold, face, [.. StageItems.Select(item => StagePose(item.Number, front))]);
        }
    }

    // Four frames hang side by side below the new arch. Each one that was outside is inside at the next arch.
    private DeckJob[] Hang(int span, DeckJob[] needs)
    {
        List<DeckJob> jobs = [];
        for (var order = 0; order < 2; order++)
        {
            for (var side = 0; side < 2; side++)
            {
                var frame = new DeckItem(DeckPart.Centre, 0, (side * 2) + ((span + order) % 2));
                var job = span == 1 ? BringFrame(frame, side) : MoveFrame(frame, side, span);
                job.Wait(needs);
                if (order == 1)
                {
                    job.Wait(jobs[side]);
                }
                var at = new Vector3(((side * 2) - 1) * (order == 0 ? 0.53f : 1.59f), 0, _work.Ends[span]);
                ComeIn(job, (side * 2) - 1, at);
                Remember(job);
                jobs.Add(job);
            }
        }
        return [.. jobs];
    }

    // All arches of one bridge have the same length.
    private DeckPose Frame(Vector3 at) => new(at, at + new Vector3(0, 0, _work.Ends[2] - _work.Ends[1]));

    private float MiddleOf(int span) => (_work.Ends[span] + _work.Ends[span + 1]) / 2;

    // It rides on the shoulder, with its foot over the head of the others.
    private DeckPose OnShoulder(Vector2 feet, float half) => Frame(new(feet.X, 1.9f - ArchStones.Spring, feet.Y - half));

    private DeckJob BringFrame(DeckItem frame, int side)
    {
        var half = MiddleOf(1) - _work.Ends[1];
        var start = new Vector2(_work.Store, -3);
        var job = Job(0, [frame], start, _ => Frame(new(start.X, -ArchStones.Spring, start.Y - half)));
        WaitToHang(job);
        job.Do(0.8f, DeckHands.Shoulder, Ahead, OnShoulder(start, half));
        var lane = ((side * 2) - 1) * Lane;
        foreach (var feet in (Vector2[])[new(lane, -2), new(lane, MiddleOf(1))])
        {
            job.Walk(feet, DeckJob.Loaded, DeckHands.Shoulder, Ahead, [OnShoulder(feet, half)]);
        }
        var face = new Vector2((side * 2) - 1, 0);
        job.Do(1, DeckHands.Lower, face, Frame(new(face.X * FrameOut, 1.9f - ArchStones.Spring, _work.Ends[1])));
        return job;
    }

    // Each one waits before it takes the frame, so nobody holds one in the air for long.
    private void WaitToHang(DeckJob job)
    {
        foreach (var empty in _returns)
        {
            job.Wait(empty, Math.Min(1, empty.Seconds));
        }
    }

    // The frame goes down a little to come free, out to the side, along the bridge, and in below the next arch.
    private DeckJob MoveFrame(DeckItem frame, int side, int span)
    {
        var way = (side * 2) - 1;
        var job = GoOut(frame, way, span - 1);
        var feet = new Vector2(way * 0.75f, MiddleOf(span));
        job.Walk(feet, 1.8f, DeckHands.Lower, new(way, 0), [Frame(new(way * FrameOut, -0.15f, _work.Ends[span]))]);
        return job;
    }

    private DeckJob GoOut(DeckItem frame, int way, int span)
    {
        var job = Job(0, [frame], new(way * 0.75f, MiddleOf(span)), item => _now[item]);
        var at = _now[frame].Tail;
        job.Do(0.4f, DeckHands.Lower, new(way, 0), Frame(at with { Y = -0.15f }));
        job.Do(1.4f, DeckHands.Lower, new(way, 0), Frame(new(way * FrameOut, -0.15f, at.Z)));
        return job;
    }

    private void ComeIn(DeckJob job, int way, Vector3 at)
    {
        job.Do(1.4f, DeckHands.Lower, new(way, 0), Frame(new(way * FrameOut, -0.15f, at.Z)));
        job.Do(1.4f, DeckHands.Lower, new(way, 0), Frame(at with { Y = -0.15f }));
        job.Do(0.4f, DeckHands.Lower, new(way, 0), Frame(at));
    }

    // After the last arch, all the wood goes home.
    private void Clear()
    {
        var before = Ends();
        var span = _work.Spans - 2;
        var half = MiddleOf(span) - _work.Ends[span];
        List<DeckJob> home = [];
        foreach (var frame in _now.Keys.Where(item => item.Part == DeckPart.Centre).OrderByDescending(item => Math.Abs(_now[item].Tail.X)).ToArray())
        {
            var way = MathF.Sign(_now[frame].Tail.X);
            var job = GoOut(frame, way, span);
            job.Wait(before);
            if (home.Count >= 2)
            {
                job.Wait(home.Where(other => MathF.Sign(other.Start.X) == way));
            }
            job.Do(1.6f, DeckHands.Lower, new(way, 0), Frame(new(way * FrameOut, 1.9f - ArchStones.Spring, _work.Ends[span])));
            var feet = job.End with { X = way * Lane };
            job.Walk(feet, DeckJob.Loaded, DeckHands.Shoulder, Back, [OnShoulder(feet, half)], 1);
            foreach (var to in (Vector2[])[new(feet.X, -2), new(_work.Store, -3)])
            {
                job.Walk(to, DeckJob.Loaded, DeckHands.Shoulder, Back, [OnShoulder(to, half)]);
            }
            job.Do(0.8f, DeckHands.Down, Back, Frame(new(_work.Store, -ArchStones.Spring, -3 - half)));
            Remember(job);
            home.Add(job);
        }
        var front = _stage!.Value + StageLength;
        var pull = Job(0, StageItems, new(0, front - StageLength - 0.4f), item => _now[item]);
        pull.IsHaul = true;
        pull.Wait(home);
        Slide(pull, front, Yard, Ahead);
        Remember(pull);
        _stage = null;
        for (var i = StageItems.Length - 1; i >= Logs; i--)
        {
            _ = TakeHome([StageItems[i]], [pull], i);
        }
        DeckJob[] boards = [.. Work.TakeLast(Boards)];
        for (var i = 0; i < Logs; i += 2)
        {
            _ = TakeHome([StageItems[i], StageItems[i + 1]], boards, i / 2);
        }
    }

    private DeckJob TakeHome(DeckItem[] items, DeckJob[] needs, int number)
    {
        DeckPose[] now = [.. items.Select(item => _now[item])];
        var along = (now[0].Tail.Z + now[0].Front.Z) / 2;
        var start = AtStage(along, number);
        var side = new Vector2(-MathF.Sign(start.X), 0);
        var job = Job(0, items, start, item => _now[item]);
        job.Wait(needs);
        DeckPose[] Held(Vector2 at) => [.. now.Select(pose => pose.Moved(new(at.X - now[0].Tail.X, 0.8f, at.Y - along)))];
        job.Do(0.6f, DeckHands.Hold, side, Held(start + (side * 0.5f)));
        Vector2[] path = start.X > 0 ? [start with { Y = 0.2f + Yard }, AtStack(number)] : [AtStack(number)];
        foreach (var feet in path)
        {
            job.Walk(feet, DeckJob.Loaded, DeckHands.Hold, new(-1, 0), Held(feet - new Vector2(0.5f, 0)));
        }
        job.Do(0.5f, DeckHands.Down, new(-1, 0), [.. Held(new(_work.Store, AtStack(number).Y)).Select(pose => pose.Moved(new(0, -0.5f, 0)))]);
        Remember(job);
        return job;
    }

    // The rubble comes in baskets, and its heap goes up while somebody pours. Before that, it is below the stones.
    private void Pour(int span)
    {
        ArchStone[] heaps = StonesOf(DeckPart.Fill, span);
        foreach (var (trip, i) in heaps.OrderBy(heap => heap.Middle.Z).Chunk(2).Select((trip, i) => (trip, i)))
        {
            var way = i % 2 == 0 ? 1 : -1;
            var feet = new Vector2(_work.Store + 0.9f, -1 - (i * 0.5f));
            var job = Job(0, [.. trip.Select(heap => heap.Item)], feet, item => Sunk(_stones[item]));
            job.Wait(Below(span).Concat(Laid(DeckPart.Wall, span)).Concat(Laid(DeckPart.Band, span)).Distinct());
            var along = trip.Average(heap => heap.Middle.Z);
            Vector2[] path = [new(way * Lane, -2), new(way * 0.8f, along)];
            foreach (var to in path)
            {
                job.Walk(to, DeckJob.Loaded, DeckHands.Basket, null, null);
            }
            job.Do(2, DeckHands.Basket, new(way, 0), [.. trip.Select(heap => heap.Rest)]);
            foreach (var to in (Vector2[])[path[0], feet])
            {
                job.Walk(to, DeckJob.Fast, DeckHands.Empty, null, null);
            }
            Remember(job);
            foreach (var heap in trip)
            {
                _lays[heap.Item] = job;
            }
        }
    }

    // It follows the back of the arch, so that nobody sees it from below. On the bank, it is in the ground.
    private DeckPose Sunk(ArchStone heap)
    {
        float High(float along)
        {
            if (_work.IsRamp(heap.Item.Span))
            {
                return Math.Min(_bed(along) - 0.2f, -0.5f);
            }
            var from = _work.Ends[heap.Item.Span];
            var local = ((along - from) * ArchStones.Arch / (_work.Ends[heap.Item.Span + 1] - from)) - (ArchStones.Arch / 2);
            return Math.Abs(local) < 2.7f ? ArchStones.Spring + MathF.Sqrt((2.7f * 2.7f) - (local * local)) - 0.2f : ArchStones.Spring;
        }
        var (tail, front) = (heap.Rest.Tail, heap.Rest.Front);
        return new(tail with { Y = Math.Min(High(tail.Z), tail.Y) }, front with { Y = Math.Min(High(front.Z), front.Y) });
    }
}
