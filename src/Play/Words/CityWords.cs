using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Stories;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>The city in numbers and words.</summary>
public static class CityWords
{
    public static readonly IReadOnlyList<string> Seasons = ["spring", "summer", "autumn", "winter"];

    /// <summary>Such as "Spring, year 1".</summary>
    public static string Date(Texts texts, long now) =>
        texts["date", texts[$"season.{Seasons[(int)(now / Calendar.TicksPerDay % Calendar.DaysPerYear)]}"], (now / Calendar.TicksPerYear) + 1];

    /// <summary>The part of the season that is over, from 0 to 1.</summary>
    public static float SeasonShare(long now) => now % Calendar.TicksPerDay / (float)Calendar.TicksPerDay;

    /// <summary>The adults with no workplace. They carry and build.</summary>
    public static IReadOnlyList<int> Free(World world) => [.. Everybody(world).Where(id => Idleness.IsFree(world, new(id)))];

    /// <summary>The adults who do nothing useful at this moment.</summary>
    public static IReadOnlyList<int> Idle(World world) =>
        [.. Everybody(world).Where(id => Idleness.IsIdle(world, new(id)))];

    /// <summary>Hundredths of a day in words, such as "3.4". Above ten days, the part of a day does not matter.</summary>
    public static string Days(Texts texts, int hundredths) =>
        hundredths >= 1_000 ? $"{hundredths / 100}" : $"{hundredths / 100}{texts["decimal"]}{hundredths / 10 % 10}";

    /// <summary>
    /// How long something lasts, for one look: "7 days", and "14 hours" when it is less than a day. It never says more
    /// than there is. The tip has the exact number.
    /// </summary>
    public static string WholeDays(Texts texts, int hundredths) =>
        hundredths >= 200 ? texts["top.days", hundredths / 100]
        : hundredths >= 100 ? texts["top.day"]
        : hundredths * 24 / 100 == 1 ? texts["top.hour"]
        : texts["top.hours", hundredths * 24 / 100];

    /// <summary>The rows that the player sees at once.</summary>
    public static IReadOnlyList<Notice> Notices(World world, Texts texts) => NoticeList.Shown(AllNotices(world, texts));

    /// <summary>All that is true now, in the order of the list.</summary>
    public static IReadOnlyList<Notice> AllNotices(World world, Texts texts) => NoticeList.Order(Remarks.Joined(texts, Each(world, texts)));

    /// <summary>All that is true now, with one notice for each building that waits.</summary>
    internal static IReadOnlyList<Notice> Each(World world, Texts texts)
    {
        Notice[] news = [.. RuleNotices.News(world, texts)];
        return
        [
            .. RuleNotices.Problems(world, texts).Concat(Visitors(world, texts)).Concat(Remarks.Of(world, texts))
                .Concat(news).Concat(StoryNews.Of(world, texts, news)).DistinctBy(notice => notice.Id),
        ];
    }

    // Each messenger has a row, because each one has other words and waits for another answer.
    private static IEnumerable<Notice> Visitors(World world, Texts texts)
    {
        foreach (var notice in NeighborProblems.Messengers(world))
        {
            yield return RuleNotices.Say(world, texts, notice, $"messenger:{notice.Place}");
        }
        if (GrowthWords.Speaker(world) is { } speaker)
        {
            yield return new(texts["notice.traveller", MessengerWords.Quote(GrowthWords.Says(world, texts, speaker))], speaker, Key: "notice.traveller")
            {
                Line = texts["short.traveller"],
                Id = $"traveller:{speaker}",
            };
        }
    }

    private static IEnumerable<int> Everybody(World world) => world.Ours<Citizen>().Select(item => item.Entity.Id);
}
