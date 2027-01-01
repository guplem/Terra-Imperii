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
        texts["date", texts[$"season.{Seasons[(int)Clock.SeasonOf(now)]}"], (now / Calendar.TicksPerYear) + 1];

    /// <summary>Such as "Spring, day 2, year 1", for a time that somebody waits for and that has no pills beside it.</summary>
    public static string Day(Texts texts, long now) =>
        texts["date.day", texts[$"season.{Seasons[(int)Clock.SeasonOf(now)]}"], Clock.DayOfSeason(now) + 1, (now / Calendar.TicksPerYear) + 1];

    /// <summary>The part of each day of this season that is over, from 0 to 1.</summary>
    public static IReadOnlyList<float> SeasonDays(long now) =>
        [.. Enumerable.Range(0, Calendar.DaysPerSeason).Select(day => Math.Clamp((Clock.TimeOfSeason(now) / (float)Calendar.TicksPerDay) - day, 0, 1))];

    /// <summary>Such as "Day 2 of 3. The winter comes in 5 days.". The day of now counts as a whole one.</summary>
    public static string DayOfSeason(Texts texts, long now)
    {
        var day = texts["date.of", Clock.DayOfSeason(now) + 1, Calendar.DaysPerSeason];
        var toWinter = (((int)Season.Winter - (int)Clock.SeasonOf(now)) * Calendar.DaysPerSeason) - Clock.DayOfSeason(now);
        return $"{day} {(Clock.IsWinter(now) ? texts["date.to-spring", toWinter + Calendar.DaysPerSeason] : texts["date.to-winter", toWinter])}";
    }

    /// <summary>The adults with no workplace. They carry and build.</summary>
    public static IReadOnlyList<int> Free(World world) => [.. Everybody(world).Where(id => Idleness.IsFree(world, new(id)))];

    /// <summary>The adults who do nothing useful at this moment.</summary>
    public static IReadOnlyList<int> Idle(World world) =>
        [.. Everybody(world).Where(id => Idleness.IsIdle(world, new(id)))];

    /// <summary>Hundredths of a day in words, such as "3.4". Above ten days, the part of a day does not matter.</summary>
    public static string Days(Texts texts, int hundredths) =>
        hundredths >= 1_000 ? $"{hundredths / 100}" : $"{hundredths / 100}{texts["decimal"]}{hundredths / 10 % 10}";

    /// <summary>
    /// How long the food lasts: "1.9 days", and "14 hours" when it is less than a day. It never says more than there is.
    /// The top bar, its list and the notice use it, so they always say the same.
    /// </summary>
    public static string HowLong(Texts texts, int hundredths) =>
        hundredths >= 100 ? texts["top.days", Days(texts, hundredths)]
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
