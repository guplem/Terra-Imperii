using System.Numerics;

namespace Terra.Play.Build;

/// <summary>How far each job of a bridge is, and who does it.</summary>
internal sealed class DeckState
{
    // For each job, the jobs that wait for it.
    private readonly List<(DeckJob By, DeckWait Wait)>[] _waiting;
    private readonly DeckJob[] _hauls;
    private readonly DeckPlan _plan;
    private readonly bool _isDown;

    // So many jobs that nobody has can one person think about.
    private const int Farthest = 60;

    // All jobs before this one are done, in the order of the work.
    private int _first;

    public DeckState(DeckPlan plan, bool isDown)
    {
        (_plan, _isDown) = (plan, isDown);
        At = [.. plan.Jobs.Select(job => isDown ? job.Seconds : 0)];
        (IsDone, Holder) = (new bool[plan.Jobs.Count], new int[plan.Jobs.Count]);
        _hauls = [.. plan.Jobs.Where(job => job.IsLoad).OrderBy(job => job.Load)];
        _waiting = [.. plan.Jobs.Select(_ => new List<(DeckJob, DeckWait)>())];
        foreach (var job in plan.Jobs)
        {
            foreach (var wait in job.Waits)
            {
                _waiting[wait.Other.Number].Add((job, wait));
            }
        }
    }

    /// <summary>The moment of each job.</summary>
    public float[] At { get; }

    public bool[] IsDone { get; }

    /// <summary>The person at each job, or 0.</summary>
    public int[] Holder { get; }

    public void CopyTo(DeckState other)
    {
        At.CopyTo(other.At, 0);
        IsDone.CopyTo(other.IsDone, 0);
        Holder.CopyTo(other.Holder, 0);
    }

    public float GoalOf(DeckJob job) => _isDown ? 0 : job.Seconds;

    public float StartOf(DeckJob job) => _isDown ? job.Seconds
        : job.OnFloor is { } floor && At[job.Number] > floor.Leaves ? Math.Clamp(At[job.Number], floor.From, floor.To) : 0;

    /// <summary>How far the job can go now. Backwards, a job first needs that the others gave back what they waited for.</summary>
    public float LimitOf(DeckJob job) => _isDown
        ? _waiting[job.Number].Where(pair => At[pair.By.Number] > pair.Wait.From).Select(pair => pair.Wait.Moment).Append(0).Max()
        : job.Waits.Where(wait => At[wait.Other.Number] < wait.Moment).Select(wait => wait.From).Append(job.Seconds).Min();

    /// <summary>
    /// The limit can come before the moment of the job, when the player took away the person who did the job before it.
    /// </summary>
    public bool CanGoOn(DeckJob job) => _isDown ? LimitOf(job) < At[job.Number] : LimitOf(job) > At[job.Number];

    /// <summary>Each job is done, and nobody has one.</summary>
    public void Finish()
    {
        foreach (var job in _plan.Jobs)
        {
            (At[job.Number], IsDone[job.Number], Holder[job.Number]) = (GoalOf(job), true, 0);
        }
    }

    /// <summary>The thing goes back to the start of its job, or to the floor. A load only stays where it is.</summary>
    public void Release(DeckWorker worker)
    {
        if (worker.Job is { } job)
        {
            Holder[job.Number] = 0;
            At[job.Number] = job.IsHaul ? At[job.Number] : StartOf(job);
            (worker.Job, worker.Returns) = (null, false);
        }
    }

    /// <summary>The first job that nobody has and that this person can begin.</summary>
    /// <param name="worker">The person.</param>
    /// <param name="people">All people here. A child takes a log only when no grown person is here.</param>
    public DeckJob? Next(DeckWorker worker, IEnumerable<DeckWorker> people)
    {
        var onlyLight = worker.IsSmall && people.Any(other => !other.IsSmall && !other.Leaves);
        var jobs = _plan.Jobs;
        while (_first < jobs.Count && IsDone[jobs[_isDown ? jobs.Count - 1 - _first : _first].Number])
        {
            _first++;
        }

        // The first job that is not done never waits for a later one, so nobody needs to look far.
        var seen = 0;
        for (var i = _first; i < jobs.Count && seen < Farthest; i++)
        {
            var job = jobs[_isDown ? jobs.Count - 1 - i : i];
            if (IsDone[job.Number] || Holder[job.Number] != 0)
            {
                continue;
            }
            seen++;
            if (!(onlyLight && job.IsHeavy) && IsFree(job, worker))
            {
                return job;
            }
        }
        return null;
    }

    /// <summary>A load is out of the wood on the bank. When people take a bridge down, only the last load that came back lies there.</summary>
    public bool IsOut(DeckJob haul) => At[haul.Number] > 0 || (_isDown && haul.IsLoad && (haul.Load == 0 || !IsDone[_hauls[haul.Load - 1].Number]));

    // Somebody can go there when the work can begin, or when others already do all that comes first.
    private bool IsFree(DeckJob job, DeckWorker worker)
    {
        if (_isDown)
        {
            // Nobody takes a thing away while others still need it. The walk can begin before that.
            var walk = Vector2.Distance(worker.Feet, job.BodyAt(At[job.Number]).Feet) / DeckJob.Fast;
            return _waiting[job.Number].All(pair => At[pair.By.Number] - pair.Wait.From is var rest
                && (rest <= 0 || (Holder[pair.By.Number] != 0 && rest < walk && LimitOf(pair.By) <= pair.Wait.From)));
        }
        if (job.IsHaul)
        {
            return LimitOf(job) != At[job.Number];
        }
        return job.Waits.All(wait => At[wait.Other.Number] >= wait.Moment || (Holder[wait.Other.Number] != 0 && At[wait.Other.Number] >= wait.Other.IsOutAt));
    }
}
