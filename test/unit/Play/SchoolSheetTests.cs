using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The list "What do they practice?" in the panel of a school.</summary>
public sealed class SchoolSheetTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    public SchoolSheetTests() => _town.Run(1);

    private SchoolSheet Sheet(params Order[] waiting) => SchoolSheet.Of(_town.World, English, waiting);

    private PracticeRow Row(Statistic statistic) => Sheet().Rows.Single(row => row.Statistic == statistic);

    [Fact]
    public void Each_work_says_how_far_it_is_and_what_it_leads_to()
    {
        Statistics.Add(_town.World, 0, Statistic.TreesCut, 16);
        var trees = Row(Statistic.TreesCut);
        Assert.Equal(("Cut trees", "16 of 48", "Leads to: carpentry"), (trees.Name, trees.Number, trees.LeadsTo));
        Assert.Equal("Each lesson counts as 8 trees. Click: the pupils practice this.", trees.Help);

        // The next piece takes the place of the first one, and what is done stays done.
        Statistics.Add(_town.World, 0, Statistic.TreesCut, 32);
        Assert.Equal(("48 of 64", "Leads to: better axe heads"), (Row(Statistic.TreesCut).Number, Row(Statistic.TreesCut).LeadsTo));
        Assert.Equal(Sheet().Rows.Select(row => row.Statistic).Order(), Sheet().Rows.Select(row => row.Statistic));
    }

    [Fact]
    public void With_no_choice_the_school_takes_the_nearest_piece_and_says_that_it_chose()
    {
        Statistics.Add(_town.World, 0, Statistic.StonesDug, 11);
        Assert.False(Sheet().IsOwn);
        Assert.Equal(Statistic.StonesDug, Sheet().Rows.Single(row => row.IsNow).Statistic);
        Assert.Equal("Each lesson counts as 2 stones.", Sheet().Lesson);
        _town.Order(new Study(Statistic.TreesCut));
        _town.Run(1);
        Assert.True(Sheet().IsOwn);
        Assert.Equal(Statistic.TreesCut, Sheet().Rows.Single(row => row.IsNow).Statistic);

        // In a pause, the page shows at once that the choice is given back.
        Assert.False(Sheet(new Study(null)).IsOwn);
        Assert.Equal(Statistic.StonesDug, Sheet(new Study(null)).Rows.Single(row => row.IsNow).Statistic);
    }

    // The bar has two parts. The tip says what each of them is.
    [Fact]
    public void The_tip_says_what_came_from_work_and_what_from_the_school()
    {
        Statistics.Add(_town.World, 0, Statistic.TreesCut, 10);
        KnowledgeRules.Change(_town.World, 0, known => known with { School = known.School.With(Statistic.TreesCut, 16) });
        Assert.Equal("10 cut, 16 from the school. Each lesson counts as 8 trees. Click: the pupils practice this.", Row(Statistic.TreesCut).Help);
    }

    // The right button only gives a choice back. The gold line of the school itself is no choice of the player.
    [Fact]
    public void Only_the_own_choice_of_the_player_can_be_given_back()
    {
        var gold = Sheet().Rows.Single(row => row.IsNow);
        Assert.False(gold.CanGiveBack);
        Assert.True(Sheet(new Study(gold.Statistic)).Rows.Single(row => row.IsNow).CanGiveBack);
        Assert.Single(Sheet(new Study(gold.Statistic)).Rows, row => row.CanGiveBack);
    }

    // Each lesson is one lesson, so a choice of it would only waste the practice.
    [Fact]
    public void The_lessons_stand_in_the_list_and_nobody_chooses_them()
    {
        Assert.Equal(("Give lessons", false), (Row(Statistic.LessonsGiven).Name, Row(Statistic.LessonsGiven).CanChoose));
        Assert.All(Sheet().Rows.Where(row => row.Statistic != Statistic.LessonsGiven), row => Assert.True(row.CanChoose));
    }

    [Fact]
    public void A_work_that_leads_to_nothing_more_goes_away()
    {
        KnowledgeRules.Teach(_town.World, [Piece.Wedges]);
        Assert.DoesNotContain(Sheet().Rows, row => row.Statistic == Statistic.StonesDug);
        KnowledgeRules.Teach(_town.World, PieceKinds.All.Select(kind => kind.Piece));
        Assert.Empty(Sheet().Rows);
        Assert.Equal((false, ""), (Sheet().IsOwn, Sheet().Lesson));
        Assert.Equal((1, 1), (Sheet().Goods[Good.Bread], Sheet().Goods[Good.Wood]));
    }

    [Fact]
    public void A_village_reads_nothing_of_a_piece_of_a_closed_stage()
    {
        var town = new SmallTown(stage: 0);
        town.Run(1);
        Assert.DoesNotContain(SchoolSheet.Of(town.World, English).Rows, row => Sleepers.IsHidden(town.World, Ownership.FirstCity, row.Next));
        Assert.Equal((Statistic.StonesDug, Piece.Wedges), SchoolSheet.Of(town.World, English).Rows.Where(row => row.Statistic == Statistic.StonesDug).Select(row => (row.Statistic, row.Next)).Single());
    }
}
