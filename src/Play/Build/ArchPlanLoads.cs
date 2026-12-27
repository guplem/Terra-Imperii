using System.Numerics;

namespace Terra.Play.Build;

// The stones on their sled, and in the arms of one person.
public sealed partial class ArchPlan
{
    private const float SledLength = 3.6f;
    private const float SledTop = 0.16f;
    private const float Highest = 1.7f;
    private const float OnBank = -1.2f;
    private const float Beside = 1.12f;
    private const float OnFloorAfter = 0.5f; // Seconds from the sled to the floor.

    // The way of the people who bring an empty sled home.
    private const float Outside = 1.3f;
    private const float Shoulder = 1.45f;

    // Sleds that come one behind the other, and go home before the next ones come.
    private const int Train = 2;
    private const float NextSled = SledLength + 0.9f;

    private readonly List<DeckJob> _returns = [];
    private DeckJob? _lastHaul;
    private float _lastFront;
    private int _train;
    private int _loads;

    /// <summary>What one person takes from the sled, and how it comes to its place.</summary>
    private sealed record Trip(ArchStone[] Stones, Func<IEnumerable<DeckJob>> Needs, Action<DeckJob, Trip> Lay)
    {
        /// <summary>The person stands so far beside the usual place, because the one before is still there.</summary>
        public float Aside { get; init; }
    }

    // As many trips as fit on one sled, and then the next sled.
    private void Bring(List<Trip> trips, Func<Trip, float> frontOf, IReadOnlyList<DeckJob> needs)
    {
        _train = 0;
        for (var first = 0; first < trips.Count; _train++)
        {
            var count = 1;
            var places = Pack(trips.GetRange(first, 1))!;
            while (first + count < trips.Count && Pack(trips.GetRange(first, count + 1)) is { } more)
            {
                (places, count) = (more, count + 1);
            }
            var load = trips.GetRange(first, count);
            Sled(load, places, frontOf(load[0]), needs);
            first += count;
        }
    }

    // The place of each stone over the tail of the sled, or null when they do not fit. The first trip lies on top.
    private static Dictionary<DeckItem, Vector3>? Pack(List<Trip> trips)
    {
        List<(float X, float Middle, float Length, float Wide, float Top)> stacks = [];
        Dictionary<DeckItem, Vector3> places = [];
        var (end, half) = (0.05f, 0);
        foreach (var stone in trips.SelectMany(trip => trip.Stones).Reverse())
        {
            var (wide, high, length) = (stone.Size.X, stone.Size.Y, stone.Size.Z);
            var isNarrow = wide <= 0.51f;
            var fits = -1;
            if (half == 1 && isNarrow && stacks[^1].Length >= length - 0.05f)
            {
                stacks.Add((0.27f, stacks[^1].Middle, stacks[^1].Length, 0.52f, SledTop));
                (fits, half) = (stacks.Count - 1, 0);
            }
            else if (end + length <= SledLength + (stacks.Count == 0 ? 1 : 0))
            {
                stacks.Add((isNarrow ? -0.27f : 0, end + (length / 2), length, isNarrow ? 0.52f : wide, SledTop));
                (fits, half) = (stacks.Count - 1, isNarrow ? 1 : 0);
                end += length + 0.03f;
            }
            else
            {
                // The lowest stack that is large enough.
                for (var i = 0; i < stacks.Count; i++)
                {
                    if (stacks[i].Length >= length - 0.05f && stacks[i].Wide >= wide - 0.05f && stacks[i].Top + high <= Highest && (fits < 0 || stacks[i].Top < stacks[fits].Top))
                    {
                        fits = i;
                    }
                }
            }
            if (fits < 0)
            {
                return null;
            }
            var place = stacks[fits];
            places[stone.Item] = new(place.X, place.Top + (high / 2), place.Middle);
            stacks[fits] = place with { Top = place.Top + high };
        }
        return places;
    }

    private void Sled(List<Trip> trips, Dictionary<DeckItem, Vector3> places, float front, IReadOnlyList<DeckJob> needs)
    {
        // A sled that would not reach the floor waits for the next group.
        _train = _lastFront - NextSled > OnBank ? _train : 0;
        var place = _train % Train;
        var waits = place == 0 ? _returns.ToArray() : [];
        front = place == 0 ? front : _lastFront - NextSled;
        if (place == 0)
        {
            _returns.Clear();
        }
        var sled = new DeckItem(DeckPart.Sled, 0, _loads);
        ArchStone[] stones = [.. trips.SelectMany(trip => trip.Stones)];
        DeckPose[] At(float x, float end) =>
        [
            new(new(x, 0, end - SledLength), new(x, 0, end)),
            .. stones.Select(stone => Lying(places[stone.Item] + new Vector3(x, 0, end - SledLength), stone.Size.Z / 2)),
        ];
        var middle = OnBank - (SledLength / 2);
        var start = At(_work.Store, OnBank);
        DeckItem[] items = [sled, .. stones.Select(stone => stone.Item)];
        var haul = Job(_loads++, items, new(_work.Store + 0.9f, middle), item => start[Array.IndexOf(items, item)]);
        (haul.IsHaul, haul.IsLoad) = (true, true);
        haul.Wait(needs);
        var before = _lastHaul;
        if (before is not null)
        {
            haul.Wait(before);
        }
        haul.Walk(new(0.9f, middle), 2, DeckHands.Hold, new(-1, 0), At(0, OnBank));
        haul.IsOutAt = haul.Seconds;
        haul.Walk(new(0.9f, OnBank + 0.3f), DeckJob.Fast, DeckHands.Free, null, null);
        haul.Walk(new(0, OnBank + 0.75f), DeckJob.Fast, DeckHands.Free, null, null);
        if (waits.Length > 0)
        {
            // The sled waits behind the other ones until they are empty.
            var wait = Math.Min(front, _lastFront) - SledLength - 1;
            if (wait > OnBank)
            {
                haul.Walk(new(0, wait + 0.75f), DeckJob.Loaded, DeckHands.Rope, Ahead, At(0, wait));
            }
            foreach (var other in waits)
            {
                haul.Wait(other, wait > OnBank ? Math.Min(other.Seconds, 1.2f) : other.Seconds);
            }
        }
        haul.Walk(new(0, front + 0.75f), DeckJob.Loaded, DeckHands.Rope, Ahead, At(0, front));
        haul.Walk(new(0.72f, front + 0.4f), DeckJob.Fast, DeckHands.Free, null, null);
        (_lastHaul, _lastFront) = (haul, front);
        Remember(haul);

        List<(DeckJob Job, float Moment)> taken = [];
        foreach (var trip in trips)
        {
            taken.Add(Take(trip, haul, taken));
        }

        // Nothing lies on the sled any more. It goes home on a shoulder, on its edge.
        var empty = Job(haul.Load, [sled], new(-Outside, front - (SledLength / 2)), item => _now[item]);
        empty.Wait(haul);
        foreach (var (job, moment) in taken)
        {
            empty.Wait(job, moment);
        }
        DeckPose Edge(Vector2 feet) => new(new(feet.X - 0.12f, Shoulder, feet.Y - (SledLength / 2)), new(feet.X - 0.12f, Shoulder, feet.Y + (SledLength / 2)), MathF.PI / 2);
        var feet = new Vector2(-Outside, front - (SledLength / 2));
        empty.Do(0.7f, DeckHands.Shoulder, Back, Edge(feet));
        var home = new Vector2(-Outside, Math.Min(feet.Y, -3));
        empty.Walk(home, DeckJob.Loaded, DeckHands.Shoulder, Back, [Edge(home)]);
        home = new(_work.Store + 0.9f, home.Y);
        empty.Walk(home, DeckJob.Loaded, DeckHands.Shoulder, new(-1, 0), [Edge(home)]);
        if (home.Y < middle)
        {
            home = home with { Y = middle };
            empty.Walk(home, DeckJob.Loaded, DeckHands.Shoulder, Ahead, [Edge(home)]);
        }
        empty.Do(0.6f, DeckHands.Down, new(-1, 0), new DeckPose(new(_work.Store, 0, middle - (SledLength / 2)), new(_work.Store, 0, middle + (SledLength / 2))));
        _returns.Add(empty);
        Remember(empty);
    }

    private (DeckJob Job, float Moment) Take(Trip trip, DeckJob haul, List<(DeckJob Job, float Moment)> taken)
    {
        var target = trip.Stones.Sum(stone => stone.Middle.X);
        var side = target < 0 ? -1 : 1;
        var along = trip.Stones.Average(stone => (_now[stone.Item].Tail.Z + _now[stone.Item].Front.Z) / 2);
        var feet = new Vector2(side * Beside, along);
        var job = Job(haul.Load, [.. trip.Stones.Select(stone => stone.Item)], feet, item => _now[item]);
        job.Wait(haul);
        job.Wait(trip.Needs());

        // Somebody takes the stones that lie on these ones first.
        foreach (var (other, moment) in taken.Where(item => item.Job.Items.Any(above => trip.Stones.Any(stone => LiesOn(_first[above], _first[stone.Item])))))
        {
            job.Wait(other, moment);
        }
        job.Do(0.5f, DeckHands.Arms, new(-side, 0), InArms(trip.Stones, feet, new(-side, 0), 0));
        var lifted = job.Seconds;
        trip.Lay(job, trip);
        Remember(job);
        foreach (var stone in trip.Stones)
        {
            _lays[stone.Item] = job;
        }
        return (job, lifted + OnFloorAfter);
    }

    // The place of each thing on its sled.
    private readonly Dictionary<DeckItem, DeckPose> _first = [];

    private static bool LiesOn(DeckPose above, DeckPose below) => above.Tail.Y > below.Tail.Y + 0.02f && Math.Abs(above.Tail.X - below.Tail.X) < 0.4f
        && above.Tail.Z < below.Front.Z - 0.02f && above.Front.Z > below.Tail.Z + 0.02f;

    // The stones lie on each other, the largest one below.
    private static DeckPose[] Stack(ArchStone[] stones, Vector2 at, float low)
    {
        List<DeckPose> poses = [];
        foreach (var stone in stones)
        {
            poses.Add(Lying(new(at.X, low + (stone.Size.Y / 2), at.Y), stone.Size.Z / 2));
            low += stone.Size.Y;
        }
        return [.. poses];
    }

    // For the moment in which somebody takes them from the sled.
    private static DeckPose[] InArms(ArchStone[] stones, Vector2 feet, Vector2 face, float lift) => Stack(stones, feet + (face * Arm), 0.72f + lift);

    // Nobody can carry such a block, so it goes over the floor before the person who pushes it.
    private static DeckPose[] Before(ArchStone[] stones, Vector2 feet, Vector2 face, float lift)
    {
        var size = stones.Aggregate(Vector3.Zero, (most, stone) => Vector3.Max(most, stone.Size));
        return Stack(stones, feet + (face * (0.32f + (Math.Abs(face.X) > 0.5f ? size.X / 2 : size.Z / 2))), lift + 0.02f);
    }

    // From the sled to the place where the stones go down.
    private void Carry(DeckJob job, ArchStone[] stones, Vector2 to, Vector2 face)
    {
        var here = job.End;
        job.Do(OnFloorAfter, DeckHands.Arms, Ahead, Before(stones, here, Ahead, Lift(here.Y)));
        var lifted = job.Seconds;

        // On the logs, the blocks go in the middle, so nobody at the edge is in the way.
        var gate = _stage is { } tail ? Math.Min(tail + 0.3f, to.Y) : to.Y;
        foreach (var feet in (Vector2[])[new(_stage is null ? MathF.Sign(here.X) * Beside : 0, gate), new(to.X, to.Y)])
        {
            if (Vector2.Distance(job.End, feet) > 0.05f)
            {
                job.Walk(feet, DeckJob.Loaded, DeckHands.Arms, Ahead, Before(stones, feet, Ahead, Lift(feet.Y)));
            }
        }
        if (face != Ahead)
        {
            job.Do(0.25f, DeckHands.Arms, face, Before(stones, to, face, Lift(to.Y)));
        }
        job.OnFloor = (lifted, lifted + OnFloorAfter, job.Seconds);
    }

    private void Remember(DeckJob job)
    {
        for (var i = 0; i < job.Items.Count; i++)
        {
            _now[job.Items[i]] = job.PoseAt(i, job.Seconds);
            if (job.IsLoad)
            {
                _first[job.Items[i]] = _now[job.Items[i]];
            }
        }
    }
}
