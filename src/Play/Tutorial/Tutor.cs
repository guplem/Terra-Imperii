using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Play.Tutorial;

/// <summary>
/// Shows one lesson at a time, at the moment when the player can use it. What the player already did never comes. It knows no
/// lesson by its name: <see cref="LessonRows"/> says all.
/// </summary>
/// <param name="memory">What the player knows.</param>
/// <param name="quiet">The quiet time between two lessons, in seconds of the player. A pause counts too.</param>
public sealed class Tutor(LessonMemory memory, double quiet = Tutor.QuietSeconds)
{
    public const double QuietSeconds = 60;

    // To look for a moment asks many things of the world, and nobody notices a second.
    private const double Interval = 1;

    private readonly Dictionary<string, double> _knownAt = [];
    private readonly Dictionary<(string Lesson, Entity Place), long> _since = [];
    private HashSet<Entity>? _old;
    private double _seconds;
    private double _lookedAt = double.MinValue;
    private double _endedAt = double.MinValue;
    private string? _form;

    public LessonMemory Memory => memory;

    /// <summary>The lesson to show, or null.</summary>
    public LessonRow? Current { get; private set; }

    /// <summary>The player never met another one, so a click can put all away.</summary>
    public bool IsFirst => memory.Met is [var only] && only == Current;

    public string Words(Texts texts) => Current is { } row ? texts[LessonRows.Key(row, _form)] : "";

    /// <summary>Looks at the moment.</summary>
    /// <param name="moment">The moment.</param>
    /// <param name="seconds">The time since the last look.</param>
    public void Look(LessonMoment moment, double seconds)
    {
        _seconds += seconds;
        _old ??= [.. moment.Places];
        if (Current is null && memory.KnowsAll)
        {
            return;
        }
        foreach (var row in LessonRows.All.Where(row => row.Done?.Invoke(moment) == true))
        {
            Learn(row);
        }
        if (Current is { } done && memory.Knows(done.Name))
        {
            End();
        }
        if (_seconds - _lookedAt < Interval)
        {
            return;
        }
        _lookedAt = _seconds;
        var (hasNeed, hasEnemies, places) = (moment.HasNeed, moment.HasEnemies, new Lazy<IReadOnlyList<Entity>>(() => [.. moment.Places]));
        bool IsTime(LessonRow row) => row.IsInside == moment.IsLeading && (row.IsForNeed || !hasNeed) && (row.IsForFight || !hasEnemies);
        foreach (var row in LessonRows.All.Where(row => row.Steady > 0 && !memory.Knows(row.Name)))
        {
            foreach (var place in places.Value)
            {
                if (!row.Place!(moment.World, place))
                {
                    _since.Remove((row.Name, place));
                }
                else
                {
                    _since.TryAdd((row.Name, place), moment.World.Now);
                }
            }
        }
        bool IsLong(LessonRow row, Entity place) => row.Steady == 0 || (_since.TryGetValue((row.Name, place), out var since) && moment.World.Now - since >= row.Steady);
        bool IsAbout(LessonRow row, Entity place) => moment.Selected.Contains(place.Id) && row.Place!(moment.World, place);
        if (Current is { } now && (!IsTime(now) || now.Stays?.Invoke(moment) == false
            || (now.Place is { } keeps && !places.Value.Any(place => (!now.NeedsSelection || moment.Selected.Contains(place.Id)) && keeps(moment.World, place)))))
        {
            // It is not done, so it comes back at its time.
            End();
        }
        if (Current is null && moment.HasRoom)
        {
            var isQuiet = _seconds - _endedAt < quiet;
            Current = LessonRows.All.Where(row => !memory.Knows(row.Name) && IsTime(row) && (row.Follows || !isQuiet || row.IsForFight) && IsAfter(row) && row.Begins(moment))
                .Where(row => row.Place is not { } fits || places.Value.Any(place => (moment.Selected.Contains(place.Id) || (!row.NeedsSelection && !_old.Contains(place))) && fits(moment.World, place) && IsLong(row, place)))
                .OrderByDescending(row => row.Place is not null && places.Value.Any(place => IsAbout(row, place))).FirstOrDefault();
            if (Current is { } next)
            {
                memory.Meet(next.Name);
            }
        }
        _form = Current?.Form?.Invoke(moment) ?? _form;
    }

    /// <summary>The player gave these orders.</summary>
    public void Gave(World world, IReadOnlyList<Order> orders)
    {
        foreach (var row in LessonRows.All.Where(row => row.Order is { } ends && orders.Any(order => ends(world, order))))
        {
            Learn(row);
        }
        if (Current is { } now && memory.Knows(now.Name))
        {
            End();
        }
    }

    /// <summary>The player does not want this one any more. Who puts the first one away can play already.</summary>
    public void PutAway()
    {
        if (Current is { } now)
        {
            memory.Know(IsFirst ? LessonRows.All.Select(row => row.Name) : [now.Name]);
            End();
        }
    }

    private bool IsAfter(LessonRow row) => row.After is not { } after || (memory.Knows(after.Name) && _seconds - _knownAt.GetValueOrDefault(after.Name, double.MinValue) >= after.Times * quiet);

    private void Learn(LessonRow row)
    {
        if (!memory.Knows(row.Name))
        {
            _knownAt[row.Name] = _seconds;
            memory.Know(row.Name);
            memory.Meet(row.Name);
        }
    }

    // The next look is a whole one, so the first lessons follow at once.
    private void End() => (Current, _endedAt, _lookedAt, _form) = (null, _seconds, double.MinValue, null);
}
