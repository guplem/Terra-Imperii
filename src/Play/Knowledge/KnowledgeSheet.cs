using Terra.Play.Cities;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using NoticeKind = Terra.Sim.Notices.NoticeKind;

namespace Terra.Play.Knowledge;

/// <summary>The whole page of the knowledge, ready to draw.</summary>
/// <param name="Now">What the school does now, or that there is none.</param>
/// <param name="NeedsSchool">The city has no school and no site of one, and it can build one.</param>
/// <param name="Cards">All pieces, in the order of their families.</param>
public sealed record KnowledgeSheet(PageNow Now, bool NeedsSchool, IReadOnlyList<PieceCard> Cards)
{
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The orders that the rules did not see yet. In a pause and in a shared city a wish shows at once.</param>
    public static KnowledgeSheet Of(World world, Texts texts, IEnumerable<Order>? waiting = null)
    {
        var cards = KnowledgeWords.Page(world, texts);
        if (KnowledgeRules.Of(world) is { } known)
        {
            var study = SchoolSheet.Chosen(known, waiting);
            cards = [.. cards.Select(card => card with { IsWish = KnowledgeWords.IsWished(world, known, study, card.Piece), IsPracticed = study is not null && study == card.Practice })];
        }
        var (now, isMissing) = TheSchool(world, texts);
        return new(now, isMissing, cards);
    }

    /// <summary>The piece that the page shows first: what the school brings next.</summary>
    public static Piece First(World world) =>
        (KnowledgeRules.Of(world) is { } known && Schools.Subject(world, Ownership.FirstCity) is { } practiced ? Practice.Next(world, known, practiced)?.Piece : null)
            ?? PieceKinds.All.First(kind => Culture.PeopleOf(world).Row(kind.Piece) is not null && !Sleepers.IsHidden(world, Ownership.FirstCity, kind.Piece)).Piece;

    private static (PageNow Now, bool IsMissing) TheSchool(World world, Texts texts)
    {
        var schools = world.Ours<Building>().Where(item => item.Component.Role == Role.School).Select(item => item.Entity).ToArray();
        if (schools.Length == 0)
        {
            // No button leads to a school that the menu does not have yet.
            var later = KnowledgeWords.SchoolStage(world, texts);
            return (new(texts["brief.knowledge.no-school"], Level.Good, later is null ? texts["knowledge.no-school"] : texts["knowledge.school-later", later]), later is null);
        }
        if (schools.FirstOrDefault(school => Storage.IsReady(world, school)) is not { Id: > 0 } ready)
        {
            return (new(texts["brief.knowledge.site"], Level.Good, texts["knowledge.site", BuildingWords.State(world, texts, schools[0].Id)], schools[0].Id), false);
        }

        // With several schools, the one that works tells what the city learns.
        var open = schools.FirstOrDefault(school => Storage.IsReady(world, school) && HireSystem.Workers(world, school).Count > 0);
        var school = open.Id > 0 ? open.Id : ready.Id;
        var state = BuildingWords.State(world, texts, school);
        var brief = BuildingNow.Of(world, texts, school);
        if (Schools.Subject(world, Ownership.FirstCity) is not { } subject)
        {
            return (new(brief.Words, brief.Level, $"{state}.", school), false);
        }
        // The player reads what would help, and not only what is missing.
        var lack = GoodKinds.All.FirstOrDefault(good => open.Id > 0 && !Schools.MayTake(world, open, good) && texts.Has($"knowledge.more.{good}"));
        var help = lack == Good.None ? "" : $" {texts[$"knowledge.more.{lack}"]}.";
        var practice = texts[$"practice.{subject}"];
        var isWaiting = open.Id == 0 || lack != Good.None;
        return (
            new(
                isWaiting ? brief.Words : subject == Statistic.LessonsGiven ? practice : texts["knowledge.practices.now", practice], open.Id > 0 ? Level.Good : Level.Low,
                $"{texts["knowledge.practices", practice]} {PieceCount.EachLesson(texts, subject)} {state}.{help}", school),
            false);
    }
}
