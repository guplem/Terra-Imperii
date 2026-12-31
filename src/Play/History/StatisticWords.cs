using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Knowledge;

namespace Terra.Play.History;

/// <summary>One number of what the imperium did.</summary>
/// <param name="InYear">The number of this year.</param>
/// <param name="Total">The number since the counts began.</param>
/// <param name="Next">Such as "128 of 160 for the frame saw". Nothing when it leads to no new piece now.</param>
/// <param name="Piece">That piece, or none.</param>
/// <param name="Help">What counts, for the tip.</param>
public sealed record StatisticRow(Statistic Statistic, string Name, string InYear, string Total, string Next, Piece Piece, string Help);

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
        var known = KnowledgeRules.Of(world);
        StatisticRow[] rows =
        [
            .. StatisticKinds.All.Where(statistic => all.Total[statistic] > 0).Select(Row),
        ];
        return new(
            rows, world.Now / Calendar.TicksPerYear > all.Since / Calendar.TicksPerYear, rows.Length == 0 ? texts["statistic.none"] : "",
            all.Since > 0 ? texts["statistic.since", CityWords.Date(texts, all.Since)] : "");

        StatisticRow Row(Statistic statistic)
        {
            var next = known is null ? null : Practice.Next(world, known, statistic);
            return new(
                statistic, texts[$"statistic.{statistic}"], Number(texts, all.InYear(statistic, world.Now)), Number(texts, all.Total[statistic]), known is null ? "" : For(world, texts, known, next),
                next?.Piece ?? Piece.None, texts[$"statistic.{statistic}.help"]);
        }
    }

    // Lessons can help, so this number can be larger than the one of the row. It is the same as on the page of the knowledge.
    private static string For(World world, Texts texts, CityKnowledge known, BookRow? next) => next is null ? ""
        : texts["statistic.next", PieceCount.Say(texts, Headway.Of(world, known, next)), KnowledgeWords.Inside(KnowledgeWords.Name(texts, next.Piece))];

    // Such as "1,130", because these numbers only grow.
    internal static string Number(Texts texts, int number) => number.ToString("#,0", new System.Globalization.NumberFormatInfo { NumberGroupSeparator = texts["thousands"] });
}
