using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Xunit;

namespace Terra.Sim.Tests.Knowledge;

/// <summary>One piece has one number. The work of the people and the lessons of the school bring it.</summary>
public sealed class CountedKnowledgeTests
{
    private const int Us = Ownership.FirstCity;

    private static readonly BookRow Beams = Books.Row(Civilization.Rome, Piece.Carpentry);

    private static (SmallTown Town, Entity Person) New(int stage = 1)
    {
        var town = new SmallTown(stage: stage);
        var person = town.Person(30, 30);
        town.Run(1);
        return (town, person);
    }

    private static CityKnowledge Known(SmallTown town) => KnowledgeRules.Of(town.World)!;

    private static Headway Of(SmallTown town, Piece piece) => Headway.Of(town.World, Known(town), Books.Row(Civilization.Rome, piece));

    private static Entity School(SmallTown town) => town.Building(BuildingType.School, 40, 40, 2);

    [Fact]
    public void The_last_tree_brings_the_piece_and_who_cut_it_is_the_finder()
    {
        var (town, cutter) = New();
        Statistics.Add(town.World, Us, Statistic.TreesCut, Beams.Number - 1, cutter);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Carpentry));
        Assert.Equal((Beams.Number - 1, 0, 0, 1), (Of(town, Piece.Carpentry).Work, Of(town, Piece.Carpentry).School, Of(town, Piece.Carpentry).Before, Of(town, Piece.Carpentry).Left));
        Statistics.Add(town.World, Us, Statistic.TreesCut, 1, cutter);
        var found = Known(town).Find(Piece.Carpentry)!;
        Assert.Equal((Way.Practice, cutter.Id, town.World.Now), (found.By, found.Finder!.Person, found.At));
    }

    [Fact]
    public void What_people_did_before_the_first_step_counts()
    {
        var (town, cutter) = New(SmallTown.LastStage);
        Statistics.Add(town.World, Us, Statistic.StonesLaid, 1_000, cutter);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Arch));
        KnowledgeRules.Teach(town.World, [Piece.Wedges]);
        Statistics.Add(town.World, Us, Statistic.BuildingsFinished, 1_000, cutter);
        Assert.True(KnowledgeRules.Knows(town.World, Piece.Arch)); // It waited only for the mortar.
    }

    [Fact]
    public void A_lesson_counts_as_work_and_the_statistics_show_no_new_tree()
    {
        var (town, teacher) = New();
        var school = School(town);
        town.Order(new Study(Statistic.TreesCut));
        town.Run(1);
        Schools.EndLesson(town.World, school, teacher);
        Assert.Equal((0, Practice.OfLesson(Statistic.TreesCut)), (Of(town, Piece.Carpentry).Work, Of(town, Piece.Carpentry).School));
        Assert.Equal((0, 1), (Statistics.Of(town.World).Total[Statistic.TreesCut], Statistics.Of(town.World).Total[Statistic.LessonsGiven]));
        while (!KnowledgeRules.Knows(town.World, Piece.Carpentry))
        {
            Schools.EndLesson(town.World, school, teacher);
        }
        var found = Known(town).Find(Piece.Carpentry)!;
        Assert.Equal((Way.School, teacher.Id), (found.By, found.Finder!.Person));
        // The choice is about the trees, and they still lead to something.
        Assert.Equal(Statistic.TreesCut, Known(town).Study);
    }

    [Fact]
    public void A_piece_that_needs_a_school_counts_each_lesson_whatever_it_practices()
    {
        var (town, teacher) = New();
        var school = School(town);
        var row = Books.Row(Civilization.Rome, Piece.Writing);
        Assert.Equal(Statistic.LessonsGiven, row.Statistic);
        for (var lesson = 0; lesson < row.Number; lesson++)
        {
            Assert.False(KnowledgeRules.Knows(town.World, Piece.Writing));
            Schools.EndLesson(town.World, school, teacher);
        }
        Assert.Equal(Way.School, Known(town).Find(Piece.Writing)!.By);
        Assert.Equal(Refusal.WrongPlace, KnowledgeRules.Choose(town.World, Us, Statistic.LessonsGiven));
    }

    [Fact]
    public void With_no_choice_the_school_takes_the_nearest_piece_and_rests_when_nothing_is_left()
    {
        var (town, cutter) = New();
        Statistics.Add(town.World, Us, Statistic.TreesCut, Beams.Number - 1, cutter);
        Assert.Equal(Statistic.TreesCut, Schools.Subject(town.World, Us));

        // Only lessons are missing: the school goes on.
        KnowledgeRules.Teach(town.World, PieceKinds.All.Select(kind => kind.Piece).Where(piece => piece is not (Piece.Writing or Piece.Accounts)));
        Assert.Equal(Statistic.LessonsGiven, Schools.Subject(town.World, Us));
        KnowledgeRules.Teach(town.World, [Piece.Accounts]);
        Assert.Null(Schools.Subject(town.World, Us));
    }

    [Fact]
    public void A_choice_that_leads_to_nothing_more_goes_back_to_the_school()
    {
        var (town, cutter) = New();
        town.Order(new Study(Statistic.ClayDug));
        town.Run(1);
        Assert.Equal(Statistic.ClayDug, Schools.Subject(town.World, Us));
        Statistics.Add(town.World, Us, Statistic.ClayDug, 10_000, cutter);
        Assert.Null(Known(town).Study);
        Assert.Equal(Refusal.WrongPlace, KnowledgeRules.Choose(town.World, Us, Statistic.ClayDug));
        Assert.NotEqual(Statistic.ClayDug, Schools.Subject(town.World, Us));
    }

    [Fact]
    public void A_new_stage_brings_all_that_was_ready_with_one_notice()
    {
        var (town, cutter) = New(stage: 0);
        Statistics.Add(town.World, Us, Statistic.TreesCut, Beams.Number, cutter);
        Statistics.Add(town.World, Us, Statistic.SacksMilled, Books.Row(Civilization.Rome, Piece.Weights).Number, cutter);
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Carpentry));
        Assert.False(KnowledgeRules.Knows(town.World, Piece.Weights));
        StageRules.Open(town.World, 1);
        Discovery.Settle(town.World, Us);
        var news = Assert.Single(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.Learned).Component;
        Assert.Equal([Piece.Carpentry, Piece.Weights], news.Pieces!.Items);
    }

    [Fact]
    public void One_lesson_or_one_building_that_brings_two_pieces_is_one_piece_of_news()
    {
        var (town, teacher) = New();
        Statistics.Add(town.World, Us, Statistic.TreesCut, Beams.Number - 1, teacher);
        Statistics.Add(town.World, Us, Statistic.LessonsGiven, Books.Row(Civilization.Rome, Piece.Writing).Number - 1, teacher);
        Schools.EndLesson(town.World, School(town), teacher);
        Assert.Equal([Piece.Writing, Piece.Carpentry], Learned(town).Pieces!.Items.Order());

        (town, var builder) = New(SmallTown.LastStage);
        KnowledgeRules.Teach(town.World, [Piece.Wedges, Piece.WellPulley]);
        Statistics.Add(town.World, Us, Statistic.StonesLaid, Books.Row(Civilization.Rome, Piece.Crane).Number - 1, builder);
        Statistics.Add(town.World, Us, Statistic.BuildingsFinished, Books.Row(Civilization.Rome, Piece.Mortar).Number - 1, builder);
        var site = town.Site(BuildingType.Temple, 20, 20);
        town.World.Set(site, new Stock(town.World.Get<Building>(site).Kind.Cost));
        Construction.Build(town.World, site, int.MaxValue / 2, builder);
        Assert.Equal([Piece.Mortar, Piece.Arch, Piece.Crane], Learned(town).Pieces!.Items);
    }

    private static Notice Learned(SmallTown town) => Assert.Single(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.Learned).Component;

    // An old game can have a part of the second piece from before. Then that one is nearer than the first one.
    [Fact]
    public void The_next_piece_is_the_one_with_the_least_left()
    {
        var (town, _) = New();
        Assert.Equal(Piece.Carpentry, Practice.Next(town.World, Known(town), Statistic.TreesCut)!.Piece);
        KnowledgeRules.Change(town.World, Us, known => known with { Begun = new([new(Piece.AxeHeads, 900)]) });
        Assert.Equal(Piece.AxeHeads, Practice.Next(town.World, Known(town), Statistic.TreesCut)!.Piece);
    }

    // The place where people do the work must not need the piece that the work brings.
    [Theory]
    [InlineData(Civilization.Rome)]
    [InlineData(Civilization.Egypt)]
    public void No_number_of_a_book_waits_for_its_own_piece(Civilization people)
    {
        var kind = PeopleKinds.Of(people);
        Assert.All(kind.Book, row =>
        {
            Assert.True(row.Number > 0 && (row.Statistic == Statistic.LessonsGiven || Practice.OfLesson(row.Statistic) > 0), $"{row.Piece}");
            Role[] places = row.Statistic switch
            {
                Statistic.TreesCut => [Role.Wood],
                Statistic.SacksHarvested => [Role.Farm],
                Statistic.WildFoodGathered => [Role.Gather],
                Statistic.SacksMilled => [Role.Mill],
                Statistic.LoavesBaked => [Role.Kitchen],
                Statistic.WaterDrawn => [Role.Water],
                Statistic.ClayDug => [Role.Clay],
                Statistic.StonesDug or Statistic.StonesLaid => [Role.Stone],
                Statistic.LessonsGiven => [Role.School],
                _ => [],
            };
            // Such a place is open with no knowledge at all, so nothing can wait for itself.
            Assert.All(places, role => Assert.Contains(kind.All(role), type => Books.Openers(people, type, people).Count == 0));
        });
    }

    [Fact]
    public void Only_a_few_pieces_need_a_school()
    {
        foreach (var people in Enum.GetValues<Civilization>())
        {
            var book = PeopleKinds.Of(people).Book;
            var alone = new HashSet<Piece>();
            while (book.FirstOrDefault(row => row.Statistic != Statistic.LessonsGiven && !alone.Contains(row.Piece) && row.Needs.All(alone.Contains)) is { } next)
            {
                alone.Add(next.Piece);
            }
            Assert.InRange(book.Count - alone.Count, 1, 3);
        }
    }
}
