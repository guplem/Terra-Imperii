using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Diplomacy;
using Terra.Play.Knowledge;
using Terra.Play.Tests.Wishes;
using Terra.Play.Wishes;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Pastimes;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>What a player of a hamlet reads: what the next stage needs, and nothing that only the next stage can do.</summary>
public sealed class StageWordTests
{
    private const int Village = 0;
    private const int Town = 1;
    private const int City = 2;

    private static readonly Texts English = Texts.Load("en");
    private static readonly int ForTown = CityStage.Shared[Town].People;

    private static SmallTown Hamlet(int people = 14, Civilization of = Civilization.Rome)
    {
        var town = new SmallTown(stage: Village);
        town.Deposit(1, 100, Good.Clay);
        Culture.Settle(town.World, of);
        Join(town, people);
        town.Run(1);
        return town;
    }

    private static void Join(SmallTown town, int people)
    {
        for (var i = 0; i < people; i++)
        {
            town.Settler(10 + (i % 20), 40 + (i / 20));
        }
    }

    [Fact]
    public void A_closed_stage_says_how_many_people_live_here_and_how_many_open_it()
    {
        var world = Hamlet().World;
        Assert.Null(StageWords.Need(world, Village));
        Assert.Equal((new StageNeed(14, ForTown), new StageNeed(14, CityStage.Shared[City].People)), (StageWords.Need(world, Town), StageWords.Need(world, City)));
        Assert.Equal($"Opens with the stage Town (14 of {ForTown} people)", StageWords.Missing(world, English, BuildingType.Market));
        Assert.Null(StageWords.Missing(world, English, BuildingType.Hut));
    }

    // The stage says more than the knowledge: the player can do nothing about the knowledge yet.
    [Fact]
    public void The_card_of_a_later_building_gives_the_stage_as_the_reason()
    {
        var card = BuildingCards.Of(Hamlet().World, English, BuildingType.BrickHouse);
        Assert.Equal(($"Opens with the stage Town (14 of {ForTown} people)", "", true), (card.Block, card.Note, card.IsLocked));
    }

    [Theory]
    [InlineData(Civilization.Rome)]
    [InlineData(Civilization.Egypt)]
    public void The_menu_never_opens_a_page_of_a_closed_stage(Civilization people)
    {
        var world = Hamlet(of: people).World;
        var menu = new OpenMenu(world) { Saved = City };
        Assert.Equal(Village, menu.Stage);
        foreach (var design in Culture.PeopleOf(world).Buildings)
        {
            menu.Hold(design);
            Assert.Equal((design, Village), (design, menu.Stage));
            menu.Replace(design);
            Assert.Equal((design, Village), (design, menu.Stage));
        }
        menu.TakeStage(Town);
        menu.NextStage(1);
        Assert.Equal(Village, menu.Stage);
        StageRules.Open(world, Town);
        menu.NextStage(1);
        Assert.Equal(Town, menu.Stage);
    }

    [Fact]
    public void The_page_of_the_knowledge_names_no_piece_of_a_closed_stage()
    {
        var town = Hamlet();
        string Page() => string.Join('\n', KnowledgeWords.Page(town.World, English));
        Assert.DoesNotContain("brick", Page(), StringComparison.OrdinalIgnoreCase);

        // An old save can have the wish, and an ally can have taught it.
        KnowledgeRules.Change(town.World, 0, known => known with { Study = Piece.Bricks });
        KnowledgeRules.Teach(town.World, [Piece.Mortar, Piece.Bricks]);
        Assert.NotEqual(Piece.Bricks, KnowledgeSheet.First(town.World));
        Assert.DoesNotContain("brick", Page(), StringComparison.OrdinalIgnoreCase);
        StageRules.Open(town.World, Town);
        Assert.Equal(Nearness.Known, KnowledgeWords.Page(town.World, English).Single(card => card.Piece == Piece.Bricks).Nearness);
    }

    [Fact]
    public void In_a_hamlet_no_page_sends_the_player_to_a_school()
    {
        var town = Hamlet();
        var sheet = KnowledgeSheet.Of(town.World, English);
        Assert.Equal((false, "You can build a school in the stage Town. Until then, people learn from their work and from trade."), (sheet.NeedsSchool, sheet.Now.More));
        StageRules.Open(town.World, Town);
        Assert.True(KnowledgeSheet.Of(town.World, English).NeedsSchool);
    }

    [Fact]
    public void A_hamlet_that_can_lose_knowledge_reads_what_helps_before_the_school()
    {
        var town = Hamlet();
        KnowledgeRules.Change(town.World, 0, known => known.With(new Learning(Piece.Sickle, Learning.Full, Way.Practice, 0, null, Holders.None)));
        string Who() => KnowledgeWords.Page(town.World, English).Single(card => card.Piece == Piece.Sickle).Who!.Text;
        Assert.Equal("Nobody alive knows this. It is lost one year after the last person who knew it is gone. You can build a school in the stage Town", Who());
        StageRules.Open(town.World, Town);
        Assert.Equal("Nobody alive knows this. There is still time: a school saves it", Who());
    }

    [Theory]
    [InlineData(Civilization.Rome)]
    [InlineData(Civilization.Egypt)]
    public void A_goal_that_asks_for_a_later_building_waits(Civilization people)
    {
        var town = Hamlet(of: people);
        KnowledgeRules.Teach(town.World, Culture.PeopleOf(town.World).Book.Select(row => row.Piece));
        for (var stage = Village; stage <= City; stage++)
        {
            StageRules.Open(town.World, stage);
            var asked = Goals.Steps(town.World).Index().Where(goal => !Goals.IsLater(town.World, goal.Index)).ToArray();
            Assert.All(asked.Where(goal => goal.Item.Types.Count > 0), goal => Assert.Contains(goal.Item.Types, type => StageRules.IsOpen(town.World, type)));
            Assert.Equal(stage >= Town, asked.Any(goal => goal.Item.Name == "School") || town.World.Now < Calendar.TicksPerDay && stage >= Town);
            var life = asked.Where(goal => goal.Item.Name == "GoodLife").Select(goal => Goals.Words(town.World, English, goal.Index)).SingleOrDefault() ?? "";
            Assert.Equal(stage == City, life.Contains("temple", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Nobody_wishes_for_a_later_building()
    {
        var town = PeopleWishTests.Quarter(4);
        town.World.Set(Culture.Home(town.World, Ownership.FirstCity)!.Value, new StageReached(Village, 0));
        Assert.All(PeopleWishes.Find(town.World), wish => Assert.True(StageRules.IsOpen(town.World, wish.Build), $"{wish.Build}"));
        StageRules.Open(town.World, City);
        Assert.Contains(PeopleWishes.Find(town.World), wish => wish.Build is BuildingType.BrickHouse or BuildingType.Market or BuildingType.Temple);
    }

    // The bricks sleep until the town, and the player must know it before the deal.
    [Fact]
    public void The_offer_of_a_lesson_that_sleeps_says_from_when_it_is_useful()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        town.KnowsAll(city);
        KnowledgeRules.Teach(town.World, Culture.PeopleOf(town.World).Book.Select(row => row.Piece).Where(piece => piece != Piece.Bricks));
        town.World.Set(Culture.Home(town.World, Ownership.FirstCity)!.Value, new StageReached(Village, 0));
        string Help() => DealBoard.Of(town.World, English, new(city), false).Single(card => card.Id == $"Teach{Piece.Bricks}").Text;
        var asleep = Help();
        Assert.StartsWith("Useful only from the stage Town on. ", asleep, StringComparison.Ordinal);
        StageRules.Open(town.World, Town);
        Assert.Equal(asleep, $"Useful only from the stage Town on. {Help()}");
    }

    [Fact]
    public void The_news_of_the_step_speaks_of_the_feast_only_before_it()
    {
        var town = Hamlet();
        Join(town, ForTown - 14);
        town.Run(100);
        string Words() => CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.NewStage").Text;
        Assert.Equal("The village is a town now. The menu has new buildings. Your people learn to build more of them by cutting wood, digging stone and clay and grinding grain. There is a feast this evening", Words());
        var home = Culture.Home(town.World, Ownership.FirstCity)!.Value;
        void Later(long ticks) => town.World.Set(home, StageRules.Reached(town.World)! with { FeastAt = town.World.Now + ticks });
        Later(Calendar.TicksPerDay);
        Assert.EndsWith(". There is a feast tomorrow evening", Words(), StringComparison.Ordinal);
        Later(3 * Calendar.TicksPerDay);
        Assert.EndsWith(". The feast is in spring", Words(), StringComparison.Ordinal);
        Later(-1);
        Assert.Equal("The village is a town now. The menu has new buildings. Your people learn to build more of them by cutting wood, digging stone and clay and grinding grain", Words());

        // A click goes to the place of the feast.
        Assert.Equal(StageRules.Reached(town.World)!.Feast, CityWords.AllNotices(town.World, English).Single(notice => notice.Key == "notice.NewStage").At);
    }

    [Fact]
    public void Who_brings_the_wood_does_not_celebrate_yet()
    {
        var town = Hamlet();
        var person = town.Person(20, 20);
        var home = Culture.Home(town.World, Ownership.FirstCity)!.Value;
        town.World.Set(home, new StageReached(Town, 0, town.World.Now + 500, SmallTown.At(30, 30)));
        town.World.Set(person, new Visit(Deed.Celebrate, 0, 0, 9, SmallTown.At(30, 30)));
        town.World.Set(person, new Doing(Act.WalkTo(SmallTown.At(30, 30)), 0, town.World.Now + 90));
        Assert.Equal("Brings the wood for the fire of the feast", PersonWords.Doing(town.World, English, person.Id));
        town.World.Set(home, new StageReached(Town, 0, town.World.Now, SmallTown.At(30, 30)));
        Assert.Equal("Goes to celebrate with the others", PersonWords.Doing(town.World, English, person.Id));
    }
}
