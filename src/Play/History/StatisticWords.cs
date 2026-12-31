using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Play.History;

/// <summary>One number of what the imperium did.</summary>
/// <param name="InYear">The number of this year.</param>
/// <param name="Total">The number since the counts began.</param>
/// <param name="Help">What counts, for the tip.</param>
public sealed record StatisticRow(Statistic Statistic, string Name, string InYear, string Total, string Help);

/// <summary>The page of the statistics.</summary>
/// <param name="Rows">Only what happened one time or more. So no row says that nothing happened, or names what a later stage brings.</param>
/// <param name="HasYears">In the first year, both numbers would be the same, so the page has only the total.</param>
/// <param name="Empty">What stands there before the first number, or nothing.</param>
/// <param name="Beginning">Since when it counts, for a game that is older than the counts, or nothing.</param>
public sealed record StatisticSheet(IReadOnlyList<StatisticRow> Rows, bool HasYears, string Empty, string Beginning);

/// <summary>The words and the numbers of what the imperium of the player did since its first day.</summary>
public static class StatisticWords
{
    public static StatisticSheet Of(World world, Texts texts)
    {
        var all = Statistics.Of(world);
        StatisticRow[] rows =
        [
            .. StatisticKinds.All.Where(statistic => all.Total[statistic] > 0).Select(statistic => new StatisticRow(
                statistic, texts[$"statistic.{statistic}"], Number(texts, all.InYear(statistic, world.Now)), Number(texts, all.Total[statistic]), texts[$"statistic.{statistic}.help"])),
        ];
        return new(
            rows, world.Now / Calendar.TicksPerYear > all.Since / Calendar.TicksPerYear, rows.Length == 0 ? texts["statistic.none"] : "",
            all.Since > 0 ? texts["statistic.since", CityWords.Date(texts, all.Since)] : "");
    }

    // Such as "1,130", because these numbers only grow.
    private static string Number(Texts texts, int number) => number.ToString("#,0", new System.Globalization.NumberFormatInfo { NumberGroupSeparator = texts["thousands"] });
}
