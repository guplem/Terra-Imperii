using System.Numerics;
using Terra.Sim.Buildings;

namespace Terra.Play.Build;

/// <summary>
/// The people on a bridge that they build or take down, and each thing in their hands. The rules only know how much of the
/// work is done, so the screen gives the crew that much time. Nothing moves without a person who holds it.
/// </summary>
public sealed partial class DeckCrew
{
    private const float Longest = 0.1f;

    // The people walk back to this place on the bank before they leave.
    private const float Bank = 0.6f;

    private readonly bool _isDown;
    private readonly DeckState _state;

    // The jobs that move each thing, in their order. A copy only reads them.
    private readonly Dictionary<DeckItem, List<(DeckJob Job, int Index)>> _of;
    private readonly SortedDictionary<int, DeckWorker> _people = [];
    private readonly DeckWork _work;
    private bool _hasPiles;

    /// <param name="work">The parts of the bridge.</param>
    /// <param name="isDown">People take it down.</param>
    /// <param name="bed">The height of the ground below a place of the floor.</param>
    public DeckCrew(DeckWork work, bool isDown, Func<float, float>? bed = null)
        : this(work, isDown, DeckPlan.Of(work, bed), [])
    {
    }

    private DeckCrew(DeckWork work, bool isDown, DeckPlan plan, Dictionary<DeckItem, List<(DeckJob Job, int Index)>> of)
    {
        (_work, _isDown, Plan, _of) = (work, isDown, plan, of);
        _state = new(plan, isDown);
        if (of.Count > 0)
        {
            return;
        }
        foreach (var job in plan.Jobs)
        {
            for (var i = 0; i < job.Items.Count; i++)
            {
                if (!of.TryGetValue(job.Items[i], out var jobs))
                {
                    of[job.Items[i]] = jobs = [];
                }
                jobs.Add((job, i));
            }
        }
    }

    public DeckPlan Plan { get; }
    public IReadOnlyList<DeckItem> Items => Plan.Items;

    public IReadOnlyCollection<int> People => _people.Keys;

    /// <summary>Somebody is here and does not leave.</summary>
    public bool HasWorkers => _people.Values.Any(worker => !worker.Leaves);

    public bool IsDone => Array.TrueForAll(_state.IsDone, done => done);

    /// <summary>The far end of the last board that lies, in metres. People can walk up to it.</summary>
    public float FloorTo => Plan.FloorTo(IsPlaced, PoseOf);

    /// <summary>Where a person is and what the hands do.</summary>
    public DeckBody At(int person)
    {
        var worker = _people[person];
        return worker.Body with { Feet = worker.Feet + worker.Reach + worker.Room };
    }

    /// <summary>Somebody comes to work, from a place on the bank or on the floor. The size is a part of the usual height.</summary>
    public void Join(int person, Vector2 feet, float size = 1)
    {
        if (_people.TryGetValue(person, out var known))
        {
            _left = known.Leaves ? null : _left;
            known.Leaves = false;
            return;
        }
        _people[person] = new() { Number = person, Size = size, Feet = feet };
        _left = null;
    }

    /// <summary>Somebody has another task. The person first finishes the own piece, and then walks to the bank.</summary>
    public void Leave(int person)
    {
        if (_people.TryGetValue(person, out var worker) && !worker.Leaves)
        {
            worker.Leaves = true;
            _left = null;
        }
    }

    /// <summary>This person is gone, or the player takes the body. So the piece goes back to where it was.</summary>
    public void Drop(int person)
    {
        if (_people.Remove(person, out var worker))
        {
            _state.Release(worker);
            _left = null;
        }
    }

    /// <summary>The work is over before its end. Each person takes the own piece back, and walks to the bank.</summary>
    public void Abandon()
    {
        foreach (var worker in _people.Values)
        {
            worker.Leaves = true;
            TurnBack(worker);
        }
        _left = null;
    }

    /// <summary>Where a thing is, or null when it is still in the wood on the bank.</summary>
    public DeckPose? PoseOf(DeckItem item)
    {
        var jobs = _of[item];
        for (var i = jobs.Count - 1; i >= 0; i--)
        {
            var (job, index) = jobs[i];
            var at = _state.At[job.Number];
            if (at >= job.Seconds && i == jobs.Count - 1)
            {
                return Plan.IsLoose(item) ? null : Plan.Rest(item);
            }
            if (at > 0)
            {
                return job.IsHaul ? job.PoseAt(index, at) : DeckHold.Lower(job.PoseAt(index, at), _people.GetValueOrDefault(_state.Holder[job.Number])?.Size ?? 1);
            }
        }
        return _state.IsOut(jobs[0].Job) ? jobs[0].Job.PoseAt(jobs[0].Index, 0) : null;
    }

    /// <summary>The thing is at its last place, also while somebody still nails it. Nobody lays a stone that is in the ground.</summary>
    public bool IsPlaced(DeckItem item) => !_of.TryGetValue(item, out var jobs) || (jobs[^1] is var (job, index) && _state.At[job.Number] >= job.RestsAt(index));

    /// <summary>The thing is on its way now.</summary>
    public bool IsMoving(DeckItem item) => HolderOf(item) != 0;

    public bool Holds(int person, DeckItem item) => HolderOf(item) == person;

    /// <summary>The front of the load that somebody pulls now, or null.</summary>
    public (Vector3 Left, Vector3 Right)? RopeOf(int person)
    {
        if (!_people.TryGetValue(person, out var worker) || worker.Job is not { IsHaul: true } job || worker.Body.Hands != DeckHands.Rope)
        {
            return null;
        }
        return job.Ropes(_state.At[job.Number]);
    }

    /// <summary>The things that this person holds on ropes beside the floor.</summary>
    public IReadOnlyList<DeckPose> HangingFrom(int person) =>
        _people.TryGetValue(person, out var worker) && worker is { Job: { } job, IsOnTheWay: false, Body.Hands: DeckHands.Lower }
            ? [.. Enumerable.Range(0, job.Items.Count).Select(i => job.PoseAt(i, _state.At[job.Number]))] : [];

    private int HolderOf(DeckItem item)
    {
        var jobs = _of[item];
        for (var i = jobs.Count - 1; i >= 0; i--)
        {
            var number = jobs[i].Job.Number;
            if (_state.Holder[number] != 0 || _state.At[number] > 0)
            {
                return _state.Holder[number];
            }
        }
        return 0;
    }

    private void Step(float work, float real)
    {
        var hasPiles = _people.Values.Any(worker => worker.Job is { } job && _state.Holder[job.Number] != 0 && job.Items[0].Part == DeckPart.Piles && (_state.LimitOf(job) != _state.At[job.Number] || _state.At[job.Number] > 0));
        if (hasPiles != _hasPiles)
        {
            _hasPiles = hasPiles;
            foreach (var worker in _people.Values)
            {
                worker.Turn(hasPiles);
            }
        }
        foreach (var (person, worker) in _people.ToArray())
        {
            Move(person, worker, worker.Leaves ? real : work);
            worker.Stretch(worker.Leaves ? real : work);
        }

        if (_work.Style == DeckStyle.Arches)
        {
            foreach (var worker in _people.Values)
            {
                worker.MakeRoom(_people.Values, Math.Max(work, real));
            }
        }

        // Somebody left the work, and now each one waits for that piece: the last one takes the own piece back.
        if ((work > 0 || !HasWorkers) && !IsDone && _people.Count > 0 && _people.Values.All(IsStuck)
            && _people.Values.Where(worker => worker.Job is not null).MaxBy(worker => worker.Job!.Number) is { } last)
        {
            TurnBack(last);
        }
    }

    // Somebody who still walks to a thing, or who has a rope, only lets it go.
    private void TurnBack(DeckWorker worker)
    {
        worker.Returns = worker.Job is { IsHaul: false } && !worker.IsOnTheWay;
        if (worker.Job is { } job && !worker.Returns)
        {
            (worker.Job, _state.Holder[job.Number]) = (null, 0);
        }
    }

    private void Move(int person, DeckWorker worker, float seconds)
    {
        // Each turn ends a walk or a job, so a few turns are enough for a short time.
        for (var turn = 0; turn < 6 && seconds > 0; turn++)
        {
            if (worker.IsOnTheWay)
            {
                seconds = worker.Walk(seconds, _people.Values);
                continue;
            }
            if (worker.Job is not { } job)
            {
                if (worker.Leaves)
                {
                    if (worker.Feet.Y <= Bank + 0.01f)
                    {
                        _people.Remove(person);
                        return;
                    }
                    worker.Go(new(0, Bank), _hasPiles);
                    continue;
                }
                job = _state.Next(worker, _people.Values);
                if (job is null)
                {
                    var spot = Rest(person, worker);
                    worker.Spot = spot;
                    worker.Body = new(default, new(0, 1), DeckHands.Free, null);
                    if (Vector2.Distance(spot, worker.Feet) < 0.05f)
                    {
                        return;
                    }
                    worker.Go(spot, _hasPiles);
                    continue;
                }
                (worker.Job, worker.Spot, _state.Holder[job.Number]) = (job, null, person);
                worker.Go(job.BodyAt(_state.At[job.Number]).Feet, _hasPiles);
                continue;
            }
            var left = Work(worker, job, seconds);
            if (left == seconds)
            {
                return;
            }
            seconds = left;
        }
    }

    // Does a part of the job, and gives the seconds that are left.
    private float Work(DeckWorker worker, DeckJob job, float seconds)
    {
        var isBack = _isDown != worker.Returns;
        var (at, end) = (_state.At[job.Number], worker.Returns ? _state.StartOf(job) : _state.LimitOf(job));
        var step = Math.Min(seconds, isBack ? at - end : end - at);
        if (worker.Returns && step <= 0)
        {
            _state.Release(worker);
            return seconds - 0.001f;
        }
        if (step <= 0)
        {
            (worker.Body, worker.Going) = (worker.Body with { Beat = null }, default);
            if (job.IsHaul)
            {
                // The load can lie on the floor until somebody takes the rope again, so the person does something else.
                (worker.Job, _state.Holder[job.Number]) = (null, 0);
                return seconds - 0.001f;
            }
            return seconds;
        }
        if (job is { IsHaul: true, IsLoad: false })
        {
            var tail = job.PoseAt(0, at).Tail.Z;
            var way = job.PoseAt(0, isBack ? at - step : at + step).Tail.Z - tail;
            foreach (var other in _people.Values.Where(other => other != worker))
            {
                other.Ride(tail, tail + ArchPlan.StageLength, way);
            }
        }
        _state.At[job.Number] = at = isBack ? at - step : at + step;
        var body = job.BodyAt(at);
        worker.Body = isBack ? DeckWorker.Backwards(body, job) : body;
        (worker.Going, worker.Feet) = (body.Feet - worker.Feet, body.Feet);
        if (at == _state.GoalOf(job) && !worker.Returns)
        {
            (_state.IsDone[job.Number], worker.Job, _state.Holder[job.Number]) = (true, null, 0);
            worker.Body = worker.Body with { Hands = DeckHands.Free, Beat = null };
        }
        return seconds - step;
    }

    // A person with no job waits too, when there is no other one.
    private bool IsStuck(DeckWorker worker) => !worker.IsOnTheWay && !worker.Returns
        && (worker.Job is { } job ? !_state.CanGoOn(job) : !worker.Leaves && _state.Next(worker, _people.Values) is null);

    // A place where nobody works now: near the end of the floor, before the load, or on the bank.
    private Vector2 Rest(int person, DeckWorker worker)
    {
        // Nobody waits on boards that somebody takes away.
        var floor = Plan.FloorTo(item => IsPlaced(item) && (!_isDown || _state.Holder[_of[item][^1].Job.Number] == 0), PoseOf);
        return DeckSpots.Free(Plan, floor, _hasPiles || _isDown, person, worker, _people);
    }
}
