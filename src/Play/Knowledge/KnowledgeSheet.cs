using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using NoticeKind = Terra.Sim.Notices.NoticeKind;

namespace Terra.Play.Knowledge;

/// <summary>The whole page of the knowledge, ready to draw.</summary>
/// <param name="Summary">How much the city knows.</param>
/// <param name="School">What the school does now, or what a school would give.</param>
/// <param name="Level">Low when the school waits for the player.</param>
/// <param name="NeedsSchool">The city has no school and no site of one.</param>
/// <param name="Cards">All pieces, in the order of their families.</param>
public sealed record KnowledgeSheet(string Summary, string School, Level Level, bool NeedsSchool, IReadOnlyList<PieceCard> Cards)
{
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The orders that the rules did not see yet. In a pause and in a shared city a wish shows at once.</param>
    public static KnowledgeSheet Of(World world, Texts texts, IEnumerable<Order>? waiting = null)
    {
        var cards = KnowledgeWords.Page(world, texts);
        if (waiting?.OfType<Study>().LastOrDefault() is { } wish)
        {
            cards = [.. cards.Select(card => card with { IsWish = card.Piece == wish.Piece })];
        }
        var (school, level, isMissing) = TheSchool(world, texts);
        return new(texts["knowledge.summary", cards.Count(card => card.Nearness == Nearness.Known), cards.Count], school, level, isMissing, cards);
    }

    /// <summary>The piece that the page shows first: the wish, or what the school teaches.</summary>
    public static Piece First(World world) =>
        KnowledgeRules.Of(world) is { Study: not Piece.None and var wish } ? wish
        : Schools.Subject(world, Ownership.FirstCity)?.Piece ?? PieceKinds.All.First(kind => Culture.PeopleOf(world).Row(kind.Piece) is not null).Piece;

    /// <summary>The piece of a message, or null when the message is about something else.</summary>
    public static Piece? Of(World world, Notice notice) => notice.Key switch
    {
        "notice.Learned" => KnowledgeRules.Of(world)?.Pieces.Items.Where(item => item.IsKnown).MaxBy(item => item.At)?.Piece,
        "notice.Forgotten" => (Piece?)RuleNotices.Find(world, NoticeKind.Forgotten)?.Place,
        "notice.NewIdea" => (Piece?)RuleNotices.Find(world, NoticeKind.NewIdea)?.Place,
        "notice.KnowledgeFades" => Memory.AtRisk(world) is [var (piece, _), ..] ? piece.Piece : null,
        _ => null,
    };

    private static (string Words, Level Level, bool IsMissing) TheSchool(World world, Texts texts)
    {
        var schools = world.Ours<Building>().Where(item => item.Component.Role == Role.School).Select(item => item.Entity).ToArray();
        if (schools.Length == 0)
        {
            return (texts["knowledge.no-school"], Level.Good, true);
        }
        if (schools.FirstOrDefault(school => Storage.IsReady(world, school)) is not { Id: > 0 } ready)
        {
            return (texts["knowledge.site", BuildingWords.State(world, texts, schools[0].Id)], Level.Good, false);
        }

        // With several schools, the one that works tells what the city learns.
        var open = schools.FirstOrDefault(school => Storage.IsReady(world, school) && HireSystem.Workers(world, school).Count > 0);
        var state = BuildingWords.State(world, texts, open.Id > 0 ? open.Id : ready.Id);
        if (Schools.Subject(world, Ownership.FirstCity) is not { } subject)
        {
            return ($"{state}.", Level.Good, false);
        }
        // The player reads what would help, and not only what is missing.
        var lack = GoodKinds.All.FirstOrDefault(good => open.Id > 0 && !Schools.MayTake(world, open, good) && texts.Has($"knowledge.more.{good}"));
        var help = lack == Good.None ? "" : $" {texts[$"knowledge.more.{lack}"]}.";
        var left = Learning.StepsLeft(KnowledgeRules.Of(world)!.Find(subject.Piece)?.Progress ?? 0, subject.Lessons);
        return (
            $"{texts["knowledge.teaches", KnowledgeWords.Name(texts, subject.Piece), texts["knowledge.lessons", left]]} {state}.{help}",
            open.Id > 0 ? Level.Good : Level.Low, false);
    }
}
