using Terra.Play.History;
using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

public sealed class KnowledgeWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private PieceCard Card(Piece piece) => KnowledgeWords.Page(_town.World, English).Single(card => card.Piece == piece);

    // What people did, with no person who did it.
    private void Did(Statistic statistic, int number)
    {
        Statistics.Add(_town.World, 0, statistic, number);
        _town.Run(1);
    }

    // What so many lessons added, as the school does it.
    private void Practiced(Statistic statistic, int number) => KnowledgeRules.Change(_town.World, 0, known => known with { School = known.School.With(statistic, number) });

    private void Know(params Learning[] pieces) => KnowledgeRules.Change(_town.World, 0, known => pieces.Aggregate(known, (all, piece) => all.With(piece)));

    private string[] News(NoticeKind kind) => [.. CityWords.Notices(_town.World, English).Where(notice => notice.Key == $"notice.{kind}").Select(notice => notice.Text)];

    [Fact]
    public void The_page_says_what_is_known_what_is_near_and_why()
    {
        var baker = _town.Settler(30, 30);
        _town.Run(1);
        Know(new Learning(Piece.Mortar, Way.Practice, 2 * Calendar.TicksPerYear, new(baker.Id, 0, 0)));
        Did(Statistic.LoavesBaked, 50);
        var (known, near, far) = (Card(Piece.Mortar), Card(Piece.DomeOven), Card(Piece.Arch));
        Assert.Equal((Nearness.Known, Nearness.Near, Nearness.Far), (known.Nearness, near.Nearness, far.Nearness));
        Assert.Equal($"Year 3: {PersonWords.Name(_town.World, English, baker.Id)} found it at work", known.Story);
        Assert.Null(known.Count);
        Assert.Equal(("Loaves baked", "50 of 110", "Each batch gives 9 loaves, not 8"), (near.Count!.Name, near.Count.Number, near.Gives));
        Assert.Equal(["Wedges for stone"], far.Needs);
        Assert.Equal("It opens: Temple and Stone bridge", far.Gives);
        Assert.Equal(["A neighbor who knows it can teach it in a deal."], far.Ways);
        Assert.Equal("Or in a school: 18 lessons, with 18 logs and 18 loaves.", far.Count!.Lesson);
        Assert.Equal(21, KnowledgeWords.Page(_town.World, English).Count);
        Assert.Empty(KnowledgeWords.Page(new SmallTown().World, English));
    }

    // Work and lessons are never mixed: the page of the statistics counts only the work.
    [Fact]
    public void A_piece_shows_one_number_and_where_it_comes_from()
    {
        _town.Run(1);
        Did(Statistic.TreesCut, 10);
        var alone = Card(Piece.AxeHeads).Count!;
        Assert.Equal(("Trees cut", "10 of 64"), (alone.Name, alone.Number));
        Assert.Empty(alone.Parts);
        Assert.Equal("Or in a school: 7 lessons, with 7 logs and 7 loaves.", alone.Lesson);
        Assert.Equal("Nobody cuts trees now", alone.Idle);
        Practiced(Statistic.TreesCut, 16);
        KnowledgeRules.Change(_town.World, 0, known => known with { Begun = new([new(Piece.AxeHeads, 100)]) });
        var both = Card(Piece.AxeHeads).Count!;
        Assert.Equal(("32 of 64", "10 cut, 16 from the school, 6 from before"), (both.Number, string.Join(", ", both.Parts.Select(part => part.Words))));
        Assert.Equal("10", StatisticWords.Of(_town.World, English).Rows.Single(row => row.Statistic == Statistic.TreesCut).Total);

        // A piece of the lessons counts each one, so no practice brings it.
        Assert.Equal(("Each lesson counts, whatever the pupils practice.", null), (Card(Piece.Writing).Count!.Lesson, Card(Piece.Writing).Practice));
        Assert.Equal(Statistic.TreesCut, Card(Piece.FrameSaw).Practice);
    }

    [Fact]
    public void A_number_that_waits_for_another_piece_says_which_one()
    {
        _town.Run(1);
        Did(Statistic.StonesLaid, 90);
        var arch = Card(Piece.Arch);
        Assert.Equal(("70 of 70", "", null), (arch.Count!.Number, arch.Count.Lesson, arch.Count.Idle));
        Assert.Equal("First: Lime mortar and wedges for stone.", KnowledgeWords.First(English, arch));
        Assert.DoesNotContain(arch.Ways, way => way.Contains("lesson", StringComparison.Ordinal));
    }

    [Fact]
    public void Nobody_reads_that_a_work_stands_still_while_somebody_has_it()
    {
        _town.Run(1);
        var camp = _town.Building(BuildingType.WoodCamp, 20, 20);
        Assert.NotNull(Card(Piece.AxeHeads).Count!.Idle);
        _town.World.Set(_town.Settler(30, 30), new Sim.Work.Job(camp.Id, true));
        Assert.Null(Card(Piece.AxeHeads).Count!.Idle);
    }

    [Fact]
    public void The_locked_card_and_the_page_say_which_work_brings_a_piece_and_how_far_it_is()
    {
        _town.Run(1);
        Did(Statistic.TreesCut, 16);
        Assert.Equal("Trees cut: 16 of 48\nClick: see what brings it", Terra.Play.Build.BuildingCards.Of(_town.World, English, BuildingType.TimberHouse).Note);

        // Its first step is missing, and the card says so.
        Assert.Equal("Baskets of clay dug: 0 of 30\nFirst: Lime mortar.", KnowledgeWords.HowToLearn(_town.World, English, Piece.Bricks));
    }

    [Fact]
    public void Each_number_of_a_book_has_its_words()
    {
        string[] topics = ["statistic", "practice", "lesson", "counted", "idle"];
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(Enum.GetValues<Civilization>().SelectMany(people => PeopleKinds.Of(people).Book), row => Assert.All(topics, topic => Assert.True(texts.Has($"{topic}.{row.Statistic}"), $"{topic}.{row.Statistic}")));
        }
    }

    [Fact]
    public void The_gain_of_a_second_piece_counts_from_the_first_one()
    {
        _town.Run(1);
        Know(new Learning(Piece.SeedRows, Way.School, 0, null));
        Assert.Equal("In ten minutes of work, a person sows 250 plots, not 200", Card(Piece.SeedRows).Gives);
        Assert.Equal("In ten minutes of work, a person sows 300 plots, not 250", Card(Piece.Plough).Gives);
        Assert.Equal("In ten minutes of work, a full school gives 12 lessons, not 10", Card(Piece.Writing).Gives);
    }

    // The bucket of the later well fills two jars, so the number is only true with the name of the well.
    [Theory]
    [InlineData(Civilization.Egypt, Piece.Shaduf, new BuildingType[0], "at the well, a person draws 195 jars, not 150")]
    [InlineData(Civilization.Egypt, Piece.Shaduf, new[] { BuildingType.Well }, "at the well, a person draws 195 jars, not 150")]
    public void The_gain_of_water_counts_at_the_best_well_of_the_city(Civilization people, Piece piece, BuildingType[] wells, string text)
    {
        Culture.Settle(_town.World, people);
        foreach (var (at, type) in wells.Index())
        {
            _town.Building(type, 30 + (at * 8), 30);
        }
        Assert.Equal($"In ten minutes of work {text}", KnowledgeWords.Gives(_town.World, English, PieceKinds.Of(piece)));
    }

    // The pulley hangs over the lined well, so the card of that well says how much more water it gives.
    [Fact]
    public void In_Rome_the_pulley_opens_a_well_and_promises_no_other_gain() =>
        Assert.Equal("It opens: Well", KnowledgeWords.Gives(_town.World, English, PieceKinds.Of(Piece.WellPulley)));

    [Fact]
    public void A_building_that_nobody_knows_says_what_is_missing()
    {
        _town.Run(1);
        Assert.Equal("Not known yet: fired bricks", KnowledgeWords.Missing(_town.World, English, BuildingType.BrickHouse));
        Assert.Equal("First: Lime mortar and wedges for stone.", KnowledgeWords.First(English, Card(Piece.Arch)));
        Assert.Null(KnowledgeWords.First(English, Card(Piece.Mortar)));
        Assert.Null(KnowledgeWords.Missing(_town.World, English, BuildingType.Hut));
        Assert.Null(KnowledgeWords.Missing(new SmallTown().World, English, BuildingType.BrickHouse));
    }

    [Fact]
    public void The_news_names_the_person_also_after_the_death()
    {
        var baker = _town.Settler(30, 30);
        var other = _town.Settler(31, 30);
        _town.Run(1);
        var name = PersonWords.Name(_town.World, English, baker.Id);
        Discovery.Learn(_town.World, 0, Piece.DomeOven, Way.Practice, baker);
        _town.World.Destroy(baker);
        Assert.Equal([$"New knowledge: The dome oven. {name} found it at work. Each batch gives 9 loaves, not 8"], News(NoticeKind.Learned));
        Assert.False(CityWords.Notices(_town.World, English).Single(notice => notice.Key == "notice.Learned").HasPlace);
        Discovery.Learn(_town.World, 0, Piece.Wedges, Way.Lesson, other);
        Assert.Equal(2, News(NoticeKind.Learned).Length);
    }

    // A new stage can bring some pieces at once. One line says it, and not a list of notices.
    [Fact]
    public void Pieces_that_come_together_are_one_piece_of_news()
    {
        _town.Settler(30, 30);
        _town.Run(1);
        Statistics.Add(_town.World, 0, Statistic.TreesCut, 64);
        Assert.StartsWith("New knowledge: Carpentry and better axe heads. Now we can build: Timber house, ", Assert.Single(News(NoticeKind.Learned)), StringComparison.Ordinal);
    }

    [Fact]
    public void No_sentence_of_the_feature_shows_a_key_or_an_empty_place()
    {
        var person = _town.Settler(30, 30);
        var school = _town.Building(BuildingType.School, 20, 20);
        _town.World.Set(person, new Sim.Work.Job(school.Id, true));
        _town.Run(1);
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            List<string> all = [BuildingWords.State(_town.World, texts, school.Id), BuildingWords.Recipe(_town.World, texts, BuildingKinds.Of(BuildingType.School, Civilization.Rome))!, PersonWords.Job(_town.World, texts, person.Id)];
            foreach (var card in KnowledgeWords.Page(_town.World, texts))
            {
                all.AddRange([card.Name, card.Gives, .. card.Ways, .. card.Needs]);
            }
            foreach (var count in Card(Piece.AxeHeads).Count is { } one ? new[] { one } : [])
            {
                all.AddRange([count.Name, count.Number, count.Lesson, count.Idle!]);
            }
            var sheet = SchoolSheet.Of(_town.World, texts);
            all.AddRange([sheet.Lesson, .. sheet.Rows.SelectMany(row => (string[])[row.Name, row.Number, row.LeadsTo, row.Help])]);
            Assert.All(all, text => Assert.DoesNotMatch(@"[a-z]\.[A-Z]|\{|^$", text));
        }
        Assert.Equal("1 log and 1 loaf → 1 lesson", BuildingWords.Recipe(_town.World, English, BuildingKinds.Of(BuildingType.School, Civilization.Rome)));
    }

    // The imperium holds the knowledge, so a death takes nothing away, and no page or notice may warn of it.
    [Fact]
    public void A_known_piece_reads_the_same_when_nobody_of_its_time_lives()
    {
        var old = _town.Settler(30, 30);
        _town.Run(1);
        Discovery.Learn(_town.World, 0, Piece.Weights, Way.School, old);
        var before = Card(Piece.Weights);
        Assert.Equal((Nearness.Known, $"Year 1: {PersonWords.Name(_town.World, English, old.Id)} taught it in the school"), (before.Nearness, before.Story));
        _town.World.Destroy(old);
        _town.Settler(31, 30);
        _town.Run(100);
        Assert.Equal((before.Nearness, before.Story), (Card(Piece.Weights).Nearness, Card(Piece.Weights).Story));
        Assert.DoesNotContain(CityWords.AllNotices(_town.World, English), notice => notice.Piece != Piece.None && notice.Key != "notice.Learned");

        // Nobody saw the day of what the people always knew.
        KnowledgeRules.Teach(_town.World, [Piece.Mortar]);
        Assert.Equal("Your people have known it for a long time", Card(Piece.Mortar).Story);

        // Some old saves lost the day of a lesson, and a teacher of another people has no name here.
        Know(new Learning(Piece.Wedges, Way.Lesson, -1, null));
        Assert.Equal("Somebody came from a neighbor and taught it", Card(Piece.Wedges).Story);
    }

    [Theory]
    [InlineData("en", @"\b(forg[eo]t|lost\b|nobody alive|remember)")]
    [InlineData("es", @"\b(olvid|perd|pierd|nadie vivo|recuerd)")]
    public void No_text_about_knowledge_speaks_of_forgetting(string language, string words)
    {
        var texts = Texts.Load(language);
        string[] topics = ["knowledge.", "way.", "piece.", "gain.", "state.school", "brief.school", "brief.knowledge", "about.School", "tutorial.School", "notice.Learned", "practice.", "lesson.", "counted.", "idle.", "deal.help.Knowledge"];
        var about = texts.Keys.Where(key => topics.Any(topic => key.StartsWith(topic, StringComparison.Ordinal))).ToArray();
        Assert.True(about.Length > 80, $"{about.Length}");
        Assert.All(about, key => Assert.DoesNotMatch($"(?i){words}", texts[key]));
    }

    [Fact]
    public void The_page_follows_the_school_from_the_first_wish_to_the_last_lesson()
    {
        _town.Settler(30, 30);
        _town.Run(1);
        KnowledgeSheet Sheet(params Order[] waiting) => KnowledgeSheet.Of(_town.World, English, waiting);
        Assert.Equal((0, 21, true), (Sheet().Cards.Count(card => card.Nearness == Nearness.Known), Sheet().Cards.Count, Sheet().NeedsSchool));
        Assert.Equal("There is no school", Sheet().Now.Words);
        Assert.StartsWith("There is no school yet.", Sheet().Now.More);

        // In a pause the rules did not see the order yet, and the page shows the choice at once.
        Assert.Equal(Piece.Carpentry, Sheet(new Study(Statistic.StonesDug), new Study(Statistic.TreesCut)).Cards.Single(card => card.IsWish).Piece);
        Assert.True(Sheet(new Study(Statistic.TreesCut)).Cards.Single(card => card.Piece == Piece.AxeHeads).IsPracticed);
        Assert.DoesNotContain(Sheet().Cards, card => card.IsWish);
        Assert.Equal(Piece.SeedRows, KnowledgeSheet.First(_town.World));
        _town.Order(new Study(Statistic.StonesDug));
        _town.Run(1);
        Assert.Equal(Piece.Wedges, KnowledgeSheet.First(_town.World));

        var site = _town.Site(BuildingType.School, 10, 20);
        Assert.False(Sheet().NeedsSchool);
        Assert.StartsWith("The school is coming: ", Sheet().Now.More);
        Assert.Equal(("The school is coming", site.Id), (Sheet().Now.Words, Sheet().Now.Helper));
        _town.World.Destroy(site);
        var school = _town.Building(BuildingType.School, 20, 20);
        Assert.Equal((Level.Low, "Homes need bread first"), (Sheet().Now.Level, Sheet().Now.Words));

        // With bread for all and the goods of a lesson, only the teacher is missing.
        var store = _town.Building(BuildingType.Store, 40, 20, 0, (Good.Bread, 80), (Good.Wood, 40));
        _town.World.Set(school, new Stock(Amounts.Of((Good.Bread, 1), (Good.Wood, 1))));
        Assert.Equal((Level.Low, "Nobody works here", "The school practices: Dig stone. Each lesson counts as 2 stones. Nobody works here yet."), (Sheet().Now.Level, Sheet().Now.Words, Sheet().Now.More));
        _town.World.Destroy(store);
        _town.World.Set(school, Stock.Empty);
        _town.World.Set(_town.Settler(31, 30), new Sim.Work.Job(school.Id, true));
        Assert.Equal((Level.Good, "Homes need bread first", "The school practices: Dig stone. Each lesson counts as 2 stones. The homes need the bread first. Another farm or oven helps."), (Sheet().Now.Level, Sheet().Now.Words, Sheet().Now.More));
        Know([.. PieceKinds.All.Select(kind => new Learning(kind.Piece, Way.Old, 0, null))]);
        Assert.All(Sheet().Cards, card => Assert.Equal((Nearness.Known, null), (card.Nearness, card.Count)));
        Assert.Equal((25, "There is nothing new to practice now."), (Sheet().Cards.Count, Sheet().Now.More));
    }

    [Fact]
    public void A_message_about_knowledge_leads_to_its_piece()
    {
        var person = _town.Settler(30, 30);
        _town.Run(1);
        Piece Of(NoticeKind kind) => CityWords.AllNotices(_town.World, English).Single(notice => notice.Key == $"notice.{kind}").Piece;
        Discovery.Learn(_town.World, 0, Piece.Wedges, Way.Practice, person);
        Assert.Equal(Piece.Wedges, Of(NoticeKind.Learned));
    }

    [Fact]
    public void A_school_says_why_it_waits()
    {
        var school = _town.Building(BuildingType.School, 20, 20);
        _town.World.Set(_town.Settler(30, 30), new Sim.Work.Job(school.Id, true));
        _town.Run(1);
        Assert.Equal("The homes need the bread first", BuildingWords.State(_town.World, English, school.Id));
        Know([.. PieceKinds.All.Select(kind => new Learning(kind.Piece, Way.Old, 0, null))]);
        Assert.StartsWith("There is nothing new to practice now", BuildingWords.State(_town.World, English, school.Id));
    }
}
