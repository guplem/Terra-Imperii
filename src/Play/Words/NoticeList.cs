using Terra.Sim.Core;
using Terra.Sim.Notices;

namespace Terra.Play.Words;

/// <summary>
/// The notices of the screen. A remark waits a moment, because many of them solve themselves: a new workplace gets its
/// people one second after it is ready.
/// </summary>
public sealed class NoticeList
{
    /// <summary>More rows than this are a wall of text and not a calm message.</summary>
    public const int Most = 6;

    private const int Patience = 3 * World.TicksPerSecond;

    private Dictionary<string, long> _since = [];

    /// <summary>All that is true now, in the order of the list.</summary>
    public IReadOnlyList<Notice> Update(World world, Texts texts)
    {
        var all = CityWords.Each(world, texts);
        _since = all.Where(notice => notice.Since is null).DistinctBy(notice => notice.Id)
            .ToDictionary(notice => notice.Id, notice => _since.GetValueOrDefault(notice.Id, world.Now));
        return Order(Remarks.Joined(texts, [.. all.Select(notice => notice.Since is null ? notice with { Since = _since[notice.Id] } : notice)
            .Where(notice => !notice.IsRemark || world.Now - _since[notice.Id] >= Patience)]));
    }

    /// <summary>The dangers first, and then the newest.</summary>
    public static IReadOnlyList<Notice> Order(IEnumerable<Notice> notices) =>
        [.. notices.OrderByDescending(notice => notice.Severity == Severity.Danger).ThenByDescending(notice => notice.Since ?? 0)];

    /// <summary>What the horn sounds for when it is new. Soldiers who gathered and now march are the same row and a new danger.</summary>
    public static HashSet<string> Dangers(IEnumerable<Notice> all) =>
        [.. all.Where(notice => notice.Severity == Severity.Danger).Select(notice => $"{notice.Id} {notice.Key}")];

    /// <summary>
    /// The rows that the player sees at once, in the same order. The others wait behind one line. What is no warning goes there
    /// first, and of that what matters for a shorter time. A danger, a messenger or somebody whom the player remembers never does.
    /// </summary>
    /// <param name="all">The whole list in its order.</param>
    public static IReadOnlyList<Notice> Shown(IReadOnlyList<Notice> all)
    {
        var free = Most - all.Count(notice => notice.IsAlwaysShown);
        var others = all.Where(notice => !notice.IsAlwaysShown).OrderByDescending(notice => notice.Severity).ThenByDescending(notice => notice.Length).Take(Math.Max(0, free)).ToHashSet();
        return [.. all.Where(notice => notice.IsAlwaysShown || others.Contains(notice))];
    }
}
