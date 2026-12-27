using System.Numerics;

namespace Terra.Play.Build;

/// <summary>What a builder does at a moment.</summary>
/// <param name="Feet">The place: to the side of the middle line, and along the bridge.</param>
/// <param name="Face">The side to look at, or null for the side of the walk.</param>
/// <param name="Hands">What the hands do.</param>
/// <param name="Beat">The strokes of the tool so far. The tool hits at each whole number.</param>
public readonly record struct DeckBody(Vector2 Feet, Vector2? Face, DeckHands Hands, float? Beat);

/// <summary>From a moment of a job on, another job must be past a moment of its own.</summary>
/// <param name="From">The moment of the job that waits.</param>
/// <param name="Other">The job that comes first.</param>
/// <param name="Moment">The moment of that job.</param>
public readonly record struct DeckWait(float From, DeckJob Other, float Moment);

/// <summary>
/// One job for one person: a list of steps, each with a place for the feet and for each item. It is the same way in both
/// directions, so people take a bridge down with the same steps.
/// </summary>
public sealed class DeckJob
{
    /// <summary>Metres in a second with empty hands.</summary>
    public const float Fast = 3.1f;

    /// <summary>Metres in a second with a load.</summary>
    public const float Loaded = 2.5f;

    /// <summary>Seconds from one stroke to the next one.</summary>
    public const float Beat = 0.84f;

    // The part of a beat in which the thing moves after a hit.
    private const float Drop = 0.4f;

    private readonly List<Step> _steps = [];
    private readonly List<DeckWait> _waits = [];
    private float[]? _rests;

    internal DeckJob(int number, int load, IReadOnlyList<DeckItem> items, Vector2 feet, DeckPose[] poses)
    {
        (Number, Load, Items) = (number, load, items);
        _steps.Add(new(0, 0, feet, null, DeckHands.Free, poses, null));
    }

    public int Number { get; }

    /// <summary>The span whose load has the items of this job.</summary>
    public int Load { get; }

    /// <summary>What must be true before this job goes on. A person can wait with a thing in the hands.</summary>
    public IReadOnlyList<DeckWait> Waits => _waits;

    public IReadOnlyList<DeckItem> Items { get; }

    /// <summary>The thing stays where it is when its person goes away, such as a load on the floor.</summary>
    public bool IsHaul { get; internal set; }

    /// <summary>
    /// The thing leaves its sled at the first moment, and it stands on the floor from the second one to the third one. Without
    /// its person, it stays there. It is null for a thing that goes back to its start.
    /// </summary>
    internal (float Leaves, float From, float To)? OnFloor { get; set; }

    /// <summary>It brings a whole load from the bank.</summary>
    public bool IsLoad { get; internal set; }

    /// <summary>A whole load, a log, a pile or a large stone.</summary>
    public bool IsHeavy => IsHaul || Items[0].Part is not (DeckPart.Floor or DeckPart.Rail or DeckPart.Band or DeckPart.Fill or DeckPart.Paving or DeckPart.Parapet);

    /// <summary>The moment at which the load of this job is out of the wood on the bank.</summary>
    public float IsOutAt { get; internal set; }

    public float Seconds => _steps[^1].End;

    public Vector2 Start => _steps[0].Feet;

    public Vector2 End => _steps[^1].Feet;

    /// <summary>The body at a moment of the job.</summary>
    public DeckBody BodyAt(float seconds)
    {
        var i = IndexAt(seconds);
        var (step, share) = (_steps[i], ShareOf(_steps[i], seconds));
        return new(Vector2.Lerp(_steps[Math.Max(i - 1, 0)].Feet, step.Feet, share), step.Face, step.Hands, step.Stroke + ((seconds - step.From) / Beat));
    }

    /// <summary>The place of an item at a moment of the job.</summary>
    public DeckPose PoseAt(int item, float seconds)
    {
        var i = IndexAt(seconds);
        var (step, share) = (_steps[i], ShareOf(_steps[i], seconds));
        if (step.Stroke is not null)
        {
            // Right after the hit the thing goes fast, and then it stays.
            share = Math.Min(1, share * (step.End - step.From) / (Beat * Drop));
        }
        return i == 0 || share >= 1 ? step.Poses[item] : _steps[i - 1].Poses[item].To(step.Poses[item], share);
    }

    /// <summary>Where the rope of a load holds it: at both piles, or at two logs of the last load.</summary>
    internal (Vector3 Left, Vector3 Right) Ropes(float seconds)
    {
        if (Items[0].Part == DeckPart.Sled)
        {
            var front = PoseAt(0, seconds).Front;
            return (front + new Vector3(-0.36f, 0.2f, 0), front + new Vector3(0.36f, 0.2f, 0));
        }
        var piles = Items.Any(item => item.Part == DeckPart.Piles);
        Vector3[] ends =
        [
            .. Enumerable.Range(0, Items.Count).Where(i => piles ? Items[i].Part == DeckPart.Piles : Items[i] is { Part: DeckPart.Beams, Number: not 1 }).Select(i => PoseAt(i, seconds).Front),
        ];
        return (ends[0], ends[^1]);
    }

    /// <summary>The moment from which an item stays at its last place. Ask only for a job with all its steps.</summary>
    public float RestsAt(int item)
    {
        _rests ??= [.. Enumerable.Range(0, Items.Count).Select(FindRest)];
        return _rests[item];
    }

    private float FindRest(int item)
    {
        for (var i = _steps.Count - 1; i > 0; i--)
        {
            if (_steps[i - 1].Poses[item] != _steps[^1].Poses[item])
            {
                return _steps[i].End;
            }
        }
        return 0;
    }

    /// <summary>The next moments wait for the end of other jobs.</summary>
    internal void Wait(params IEnumerable<DeckJob> jobs)
    {
        foreach (var job in jobs)
        {
            Wait(job, job.Seconds);
        }
    }

    /// <summary>The next moments wait for a moment of another job.</summary>
    internal void Wait(DeckJob job, float moment) => _waits.Add(new(Seconds, job, moment));

    /// <summary>The items move, and the feet stay.</summary>
    internal void Do(float seconds, DeckHands hands, Vector2 face, params DeckPose[] poses) => Add(seconds, End, hands, face, poses, null);

    /// <summary>The feet go to a place, and the items go with them. It takes at least so many seconds.</summary>
    internal void Walk(Vector2 feet, float speed, DeckHands hands, Vector2? face, DeckPose[]? poses, float least = 0.01f) =>
        Add(Math.Max(least, Vector2.Distance(End, feet) / speed), feet, hands, face, poses, null);

    /// <summary>Some strokes of the hammer. Each hit can move the item.</summary>
    internal void Strike(DeckHands hands, Vector2 feet, Vector2 face, int strokes, Func<int, DeckPose[]>? after)
    {
        for (var stroke = 0; stroke <= strokes; stroke++)
        {
            // The work ends soon after the last hit.
            Add(stroke == strokes ? Beat * Drop : Beat, feet, hands, face, stroke == 0 ? null : after?.Invoke(stroke), stroke);
        }
    }

    private void Add(float seconds, Vector2 feet, DeckHands hands, Vector2? face, DeckPose[]? poses, int? stroke) =>
        _steps.Add(new(Seconds, Seconds + seconds, feet, face, hands, poses ?? _steps[^1].Poses, stroke));

    private int IndexAt(float seconds)
    {
        for (var i = 1; i < _steps.Count; i++)
        {
            if (seconds < _steps[i].End)
            {
                return i;
            }
        }
        return _steps.Count - 1;
    }

    private static float ShareOf(Step step, float seconds) => step.End > step.From ? Math.Clamp((seconds - step.From) / (step.End - step.From), 0, 1) : 1;

    private sealed record Step(float From, float End, Vector2 Feet, Vector2? Face, DeckHands Hands, DeckPose[] Poses, int? Stroke);
}
