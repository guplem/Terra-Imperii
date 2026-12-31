using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;

namespace Terra.Play.Knowledge;

/// <summary>One work that the pupils can practice.</summary>
/// <param name="Statistic">What it counts.</param>
/// <param name="Name">Such as "Cut trees".</param>
/// <param name="Number">Such as "128 of 160".</param>
/// <param name="Way">The parts of the bar.</param>
/// <param name="Next">The next piece that it brings.</param>
/// <param name="LeadsTo">The same in words.</param>
/// <param name="IsNow">The pupils practice it now.</param>
/// <param name="CanGiveBack">The player chose it, so the right button gives the choice back to the school.</param>
/// <param name="CanChoose">A click chooses it. Each lesson is a lesson, so nobody chooses to only give lessons.</param>
/// <param name="Help">The tip.</param>
public sealed record PracticeRow(Statistic Statistic, string Name, string Number, Headway Way, Piece Next, string LeadsTo, bool IsNow, bool CanGiveBack, bool CanChoose, string Help);

/// <summary>What the panel of a school asks: what do they practice?</summary>
/// <param name="Rows">All that still leads to something. A piece of a closed stage is never here.</param>
/// <param name="IsOwn">The player chose. Else the school takes what is nearest.</param>
/// <param name="Goods">What one lesson uses.</param>
/// <param name="Lesson">What one lesson counts for now.</param>
public sealed record SchoolSheet(IReadOnlyList<PracticeRow> Rows, bool IsOwn, Amounts Goods, string Lesson)
{
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The orders that the rules did not see yet. In a pause and in a shared city a choice shows at once.</param>
    public static SchoolSheet Of(World world, Texts texts, IEnumerable<Order>? waiting = null)
    {
        var goods = Culture.PeopleOf(world).Of(Culture.PeopleOf(world).First(Role.School)).Recipe!.In;
        if (KnowledgeRules.Of(world) is not { } known)
        {
            return new([], false, goods, "");
        }
        var study = Chosen(known, waiting);
        var now = study ?? Schools.Nearest(world, known);
        var rows = Practice.All.Append(Statistic.LessonsGiven).Select(statistic => Row(world, texts, known, statistic, now, study)).OfType<PracticeRow>().ToArray();
        return new(rows, study is not null, goods, now is { } statistic ? PieceCount.EachLesson(texts, statistic) : "");
    }

    /// <summary>What the player wants, with the order that still waits.</summary>
    internal static Statistic? Chosen(CityKnowledge known, IEnumerable<Order>? waiting) => waiting?.OfType<Study>().LastOrDefault() is { } order ? order.Statistic : known.Study;

    private static PracticeRow? Row(World world, Texts texts, CityKnowledge known, Statistic statistic, Statistic? now, Statistic? study)
    {
        if (Practice.Next(world, known, statistic) is not { } next)
        {
            return null;
        }
        var way = Headway.Of(world, known, next);
        var parts = PieceCount.PartsOf(texts, statistic, way);
        var canChoose = statistic != Statistic.LessonsGiven;
        return new(
            statistic, texts[$"practice.{statistic}"], PieceCount.Say(texts, way), way, next.Piece, texts["practice.leads", KnowledgeWords.Inside(KnowledgeWords.Name(texts, next.Piece))],
            statistic == now, statistic == study, canChoose,
            $"{(parts.Count > 0 ? $"{string.Join(", ", parts.Select(part => part.Words))}. " : "")}{PieceCount.EachLesson(texts, statistic)}{(canChoose ? $" {texts["practice.click"]}" : "")}");
    }
}
