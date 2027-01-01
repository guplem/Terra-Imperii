using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Play.History;

/// <summary>The words below a chart: the seasons, or the years of a long time.</summary>
internal static class TimeAxis
{
    private const int MostYears = 6;

    public static IReadOnlyList<AxisWord> Of(Texts texts, long from, long to)
    {
        if (to - from <= Calendar.TicksPerYear + CityHistory.Interval)
        {
            return [.. Starts(Calendar.TicksPerSeason).Select(at => new AxisWord(at, texts[$"season.{CityWords.Seasons[(int)Clock.SeasonOf(at)]}"]))];
        }
        var years = ((to - from) / Calendar.TicksPerYear) + 1;
        return [.. Starts(Calendar.TicksPerYear * ((years + MostYears - 1) / MostYears)).Select(at => new AxisWord(at, texts["life.year", (at / Calendar.TicksPerYear) + 1]))];

        // The first word belongs to the start of the chart, and the others to a new season or year.
        IEnumerable<long> Starts(long step)
        {
            yield return from;
            for (var at = ((from / step) + 1) * step; at < to; at += step)
            {
                yield return at;
            }
        }
    }
}
