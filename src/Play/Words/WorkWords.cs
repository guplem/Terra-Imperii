using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;

namespace Terra.Play.Words;

/// <summary>
/// Says how much work a building costs, as the time of two people. The number of people never changes, so the player can
/// compare two places at once.
/// </summary>
public static class WorkWords
{
    private const int People = 2;
    private const int Hour = Calendar.TicksPerDay / 24;

    /// <summary>A day of work has 14 hours, so the next step after these is one day.</summary>
    private const int MostHours = 12;

    // In half days. A longer time has whole days, and a very long one steps of five: nobody knows it better.
    private const int LastHalf = 10;
    private const int LastDay = 20;

    /// <summary>A time without "about", such as "3 hours" or "2 days". A day is a day of work, and not one with its night.</summary>
    public static string Time(Texts texts, int ticks)
    {
        var each = ticks / People;
        const int half = CostEstimates.WorkDay / 2;
        if (IsShort(ticks))
        {
            return texts["work.short"];
        }
        if (Round(each, Hour) <= MostHours)
        {
            return texts["work.hours", Round(each, Hour)];
        }
        var halves = Round(each, half);
        return halves > LastDay ? texts["work.days", Round(halves, 10) * 5]
            : halves > LastHalf ? texts["work.days", Round(halves, 2)]
            : texts[halves % 2 == 0 ? "work.days" : "work.days-half", halves / 2];
    }

    /// <summary>The same as a number with one word, such as "4.5 days", for a place beside the hammer.</summary>
    public static string Brief(Texts texts, int ticks)
    {
        var each = ticks / People;
        const int half = CostEstimates.WorkDay / 2;
        if (Round(each, Hour) <= MostHours)
        {
            return texts["work.hours", Math.Max(1, Round(each, Hour))];
        }
        var halves = Round(each, half);
        return halves > LastHalf || halves % 2 == 0 ? Time(texts, ticks) : texts["work.days", $"{halves / 2}{texts["decimal"]}5"];
    }

    /// <summary>The same for the people who are there now.</summary>
    public static string Brief(Texts texts, int ticks, int people) => Brief(texts, ticks * People / people);

    /// <summary>A cost that nobody paid yet, such as "about 7 hours for two people". It is null when nobody can reach the place.</summary>
    public static string About(Texts texts, CostEstimate? cost) => cost is null ? texts["work.no-way"] : texts["work.for-two", Near(texts, cost.Total)];

    /// <summary>The time of a piece of work with the people who are there now.</summary>
    /// <param name="texts">The words.</param>
    /// <param name="ticks">The work of one normal adult.</param>
    /// <param name="people">The people who work there.</param>
    public static string With(Texts texts, int ticks, int people) => texts[people == 1 ? "work.with-one" : "work.with", Near(texts, ticks * People / people), people];

    /// <summary>The least that a building costs, for a menu that knows no place yet.</summary>
    public static string From(Texts texts, CostEstimate cost) => texts["work.for-two", IsShort(cost.Total) ? Time(texts, cost.Total) : texts["work.from", Time(texts, cost.Total)]];

    /// <summary>The parts of a cost, such as "3 hours to carry, 2 hours to build".</summary>
    public static string Parts(Texts texts, CostEstimate? cost) => cost is null ? "" : string.Join(", ", new[] { ("work.carry", cost.Carry.Total), ("work.build", cost.Build), ("work.clear", cost.Clear) }
        .Where(part => part.Item2 > 0).Select(part => texts[part.Item1, Time(texts, part.Item2)]));

    /// <summary>What people did for a site, and what is still to go.</summary>
    public static string Site(Texts texts, CostEstimate done, CostEstimate? left) => done.Total == 0 ? About(texts, left)
        : left is null ? texts["work.site-no-way", Time(texts, done.Total), texts["work.no-way"]]
        : left.Total == 0 ? texts["work.for-two", Time(texts, done.Total)]
        : texts["work.site", Time(texts, done.Total), Near(texts, left.Total)];

    /// <summary>The true cost of a ready building, with the reason when it is far from what the player read before the click.</summary>
    public static string Took(Texts texts, SiteWork work)
    {
        var time = texts["work.for-two", Time(texts, work.Done.Total)];
        return Reason(texts, work) is { } reason ? texts["work.because", time, reason] : time;
    }

    private static string? Reason(Texts texts, SiteWork work)
    {
        var (done, planned) = (work.Done, work.Planned);
        if (done.Total * 3 < planned.Total * 2)
        {
            return texts["work.reason.less"];
        }
        if (done.Total * 2 <= planned.Total * 3)
        {
            return null;
        }
        var good = GoodKinds.All.MaxBy(good => done.Carry[good] - planned.Carry[good]);
        var (carry, build, clear) = (done.Carry[good] - planned.Carry[good], done.Build - planned.Build, done.Clear - planned.Clear);
        return carry >= Math.Max(build, clear) ? texts["work.reason.carry", texts[$"good.{good}"]] : texts[build >= clear ? "work.reason.build" : "work.reason.clear"];
    }

    private static string Near(Texts texts, int ticks) => IsShort(ticks) ? Time(texts, ticks) : texts["work.about", Time(texts, ticks)];

    private static bool IsShort(int ticks) => ticks / People < Hour / 2;

    private static int Round(int value, int step) => (value + (step / 2)) / step;
}
