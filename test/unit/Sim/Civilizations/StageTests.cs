using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Civilizations;

/// <summary>A hamlet becomes a town and then a city, and only the number of its people opens each stage.</summary>
public sealed class StageTests
{
    private const int Us = Ownership.FirstCity;
    private const int Look = 100;
    private const int Town = 1;
    private const int City = 2;

    public static TheoryData<Civilization, bool> Lands => new() { { Civilization.Rome, true }, { Civilization.Rome, false }, { Civilization.Egypt, true }, { Civilization.Egypt, false } };

    private static int PeopleFor(int stage) => CityStage.Shared[stage].People;

    // A land where nobody lives yet. People who need nothing are enough, because only their number counts.
    private static SmallTown Hamlet(int people = 0, Civilization of = Civilization.Rome, bool hasClay = true)
    {
        var town = new SmallTown(stage: 0);
        if (hasClay)
        {
            town.Deposit(1, 100, Good.Clay);
        }
        Culture.Settle(town.World, of);
        Join(town, people);
        town.Run(1);
        return town;
    }

    private static void Join(SmallTown town, int people)
    {
        for (var i = 0; i < people; i++)
        {
            town.Person(10 + (i % 20), 40 + (i / 20));
        }
    }

    private static int Progress(SmallTown town, Piece piece) => KnowledgeRules.Of(town.World)!.Find(piece)?.Progress ?? 0;

    private static bool Says(SmallTown town, NoticeKind kind) => town.World.All<Notice>().Any(item => item.Component.Kind == kind);

    [Fact]
    public void The_number_of_the_people_opens_each_stage_and_nothing_closes_it()
    {
        var town = Hamlet(PeopleFor(Town) - 1);
        town.Run(Look);
        Assert.Equal((0, false), (StageRules.Last(town.World), StageRules.IsOpen(town.World, Town)));
        Join(town, 1);
        town.Run(Look);
        Assert.Equal(Town, StageRules.Last(town.World));
        Join(town, PeopleFor(City) - PeopleFor(Town));
        town.Run(Look);
        Assert.Equal(City, StageRules.Last(town.World));
        foreach (var (person, _) in town.World.All<Sim.Citizens.Citizen>())
        {
            town.World.Destroy(person);
        }
        town.Run(Look);
        Assert.Equal((0, City), (StageRules.People(town.World), StageRules.Last(town.World)));
    }

    [Theory]
    [MemberData(nameof(Lands))]
    public void No_order_builds_what_belongs_to_a_later_stage(Civilization people, bool hasClay)
    {
        var town = Hamlet(of: people, hasClay: hasClay);
        KnowledgeRules.Teach(town.World, Culture.PeopleOf(town.World).Book.Select(row => row.Piece));
        for (var stage = 0; stage <= City; stage++)
        {
            StageRules.Open(town.World, stage);
            Assert.All(Culture.PeopleOf(town.World).Buildings, type => Assert.Equal(
                StageRules.Of(town.World, type) > stage ? Refusal.LaterStage : Refusal.None, KnowledgeRules.Check(town.World, type, Us)));
        }
    }

    [Fact]
    public void An_order_and_a_change_of_a_building_ask_for_the_stage_too()
    {
        var town = Hamlet();
        KnowledgeRules.Teach(town.World, [Piece.Bricks]);
        var hut = town.Building(BuildingType.Hut, 20, 20);
        Assert.Equal(Refusal.LaterStage, Demolishing.CheckReplace(town.World, hut, BuildingType.BrickHouse));
        town.Order(new PlaceBuilding(BuildingType.Store, 30, 30, 0));
        town.Run(1);
        Assert.Equal(Refusal.LaterStage, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
    }

    // A people with no good first stage could never grow to the next one.
    [Theory]
    [MemberData(nameof(Lands))]
    public void The_first_stage_gives_a_home_water_bread_wood_tools_and_stone(Civilization people, bool hasClay)
    {
        var town = Hamlet(of: people, hasClay: hasClay);
        var kind = Culture.PeopleOf(town.World);
        bool Has(Role role) => kind.All(role).Any(type => StageRules.LandGives(town.World, type) && KnowledgeRules.Check(town.World, type, Us) == Refusal.None);
        Assert.All(kind.FoodChain.Concat([Role.Home, Role.Water, Role.Wood, Role.Tools, Role.Store, Role.Stone]), role => Assert.True(Has(role), $"{people} has no {role}"));
    }

    [Fact]
    public void A_hamlet_cannot_find_a_piece_that_opens_only_later_buildings()
    {
        var town = Hamlet();
        var mason = town.Person(30, 30);
        KnowledgeRules.Teach(town.World, [Piece.Mortar, Piece.Wedges, Piece.WellPulley, Piece.Writing]);
        Piece[] Hidden() => [.. Culture.PeopleOf(town.World).Book.Select(row => row.Piece).Where(piece => Sleepers.IsHidden(town.World, Us, piece))];

        // The crane needs the arch, the water wheel needs the pulley of the lined well, and the accounts need the weights. Each other
        // piece makes work better, so it has no stage.
        Assert.Equal([Piece.Bricks, Piece.Arch, Piece.Crane, Piece.Carpentry, Piece.WaterWheel, Piece.WellPulley, Piece.Weights, Piece.Accounts], Hidden());
        Assert.DoesNotContain(KnowledgeRules.Near(town.World, KnowledgeRules.Of(town.World)!), row => Hidden().Contains(row.Piece));
        Discovery.Practice(town.World, mason, Sim.Citizens.Skill.Building, 100_000);
        Assert.Equal(0, Progress(town, Piece.Bricks));
        Assert.NotEqual(Refusal.None, KnowledgeRules.Choose(town.World, Us, Piece.Bricks));
        StageRules.Open(town.World, Town);
        Assert.Equal([Piece.Arch, Piece.Crane], Hidden());
        Assert.Equal(Refusal.None, KnowledgeRules.Choose(town.World, Us, Piece.Bricks));
        StageRules.Open(town.World, City);
        Assert.Empty(Hidden());
    }

    // An old save can have such a wish. The school then teaches something else.
    [Fact]
    public void The_school_never_teaches_a_hidden_piece()
    {
        var town = Hamlet();
        KnowledgeRules.Teach(town.World, [Piece.Mortar]);
        KnowledgeRules.Change(town.World, Us, known => known with { Study = Piece.Bricks });
        Assert.NotEqual(Piece.Bricks, Schools.Subject(town.World, Us)!.Piece);
    }

    [Fact]
    public void The_lesson_of_an_ally_sleeps_until_its_stage_opens()
    {
        var town = Hamlet(8);
        KnowledgeRules.Teach(town.World, [Piece.Mortar]);
        Discovery.Add(town.World, Us, Piece.Bricks, Learning.Full, Way.Trade, default, () => []);
        Assert.Equal((true, false), (KnowledgeRules.Knows(town.World, Piece.Bricks), Says(town, NoticeKind.Learned)));
        Assert.Equal(Refusal.LaterStage, KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Us));
        Assert.DoesNotContain(Memory.AtRisk(town.World), item => item.Piece.Piece == Piece.Bricks);
        town.Run(3 * Look);
        Join(town, PeopleFor(Town));
        town.Run(Look);
        Assert.Equal((Refusal.None, true), (KnowledgeRules.Check(town.World, BuildingType.BrickHouse, Us), Says(town, NoticeKind.Learned)));
        Assert.NotEmpty(Memory.Living(town.World, Us, KnowledgeRules.Of(town.World)!.Find(Piece.Bricks)!));
    }

    [Fact]
    public void A_piece_that_sleeps_gives_nothing()
    {
        var town = Hamlet();
        KnowledgeRules.Teach(town.World, [Piece.Accounts]);
        Assert.Equal(100, Gains.Percent(town.World, Us, Gain.Shelves));
        StageRules.Open(town.World, Town);
        Assert.Equal(125, Gains.Percent(town.World, Us, Gain.Shelves));
    }

    // The same rule for a city of the computer. It can teach us, and it asks for nothing that would only sleep there.
    [Fact]
    public void An_ally_can_teach_a_hamlet_but_no_city_of_the_computer_wants_a_lesson_that_sleeps()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        town.KnowsAll(city);
        KnowledgeRules.Teach(town.World, Culture.PeopleOf(town.World).Book.Select(row => row.Piece).Where(piece => piece != Piece.Bricks));
        town.World.Set(Culture.Home(town.World, Us)!.Value, new StageReached(0, 0));
        Assert.Contains(Piece.Bricks, DealRules.Lessons(town.World, city, Us));

        // We know the weights too, but they sleep here, so they are no lesson for others.
        KnowledgeRules.Change(town.World, city, known => known with { Pieces = new(known.Pieces.Items.Where(item => item.Piece != Piece.Weights)) });
        Assert.DoesNotContain(Piece.Weights, DealRules.Lessons(town.World, Us, city));

        // And now their city is the hamlet, and we are the large one.
        town.World.Set(Culture.Home(town.World, Us)!.Value, new StageReached(City, 0));
        town.World.Set(Culture.Home(town.World, city)!.Value, new StageReached(0, 0));
        Assert.Equal(Refusal.LaterStage, KnowledgeRules.Check(town.World, BuildingType.Market, city));
        Assert.Equal(Objection.Useless, DealJudge.Of(town.World, city, Us, DealParts.None, new([DealPart.Teach(Piece.Weights)])).Why);
    }

    [Theory]
    [InlineData(BuildingType.BrickHouse, 0, Town)]
    [InlineData(BuildingType.Temple, 0, City)]
    [InlineData(BuildingType.Hut, 0, 0)]
    [InlineData(BuildingType.Hut, 50, City)]
    public void An_old_city_keeps_what_it_earned_and_has_no_feast(BuildingType best, int people, int stage)
    {
        var town = new SmallTown(stage: 0);
        town.Deposit(1, 100, Good.Clay);
        town.World.Remove<StageReached>(Culture.Home(town.World, Us)!.Value);
        town.Building(best, 20, 20);
        Join(town, people);
        StageSystem.Begin(town.World);
        Assert.Equal(new StageReached(stage, 0), StageRules.Reached(town.World));
        town.Run(Look);
        Assert.Equal((new StageReached(stage, 0), false), (StageRules.Reached(town.World), Says(town, NoticeKind.NewStage)));
    }

    [Fact]
    public void The_step_enters_the_story_of_the_city_and_only_ours_is_news()
    {
        var town = Hamlet(PeopleFor(Town));
        var city = town.City(50, 50);
        town.World.Set(new(city), new StageReached(0, 0));
        for (var i = 0; i < PeopleFor(Town); i++)
        {
            town.Person(40 + i, 55).For(town, city);
        }
        town.World.Set(Culture.Home(town.World, Us)!.Value, new StageReached(0, 0));
        town.Run(Look);
        Assert.Equal((Town, Town), (StageRules.Last(town.World), StageRules.Last(town.World, city)));
        Assert.Equal(Town, Assert.Single(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.NewStage).Component.Count);
        Assert.Equal(Town, Assert.Single(CityHistory.Of(town.World)!.Marks.Items, mark => mark.Kind == MarkKind.Stage).Count);
    }

    // Somebody builds there between the step and the evening. A click on the news still goes to the feast.
    [Fact]
    public void The_news_follows_the_feast_to_another_place()
    {
        var town = Hamlet(PeopleFor(Town));
        town.Run(Look);
        var before = StageRules.Reached(town.World)!;
        var at = Sim.Terrain.Cell.Of(before.Feast!);
        town.Building(BuildingType.Hut, at.C, at.R);
        town.WaitUntil(before.FeastAt);
        var after = StageRules.Reached(town.World)!.Feast;
        Assert.NotEqual(before.Feast, after);
        Assert.Equal(after, Assert.Single(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.NewStage).Component.At);
    }
}
