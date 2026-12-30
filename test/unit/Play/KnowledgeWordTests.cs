using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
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

    private void Know(params Learning[] pieces) => KnowledgeRules.Change(_town.World, 0, known => pieces.Aggregate(known, (all, piece) => all.With(piece)));

    private string[] News(NoticeKind kind) => [.. CityWords.Notices(_town.World, English).Where(notice => notice.Key == $"notice.{kind}").Select(notice => notice.Text)];

    [Fact]
    public void The_page_says_what_is_known_what_is_near_and_why()
    {
        var baker = _town.Settler(30, 30);
        _town.Run(1);
        _town.Order(new Study(Piece.Arch));
        Know(new Learning(Piece.Mortar, Learning.Full, Way.Practice, 5, new(baker.Id, 0, 0), new([baker.Id])), new Learning(Piece.DomeOven, Learning.Full / 4, Way.Idea, -1, null, Holders.None));
        _town.Run(1);
        var (known, near, far) = (Card(Piece.Mortar), Card(Piece.DomeOven), Card(Piece.Arch));
        Assert.Equal((Nearness.Known, Nearness.Near, Nearness.Far), (known.Nearness, near.Nearness, far.Nearness));
        Assert.Equal($"{PersonWords.Name(_town.World, English, baker.Id)} found it at work", known.Story);
        Assert.Equal((0.25f, "Each batch gives 9 loaves, not 8"), (near.Share, near.Gives));
        Assert.Equal(["Wedges for stone"], far.Needs);
        Assert.True(far.IsWish);
        Assert.Equal("It opens: Temple and Stone bridge", far.Gives);
        Assert.Equal("School: 18 lessons, with 18 logs and 18 loaves.", far.Ways[0]);
        Assert.Equal(3, far.Ways.Count);
        Assert.Equal(21, KnowledgeWords.Page(_town.World, English).Count);
        Assert.Empty(KnowledgeWords.Page(new SmallTown().World, English));
    }

    // Most first pieces come from work with no school, and the player only sees it when the first view says so.
    [Fact]
    public void The_locked_card_and_the_page_say_which_work_brings_a_piece_and_how_far_it_is()
    {
        _town.Run(1);
        Know(new Learning(Piece.Carpentry, Learning.Full * 2 / 5, Way.Practice, -1, null, Holders.None));
        const string Work = "Your people learn this by cutting wood: 40%";
        Assert.Equal(Work, Card(Piece.Carpentry).AtWork);
        Assert.Equal($"{Work}\nClick: see all ways to learn it", Terra.Play.Build.BuildingCards.Of(_town.World, English, BuildingType.TimberHouse).Note);

        // Its first step is missing, so no work counts yet.
        Assert.Null(Card(Piece.Bricks).AtWork);
        Assert.Null(Card(Piece.Writing).AtWork);
        foreach (var texts in new[] { English, Texts.Load("es") })
        {
            Assert.All(new[] { Civilization.Rome, Civilization.Egypt }.SelectMany(people => PeopleKinds.Of(people).Book).Where(row => row.Practice > 0), row => Assert.True(texts.Has($"skill.by.{row.Skill}"), $"{row.Skill}"));
        }
    }

    [Fact]
    public void The_gain_of_a_second_piece_counts_from_the_first_one()
    {
        _town.Run(1);
        Know(new Learning(Piece.SeedRows, Learning.Full, Way.School, 0, null, Holders.None));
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
        Know(new Learning(Piece.Bricks, Learning.Full / 2, Way.School, -1, null, Holders.None));
        Assert.Equal(
            ["School: 6 lessons, with 6 logs and 6 loaves.", "Practice: Building. It counts after the first step.", "Deals: 12 loads of goods with a neighbor who knows it. The carriers teach one thing at a time."],
            Card(Piece.Bricks).Ways);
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
        Discovery.Add(_town.World, 0, Piece.DomeOven, Learning.Full, Way.Idea, baker, () => [baker.Id]);
        _town.World.Destroy(baker);
        Assert.Equal([$"New knowledge: The dome oven. It was an idea of {name}. Each batch gives 9 loaves, not 8"], News(NoticeKind.Learned));
        Assert.False(CityWords.Notices(_town.World, English).Single(notice => notice.Key == "notice.Learned").HasPlace);
        Discovery.Add(_town.World, 0, Piece.Wedges, Learning.Full, Way.Trade, other, () => [other.Id]);
        Assert.Equal(2, News(NoticeKind.Learned).Length);
        _town.Run(100);
        Assert.Contains("Nobody alive knows this: The dome oven", News(NoticeKind.KnowledgeFades)[0]);
        Assert.EndsWith("Also in danger: 1 more", News(NoticeKind.KnowledgeFades)[0]);
        _town.Building(BuildingType.School, 20, 20);
        Assert.Empty(News(NoticeKind.KnowledgeFades));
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
            foreach (var kind in (NoticeKind[])[NoticeKind.Learned, NoticeKind.NewIdea, NoticeKind.Forgotten, NoticeKind.KnowledgeFades])
            {
                foreach (var count in (int[])[1, 3])
                {
                    all.Add(KnowledgeWords.Say(_town.World, texts, new(kind, Severity.Info, new(0, 0), person.Id, count, 0, 1, Piece: Piece.DomeOven)));
                }
            }
            Assert.All(all, text => Assert.DoesNotMatch(@"[a-z]\.[A-Z]|\{|^$", text));
        }
        Assert.Equal("1 log and 1 loaf → 1 lesson", BuildingWords.Recipe(_town.World, English, BuildingKinds.Of(BuildingType.School, Civilization.Rome)));
    }

    [Fact]
    public void The_page_says_who_knows_a_piece_and_warns_before_it_is_lost()
    {
        var people = Enumerable.Range(0, 5).Select(i => _town.Settler(30 + i, 30)).ToArray();
        _town.Run(1);
        PieceHolders With(int count)
        {
            Know(new Learning(Piece.Writing, Learning.Full, Way.Trade, 0, null, new(people.Take(count).Select(person => person.Id))));
            return Card(Piece.Writing).Who!;
        }
        string Name(int number) => PersonWords.Name(_town.World, English, people[number].Id);
        Assert.Null(Card(Piece.Writing).Who);
        Assert.Equal((false, $"Known by {Name(0)}, {Name(1)}, {Name(2)} and 2 more"), (With(5).IsInDanger, With(5).Text));
        Assert.Equal((false, $"Known by {Name(0)} and {Name(1)}"), (With(2).IsInDanger, With(2).Text));
        Assert.Equal([people[0].Id, people[1].Id], With(2).People);
        Assert.Equal((true, $"Only {Name(0)} knows this. Build a school, so that the city does not forget it"), (With(1).IsInDanger, With(1).Text));
        Assert.Equal((true, "Nobody alive knows this. There is still time: a school saves it"), (With(0).IsInDanger, With(0).Text));
        _town.Building(BuildingType.School, 20, 20);
        Assert.Equal((false, "Nobody alive knows this, but the school or the building itself keeps it"), (With(0).IsInDanger, With(0).Text));
        Assert.Equal((false, $"Known by {Name(0)}"), (With(1).IsInDanger, With(1).Text));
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
        Assert.Equal((10, 10, 10), Sheet().Cards.Single(card => card.Piece == Piece.Mortar).Price is var (lessons, goods) ? (lessons, goods[Good.Wood], goods[Good.Bread]) : default);

        // In a pause the rules did not see the order yet, and the page shows the wish at once.
        Assert.Equal(Piece.Bricks, Sheet(new Study(Piece.Arch), new Study(Piece.Bricks)).Cards.Single(card => card.IsWish).Piece);
        Assert.DoesNotContain(Sheet().Cards, card => card.IsWish);
        Assert.Equal(Piece.SeedRows, KnowledgeSheet.First(_town.World));
        _town.Order(new Study(Piece.Bricks));
        _town.Run(1);
        Assert.Equal(Piece.Bricks, KnowledgeSheet.First(_town.World));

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
        Assert.Equal((Level.Low, "Nobody works here", "The school teaches: Lime mortar. 10 lessons are left. Nobody works here yet."), (Sheet().Now.Level, Sheet().Now.Words, Sheet().Now.More));
        _town.World.Destroy(store);
        _town.World.Set(school, Stock.Empty);
        _town.World.Set(_town.Settler(31, 30), new Sim.Work.Job(school.Id, true));
        Know(new Learning(Piece.Mortar, Learning.Full - 1, Way.School, -1, null, Holders.None));
        Assert.Equal((Level.Good, "Homes need bread first", "The school teaches: Lime mortar. One lesson is left. The homes need the bread first. Another farm or oven helps."), (Sheet().Now.Level, Sheet().Now.Words, Sheet().Now.More));
        Know([.. PieceKinds.All.Select(kind => new Learning(kind.Piece, Learning.Full, Way.Old, 0, null, Holders.None))]);
        Assert.All(Sheet().Cards, card => Assert.Equal((Nearness.Known, 0), (card.Nearness, card.Price.Lessons)));
        Assert.Equal((25, "The city knows all that is near. The school keeps it."), (Sheet().Cards.Count, Sheet().Now.More));
    }

    [Fact]
    public void A_message_about_knowledge_leads_to_its_piece()
    {
        var person = _town.Settler(30, 30);
        _town.Run(1);
        Piece Of(NoticeKind kind) => CityWords.AllNotices(_town.World, English).Single(notice => notice.Key == $"notice.{kind}").Piece;
        Discovery.Add(_town.World, 0, Piece.Wedges, Learning.Full, Way.Practice, person, () => [person.Id]);
        Assert.Equal(Piece.Wedges, Of(NoticeKind.Learned));
        _town.Run(100);
        Assert.Equal(Piece.Wedges, Of(NoticeKind.KnowledgeFades));
        Sim.Notices.News.Report(_town.World, NoticeKind.Forgotten, Sim.Notices.Severity.Warning, new(0, 0), piece: Piece.Herbs);
        Assert.Equal(Piece.Herbs, Of(NoticeKind.Forgotten));
        Sim.Notices.News.Report(_town.World, NoticeKind.NewIdea, Sim.Notices.Severity.Info, new(0, 0), person.Id, piece: Piece.DomeOven);
        Assert.Equal(Piece.DomeOven, Of(NoticeKind.NewIdea));
        Assert.Contains($"{PersonWords.Name(_town.World, English, person.Id)} had a good idea at work. Closer now: The dome oven", CityWords.AllNotices(_town.World, English).Select(notice => notice.Text));
    }

    [Fact]
    public void The_goal_of_the_market_names_its_lesson_and_the_goal_of_a_good_life_waits_for_it()
    {
        _town.Run(1);
        GoalTests.FirstLoaves(_town.World);
        var goals = new GoalList();
        for (var i = 0; i < Goals.Steps(_town.World).Count - 1; i++)
        {
            var goal = Goals.Steps(_town.World)[i];
            for (var copy = 0; copy < goal.Count && goal.Types.Count > 0 && !goal.Roles.Contains(Role.Market); copy++)
            {
                _town.Building(goal.Types[0], 5 + (i * 7), 20 + (copy * 8));
            }
        }
        goals.Update(_town.World);
        string Now() => Goals.Words(_town.World, English, goals.Current);
        Assert.Equal($"The first coins: a market needs the piece \"{KnowledgeWords.Name(English, Piece.Weights)}\". Choose it for the school on the page of the knowledge (K).", Now());
        _town.Order(new Study(Piece.Weights));
        _town.Run(1);
        Assert.StartsWith("The first coins: the school teaches", Now());
        KnowledgeRules.Teach(_town.World, [Piece.Weights]);
        goals.Update(_town.World);
        Assert.StartsWith("The first coins: build a market near the homes (B, Town", Now());

        // The wishes of the people have their time when there is no goal.
        _town.Building(BuildingType.Market, 60, 20);
        goals.Update(_town.World);
        Assert.Equal((-1, false), (goals.Current, goals.IsOver));
        KnowledgeRules.Teach(_town.World, [Piece.Arch]);
        goals.Update(_town.World);
        Assert.StartsWith("A good life: build a temple", Now());

        // Only now the message about the good life is true.
        _town.Building(BuildingType.Temple, 60, 32);
        goals.Update(_town.World);
        Assert.Equal((-1, true), (goals.Current, goals.IsOver));
    }

    // In the first spring nobody speaks of the winter yet, and a school would take the wood.
    [Fact]
    public void The_goal_of_the_school_waits_for_the_wood_of_the_first_winter()
    {
        var school = BuildTheGoalsBeforeTheSchool();
        var goals = new GoalList();
        goals.Update(_town.World);
        Assert.Equal((-1, false), (goals.Current, goals.IsOver));
        _town.WaitUntil(Calendar.TicksPerDay);
        AddFamily();
        goals.Update(_town.World);
        Assert.True(Goals.IsWood(_town.World, goals.Current));
        _town.Building(BuildingType.Store, 50, 50, 0, (Good.Wood, 9));
        goals.Update(_town.World);
        Assert.Equal(school, goals.Current);
    }

    // In the winter it is too late for the goal of the wood, but a city that is cold needs its logs more than a school.
    [Fact]
    public void The_goal_of_the_school_waits_while_the_first_winter_has_no_wood()
    {
        var (goals, school) = InFirstWinter();
        goals.Update(_town.World);
        Assert.Equal((-1, false), (goals.Current, goals.IsOver));

        // With enough wood it comes, and it stays when the homes burn that wood.
        var store = _town.Building(BuildingType.Store, 50, 50, 0, (Good.Wood, 9));
        goals.Update(_town.World);
        Assert.Equal(school, goals.Current);
        _town.World.Set(store, new Stock(Amounts.Of()));
        goals.Update(_town.World);
        Assert.Equal(school, goals.Current);
    }

    [Fact, Trait("Time", "Long")]
    public void The_goal_of_the_school_comes_after_the_first_winter_also_without_wood()
    {
        var (goals, school) = InFirstWinter();
        _town.WaitUntil(Calendar.TicksPerYear);
        goals.Update(_town.World);
        Assert.Equal(school, goals.Current);
    }

    private int BuildTheGoalsBeforeTheSchool()
    {
        _town.Run(1);
        GoalTests.FirstLoaves(_town.World);
        var steps = Goals.Steps(_town.World);
        var school = steps.ToList().FindIndex(step => step.Name == "School");
        for (var i = 0; i < school; i++)
        {
            for (var copy = 0; copy < steps[i].Count && steps[i].Types.Count > 0; copy++)
            {
                _town.Building(steps[i].Types[0], 5 + (i * 7), 20 + (copy * 8));
            }
        }
        return school;
    }

    private void AddFamily() =>
        _town.World.Set(_town.World.All<Building>().First(item => item.Component.Type == BuildingType.Hut).Entity, new Sim.Homes.Household(2, false, 10, false, false));

    // Each goal before the wood is done, and one home needs logs.
    private (GoalList Goals, int School) InFirstWinter()
    {
        var school = BuildTheGoalsBeforeTheSchool();
        _town.WaitUntil(3 * Calendar.TicksPerDay);
        AddFamily();
        return (new(), school);
    }

    [Fact]
    public void A_school_says_why_it_waits()
    {
        var school = _town.Building(BuildingType.School, 20, 20);
        _town.World.Set(_town.Settler(30, 30), new Sim.Work.Job(school.Id, true));
        _town.Run(1);
        Assert.Equal("The homes need the bread first", BuildingWords.State(_town.World, English, school.Id));
        Know([.. PieceKinds.All.Select(kind => new Learning(kind.Piece, Learning.Full, Way.Old, 0, null, Holders.None))]);
        Assert.StartsWith("The city knows all that is near", BuildingWords.State(_town.World, English, school.Id));
    }
}
