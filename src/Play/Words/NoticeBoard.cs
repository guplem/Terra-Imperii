using Terra.Sim.Notices;

namespace Terra.Play.Words;

/// <summary>News of one kind has one small sign with a number.</summary>
public enum NewsGroup
{
    Birth,
    Wedding,
    Arrival,
    Death,
    Neighbor,
    Knowledge,

    /// <summary>The life of a person whom the player marked, and of the family.</summary>
    Favorite,
}

/// <summary>One sign of the news.</summary>
/// <param name="Group">What it is about.</param>
/// <param name="Count">How many people or things.</param>
/// <param name="Latest">The one that gives the picture.</param>
public sealed record NewsSign(NewsGroup Group, int Count, Notice Latest);

/// <summary>
/// The notices in two parts. What needs the player has a line, and it stays until it is solved. What only happened is a
/// small sign, so it never hides the first part.
/// </summary>
/// <param name="Needs">The most important first.</param>
/// <param name="News">The signs, always in the same order.</param>
/// <param name="Told">All news, for the list behind the signs.</param>
public sealed record NoticeBoard(IReadOnlyList<Notice> Needs, IReadOnlyList<NewsSign> News, IReadOnlyList<Notice> Told)
{
    /// <summary>A loss is news too, but somebody must know why it came. So it has a line.</summary>
    public static NoticeBoard Of(IReadOnlyList<Notice> all)
    {
        bool IsSign(Notice notice) => notice is { IsNews: true, Severity: Severity.Info };
        Notice[] told = [.. all.Where(IsSign)];
        return new(
            [.. all.Where(notice => !IsSign(notice))],
            [.. told.GroupBy(GroupOf).OrderBy(group => group.Key).Select(group => new NewsSign(group.Key, group.Sum(CountOf), group.First()))],
            told);
    }

    // The number of a present or of a piece of knowledge is not a number of people, so each one counts once.
    private static int CountOf(Notice notice) => GroupOf(notice) is NewsGroup.Neighbor or NewsGroup.Knowledge or NewsGroup.Favorite ? 1 : Math.Max(1, notice.Count);

    /// <summary>What a piece of news is about.</summary>
    public static NewsGroup GroupOf(Notice notice) => notice.Key switch
    {
        "notice.Birth" => NewsGroup.Birth,
        "notice.Wedding" => NewsGroup.Wedding,
        "notice.FamilyCame" => NewsGroup.Arrival,
        "notice.DiedOfAge" => NewsGroup.Death,
        "notice.Learned" or "notice.NewIdea" => NewsGroup.Knowledge,
        Stories.StoryNews.Key => NewsGroup.Favorite,
        _ => NewsGroup.Neighbor,
    };
}
