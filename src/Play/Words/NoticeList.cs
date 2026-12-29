using Terra.Play.Stories;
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
    public IReadOnlyList<Notice> Update(World world, Texts texts, double played = 0)
    {
        var all = CityWords.Each(world, texts);
        _since = all.Where(notice => notice.Since is null).DistinctBy(notice => notice.Id)
            .ToDictionary(notice => notice.Id, notice => _since.GetValueOrDefault(notice.Id, world.Now));
        return Merge(world, texts, Remarks.Joined(texts, [.. all.Select(notice => notice.Since is null ? notice with { Since = _since[notice.Id] } : notice)
            .Where(notice => !notice.IsRemark || world.Now - _since[notice.Id] >= Patience)]), played);
    }

    /// <summary>Adds what the list keeps by itself, and leaves out what is over for the player.</summary>
    internal IReadOnlyList<Notice> Merge(World world, Texts texts, IReadOnlyList<Notice> offered, double played)
    {
        _clock += played;
        var there = offered.Select(notice => notice.Id).ToHashSet();
        List<Notice> all = [.. offered];
        foreach (var (id, row) in _rows.ToArray())
        {
            if (!there.Contains(id) && Kept(world, texts, id, row) is { } kept)
            {
                all.Add(kept);
                there.Add(id);
            }
        }
        List<Notice> shown = [];
        for (var i = 0; i < all.Count; i++)
        {
            var notice = all[i];
            var row = Meet(notice, played);
            if (row.IsPinned && row.Thing != 0 && !Exists(world, row.Thing))
            {
                var grave = GraveOf(world, row.Thing);
                if (grave == 0)
                {
                    _rows.Remove(notice.Id);
                    all.RemoveAt(i--);
                    continue;
                }
                row.Thing = grave;
                notice = notice with { Target = grave };
            }
            all[i] = notice = notice with { IsPinned = row.IsPinned };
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
            (row.IsGone, row.IsPinned, row.Weight, row.GoneAt) = (true, false, notice.Weight, _clock);
        }
    }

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
        var again = notice.Until is not null && notice.Since > row!.Since;
        var isWorse = notice.Weight > row!.Weight;
        if (again || (row.IsGone && isWorse))
        {
            (row.IsGone, row.Age) = (false, 0);
        }
        if (row.MissedAt is { } missed)
        {
            // Only a danger, or what got worse, comes back at once.
            row.QuietUntil = again || isWorse || notice.Severity == Severity.Danger || notice.Length != Length.Lasts ? 0 : missed + Quiet;
            row.MissedAt = null;
        }
        else if (!isNew)
        {
            row.Age += played;
        }

        // The mark of the ✕ is the weight at that moment.
        row.Weight = row.IsGone ? row.Weight : notice.Weight;
        row.Since = notice.Since;
        row.Last = notice;
        if (!row.IsGone && !row.IsPinned && notice.Length != Length.Lasts && row.Age >= (notice.Length == Length.Moment ? Moment : News))
        {
            (row.IsGone, row.GoneAt) = (true, _clock);
        }
        return row;
    }

    // A row that the rules no longer offer. News stops to be offered by its age, and the player has not had all of its time
    // then. What an event takes back goes at once.
    private static Notice? Kept(World world, Texts texts, string id, Row row)
    {
        var isWanted = row.IsPinned || (!row.IsGone && row.Last is { Until: { } until } && world.Now >= until);
        if (!isWanted)
        {
            return null;
        }
        var again = row.Source is { } source ? RuleNotices.Say(world, texts, source, id)
            : id.StartsWith(StoryNews.IdStart, StringComparison.Ordinal) ? StoryNews.Find(world, texts, id)
            : row.Last;
        return again is null ? null : again with { Since = row.Since ?? again.Since };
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
