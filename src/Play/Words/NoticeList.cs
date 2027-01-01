using Terra.Play.Wishes;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Notices;

namespace Terra.Play.Words;

/// <summary>
/// The notices of the screen. A remark waits a moment, because many of them solve themselves: a new workplace gets its
/// people one second after it is ready. Each row with a time goes away after that time of play, and the player can remove a
/// row or pin it. The rules never know it.
/// </summary>
public sealed partial class NoticeList
{
    /// <summary>More rows than this are a wall of text and not a calm message.</summary>
    public const int Most = 6;

    // In seconds of play, so a pause takes nothing and a higher speed makes it not shorter.
    private const int Moment = 60;
    private const int News = 300;

    // A problem at the edge between good and bad must not come and go.
    private const int Quiet = 60;

    // One load of grain can end and begin a lack many times.
    private const int LackQuiet = 600;

    private const int Patience = 3 * World.TicksPerSecond;

    private readonly Dictionary<string, Row> _rows = [];
    private Dictionary<string, long> _since = [];
    private double _clock;

    /// <summary>All that is true now, also what the player removed. The panel of a thing reads its next step from it.</summary>
    public IReadOnlyList<Notice> All { get; private set; } = [];

    /// <summary>The rows of the screen, in the order of the list.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="played">The seconds of play since the last look, with no pause.</param>
    /// <param name="wishes">What the people wish for. The world does not know it.</param>
    public IReadOnlyList<Notice> Update(World world, Texts texts, double played = 0, IEnumerable<Notice>? wishes = null)
    {
        Notice[] all = [.. CityWords.Each(world, texts), .. wishes ?? []];
        _since = all.Where(notice => notice.Since is null).DistinctBy(notice => notice.Id)
            .ToDictionary(notice => notice.Id, notice => _since.GetValueOrDefault(notice.Id, world.Now));
        return Merge(world, Remarks.Joined(texts, [.. all.Select(notice => notice.Since is null ? notice with { Since = _since[notice.Id] } : notice)
            .Where(notice => !notice.IsRemark || world.Now - _since[notice.Id] >= Patience)]), played);
    }

    /// <summary>Adds what the list keeps by itself, and leaves out what is over for the player.</summary>
    internal IReadOnlyList<Notice> Merge(World world, IReadOnlyList<Notice> offered, double played)
    {
        _clock += played;
        var there = offered.Select(notice => notice.Id).ToHashSet();
        List<Notice> all = [.. offered];
        foreach (var (id, row) in _rows.ToArray())
        {
            if (!there.Contains(id) && Kept(world, id, row) is { } kept)
            {
                all.Add(kept);
                there.Add(id);
            }
        }
        List<Notice> shown = [];
        for (var i = 0; i < all.Count; i++)
        {
            var row = Meet(all[i], played);
            var notice = all[i];

            // Who left is nowhere any more, but the row is still about that favorite.
            if (notice is { Key: "notice.FamilyLeft", IsFavorite: false } && row.Last is { IsFavorite: true } before)
            {
                notice = notice with { Line = before.Line, IsFavorite = true };
            }
            if (row.IsPinned && notice.Key == WishList.Key)
            {
                // Another person can speak for the wish by now, and the words name that one.
                row.Thing = notice.Target;
            }
            if (row.IsPinned && row.Thing != 0)
            {
                if (Pinned(world, row) is var thing && thing == 0)
                {
                    // Its person or place does not exist any more.
                    (row.IsPinned, row.IsGone, row.GoneAt) = (false, true, _clock);
                }
                else
                {
                    (row.Thing, notice) = (thing, notice with { Target = thing });
                }
            }
            all[i] = row.Last = notice = notice with { IsPinned = row.IsPinned };
            if (!row.IsGone && _clock >= row.QuietUntil)
            {
                shown.Add(notice);
            }
        }
        Forget(there);
        All = Order(all);
        return Order(shown);
    }

    /// <summary>The ✕ of the player. It is no answer: nothing changes in the city.</summary>
    public void Dismiss(Notice notice)
    {
        if (_rows.TryGetValue(notice.Id, out var row))
        {
            (row.IsGone, row.IsPinned, row.Weight, row.GoneAt, row.HasEnded) = (true, false, notice.Weight, _clock, false);
        }
    }

    /// <summary>The player keeps this row.</summary>
    public bool IsPinned(string id) => _rows.TryGetValue(id, out var row) && row.IsPinned;

    /// <summary>Keeps a row with a time until the player removes it, or takes the pin away.</summary>
    public void TogglePin(Notice notice)
    {
        if (notice.CanPin && _rows.TryGetValue(notice.Id, out var row))
        {
            row.IsPinned = !row.IsPinned;
            (row.Thing, row.Age) = (notice.Target, 0);
        }
    }

    // One look at a row that is there.
    private Row Meet(Notice notice, double played)
    {
        var isNew = !_rows.TryGetValue(notice.Id, out var row);
        if (isNew)
        {
            _rows[notice.Id] = row = new() { Weight = notice.Weight, Since = notice.Since };
        }
        var again = notice.Length != Length.Lasts && notice.Since > row!.Since;
        var isWorse = notice.Weight > row!.Weight;
        if (row.MissedAt is { } missed)
        {
            row.QuietUntil = notice.Length == Length.Lasts ? missed + Quiet : 0;
            (row.MissedAt, row.HasEnded) = (null, true);
        }
        else if (!isNew)
        {
            row.Age += played;
        }

        // Only a danger, or what got worse, comes back at once.
        if (again || isWorse || notice.Severity == Severity.Danger)
        {
            row.QuietUntil = 0;
        }

        // A lack that ended comes back, but not before its time.
        var isLackAgain = row.IsLack && row.HasEnded && _clock - row.GoneAt >= LackQuiet;
        if (again || (row.IsGone && (isWorse || isLackAgain)))
        {
            (row.IsGone, row.Age) = (false, 0);
        }

        // The mark of the ✕ is the weight at that moment. After a long better time, the same is worse again.
        row.BetterSince = row.IsGone && notice.Weight < row.Weight ? row.BetterSince ?? _clock : null;
        if (!row.IsGone || _clock - row.BetterSince >= Quiet)
        {
            (row.Weight, row.BetterSince) = (notice.Weight, null);
        }
        row.Since = notice.Since;
        if (!row.IsGone && !row.IsPinned && notice.Length != Length.Lasts && row.Age >= (notice.Length == Length.Moment ? Moment : News))
        {
            (row.IsGone, row.GoneAt) = (true, _clock);
        }
        return row;
    }

    // A row that the rules no longer offer keeps its words. News stops to be offered by its age, and the player has not had all
    // of its time then. What is no longer true goes at once.
    private static Notice? Kept(World world, string id, Row row) =>
        row.Last is { Until: { } until } last && (row.IsPinned || (!row.IsGone && world.Now >= until))
        && (last.Source is not { } source || RuleNotices.Holds(world, source, id, row.IsPinned))
            ? last : null;

    // The thing of a pinned row: the same one, else the grave of the person, else the home of a family that left, else 0.
    private static int Pinned(World world, Row row)
    {
        if (Exists(world, row.Thing))
        {
            return row.Thing;
        }
        var grave = GraveOf(world, row.Thing);
        return grave != 0 ? grave : row.Source is { Then: var then } && then != 0 && Exists(world, then) ? then : 0;
    }

    // A record goes some time after its row, so that a short end of a problem is no end.
    private void Forget(HashSet<string> there)
    {
        foreach (var (id, row) in _rows.ToArray())
        {
            if (there.Contains(id))
            {
                continue;
            }
            row.MissedAt ??= _clock;
            var isHeld = row.IsGone && row.IsLack && _clock - row.GoneAt < LackQuiet;
            if (_clock - row.MissedAt >= Quiet && !isHeld)
            {
                _rows.Remove(id);
            }
        }
    }

    private static bool Exists(World world, int thing) =>
        world.Has<Citizen>(new(thing)) || world.Has<Building>(new(thing)) || world.Has<Grave>(new(thing));

    // A person who dies is still there as a grave.
    private static int GraveOf(World world, int person) =>
        world.All<Grave>().Where(item => item.Component.Name.Id == person).Select(item => item.Entity.Id).FirstOrDefault();

    /// <summary>The dangers first, and then the newest.</summary>
    public static IReadOnlyList<Notice> Order(IEnumerable<Notice> notices) =>
        [.. notices.OrderByDescending(notice => notice.Severity == Severity.Danger).ThenByDescending(notice => notice.Since ?? 0)];

    /// <summary>What the horn sounds for when it is new. Soldiers who gathered and now march are the same row and a new danger.</summary>
    public static HashSet<string> Dangers(IEnumerable<Notice> all) =>
        [.. all.Where(notice => notice.Severity == Severity.Danger).Select(notice => $"{notice.Id} {notice.Key}")];

    /// <summary>
    /// The rows that the player sees at once, in the same order. The others wait behind one line. What is no warning goes there
    /// first, and of that what matters for a shorter time. A danger, a messenger, a pinned row or somebody whom the player
    /// remembers never does.
    /// </summary>
    /// <param name="all">The whole list in its order.</param>
    public static IReadOnlyList<Notice> Shown(IReadOnlyList<Notice> all)
    {
        var free = Most - all.Count(notice => notice.IsAlwaysShown);
        var others = all.Where(notice => !notice.IsAlwaysShown).OrderByDescending(notice => notice.Severity).ThenByDescending(notice => notice.Length).Take(Math.Max(0, free)).ToHashSet();
        return [.. all.Where(notice => notice.IsAlwaysShown || others.Contains(notice))];
    }
}
