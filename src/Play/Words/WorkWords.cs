using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;

namespace Terra.Play.Words;

/// <summary>
/// Says how much work a building costs, as the whole work of one normal adult. More people make it ready sooner, but the
/// number stays, so the player can compare two places at once.
/// </summary>
public static class WorkWords
{
    private const int Hour = Calendar.TicksPerDay / 24;
    private const int HalfDay = CostEstimates.WorkDay / 2;

    // In half days. Under the first number, hours say it better: a day of work has 14 hours, and "1 day" could mean 24. A longer
    // time has whole days, and a very long one steps of five: nobody knows it better.
    private const int FirstDays = 4;
    private const int LastHalf = 10;
    private const int LastDay = 20;

    /// <summary>A time without "about", such as "50 min", "3 h" or "2 days of work".</summary>
    public static string Time(Texts texts, int ticks)
    {
        var minutes = Math.Max(1, Round(ticks * 6, Hour)) * 10;
        if (minutes < 60)
        {
            return texts["work.minutes", minutes];
        }
        var halves = Round(ticks, HalfDay);
        return !IsInDays(ticks) ? texts["work.hours", Round(ticks, Hour)]
            : halves > LastDay ? texts["work.days", Round(halves, 10) * 5]
            : halves > LastHalf ? texts["work.days", Round(halves, 2)]
            : texts["work.days", halves % 2 == 0 ? $"{halves / 2}" : $"{halves / 2}{texts["decimal"]}5"];
    }

    /// <summary>The whole work, such as "4 h of work" or "2 days of work".</summary>
    public static string Whole(Texts texts, int ticks) => OfWork(texts, ticks, Time(texts, ticks));

    /// <summary>A cost that nobody paid yet, such as "about 7 h of work". It is null when nobody can reach the place.</summary>
    public static string About(Texts texts, CostEstimate? cost) => cost is null ? texts["work.no-way"] : OfWork(texts, cost.Total, Near(texts, cost.Total));

    /// <summary>How many people can build at one time, such as "up to 4 builders".</summary>
    public static string Builders(Texts texts, int sites = 1) => texts["card.builders", Construction.MostBuilders * sites];

    /// <summary>The time of a piece of work with the people who are there now.</summary>
    /// <param name="texts">The words.</param>
    /// <param name="ticks">The work of one normal adult.</param>
    /// <param name="people">The people who work there.</param>
    public static string With(Texts texts, int ticks, int people) => texts[people == 1 ? "work.with-one" : "work.with", Near(texts, ticks / people), people];

    /// <summary>The parts of a cost, such as "3 hours to carry, 2 hours to build".</summary>
    public static string Parts(Texts texts, CostEstimate? cost) => cost is null ? "" : string.Join(", ", new[] { ("work.carry", cost.Carry.Total), ("work.build", cost.Build), ("work.clear", cost.Clear) }
        .Where(part => part.Item2 > 0).Select(part => texts[part.Item1, Time(texts, part.Item2)]));

    /// <summary>What is still to go at a site. What people did counts also their walks with goods, so it does not fit to the bar.</summary>
    public static string Site(Texts texts, CostEstimate done, CostEstimate? left) => done.Total == 0 ? About(texts, left)
        : left is null ? texts["work.site-no-way", Time(texts, done.Total), texts["work.no-way"]]
        : left.Total == 0 ? Whole(texts, done.Total)
        : texts["work.site", Near(texts, left.Total)];

    /// <summary>The true cost of a ready building, with the reason when it is far from what the player read before the click.</summary>
    public static string Took(Texts texts, SiteWork work)
    {
        var time = Whole(texts, work.Done.Total);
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

    // The words of the days say already that they are days of work.
    private static string OfWork(Texts texts, int ticks, string time) => IsInDays(ticks) ? time : texts["work.total", time];

    private static bool IsInDays(int ticks) => Round(ticks, HalfDay) >= FirstDays;

    private static string Near(Texts texts, int ticks) => texts["work.about", Time(texts, ticks)];

    private static int Round(int value, int step) => (value + (step / 2)) / step;
}
