using Terra.Sim.Core;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Saves;

// Before format 53, work, lessons, loads and ideas filled one bar for each piece.
public sealed class OldBarTests
{
    [Fact]
    public void A_bar_that_began_is_a_part_from_before_and_no_tree_that_nobody_cut()
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        town.Run(1);
        KnowledgeRules.Change(town.World, 0, now => now with { Pieces = new([new(Piece.Carpentry, Way.Practice, 7, null), new(Piece.FrameSaw, Way.School, 7, null)]) });
        var opened = Step(OldBars.Undo(SavedWorld.Of(SaveFile.Payload(town.World)), piece => piece == nameof(Piece.FrameSaw) ? OldBars.Full / 4 : OldBars.Full));
        var known = KnowledgeRules.Of(opened)!;
        Assert.Equal([Piece.Carpentry], known.Pieces.Items.Select(item => item.Piece));
        var row = Books.Row(Sim.Civilizations.Civilization.Rome, Piece.FrameSaw);
        Assert.Equal(new(row.Number, 0, 0, row.Number / 4), Headway.Of(opened, known, row));
        Assert.Equal(0, Statistics.Of(opened).Total[Statistic.TreesCut]);
        Assert.Null(known.Study);
    }

    // The games of format 51 and 52 had the bar and the statistics. The same tree must not count two times.
    [Theory]
    [InlineData(100, 60, 100, 0)]
    [InlineData(40, 60, 40, 56)]
    [InlineData(0, 60, 0, 96)]
    public void Work_that_the_statistics_counted_already_is_not_also_from_before(int trees, int percent, int work, int before)
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        town.Run(1);
        Statistics.Add(town.World, 0, Statistic.TreesCut, trees);
        KnowledgeRules.Change(town.World, 0, now => now with { Pieces = new([new(Piece.FrameSaw, Way.Practice, 7, null)]) });
        var opened = Step(OldBars.Undo(SavedWorld.Of(SaveFile.Payload(town.World)), _ => OldBars.Full * percent / 100));
        var known = KnowledgeRules.Of(opened)!;
        Assert.Equal(new(160, work, 0, before), Headway.Of(opened, known, Books.Row(Sim.Civilizations.Civilization.Rome, Piece.FrameSaw)));
        Assert.False(known.Knows(Piece.FrameSaw));
    }

    // The old words speak of an idea and of carriers. Both ways are gone, so the story takes the nearest one.
    [Theory]
    [InlineData("Idea", Way.Practice, true)]
    [InlineData("Trade", Way.Lesson, false)]
    public void The_story_of_an_idea_and_of_a_load_goes_on(string old, Way now, bool hasFinder)
    {
        var town = new SmallTown();
        town.Settler(30, 30);
        town.Run(1);
        KnowledgeRules.Change(town.World, 0, known => known with { Pieces = new([new(Piece.Weights, Way.Old, 7, new(3, 0, 0))]) });
        town.World.Set(town.World.Create(), new Notice(NoticeKind.Learned, Severity.Info, new(0, 0), 3, 1, 0, 9_000));
        town.World.Set(town.World.Create(), new Notice(NoticeKind.FewClothes, Severity.Info, new(0, 0), 3, 1, 0, 9_000));
        var saved = OldBars.Undo(SavedWorld.Of(SaveFile.Payload(town.World)));
        saved.RenameValue(typeof(Way).FullName!, nameof(Way.Old), old);
        foreach (var gone in (string[])["Idea", "Trade"])
        {
            Add(saved, typeof(Way).FullName!, gone);
        }
        saved.RenameValue(typeof(NoticeKind).FullName!, nameof(NoticeKind.FewClothes), "NewIdea");
        var opened = Step(saved);
        var story = Assert.Single(KnowledgeRules.Of(opened)!.Pieces.Items);
        Assert.Equal((now, 7L, hasFinder), (story.By, story.At, story.Finder is not null));
        var news = Assert.Single(opened.All<Notice>()).Component;
        Assert.Equal((NoticeKind.Learned, Piece.Weights), (news.Kind, news.Piece));
    }

    private static void Add(SavedWorld saved, string type, string value)
    {
        foreach (var kind in saved.Kinds.Where(kind => kind.Name == type && !kind.Fields.Contains(value)))
        {
            kind.Fields.Add(value);
        }
    }

    private static World Step(SavedWorld saved)
    {
        SaveSteps.All[53 - 2](saved);
        return saved.Build([]);
    }
}
