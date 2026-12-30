using Terra.Play.Build;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// A new city has little stone, and the rock can be far away. The goals must always name something that the player can do.
public sealed class GoalTests
{
    private readonly SmallTown _town = new();
    private readonly GoalList _goals = new();

    private World World => _town.World;

    public GoalTests() => _town.Deposit(1, 1_000, Good.Clay);

    // What the first half hour of Rome asks for, but the well. It stands in a corner, far from the rest of each test.
    private void AddFirstSteps(int huts = 4, bool isEgypt = false)
    {
        if (isEgypt)
        {
            // Its bakery needs stone, so the quarry comes before the food.
            World.Set(World.All<Land>()[0].Entity, new Culture(Civilization.Egypt));
        }
        _town.Building(BuildingType.GatherersCamp, 58, 58);
        _town.Building(BuildingType.ToolBench, 52, 58);
        _town.Building(BuildingType.Shrine, 58, 50);
        for (var i = 0; i < huts; i++)
        {
            _town.Building(BuildingType.Hut, 52, 4 + (i * 6));
        }
    }

    [Fact]
    public void While_people_walk_to_a_far_quarry_the_goals_go_on_with_the_food()
    {
        AddFirstSteps(isEgypt: true);
        _town.Building(BuildingType.Well, 4, 4);
        Assert.Equal(("Quarry", null), Next());
        var quarry = _town.Site(BuildingType.Quarry, 40, 40);
        Assert.Equal(("Mill", null), Next());
        World.Remove<Site>(quarry);
        Assert.Equal(("Mill", "Quarry"), Next());
        Assert.Equal(("Mill", null), Next());
    }

    // More homes would take the logs and the hands of the quarry, and nothing goes on without its stone.
    [Fact]
    public void After_the_food_the_goals_wait_for_the_quarry()
    {
        AddFirstSteps(isEgypt: true);
        _town.Building(BuildingType.Well, 4, 4);
        var quarry = _town.Site(BuildingType.Quarry, 40, 40);
        Assert.Equal(("Mill", null), Next());
        _town.Building(BuildingType.Mill, 4, 12);
        _town.Building(BuildingType.Bakery, 4, 20);
        Assert.Equal(("Quarry", "Mill"), Next());

        // The good news comes once, also for a goal that waited before.
        World.Remove<Site>(quarry);
        Assert.Equal(("Homes", "Quarry"), Next());
        Assert.Equal(("Homes", null), Next());
    }

    [Fact]
    public void A_goal_that_waits_for_stone_lets_the_next_one_come()
    {
        AddFirstSteps(huts: 5);
        AddFood();
        _town.Building(BuildingType.Market, 50, 30);
        _town.Building(BuildingType.Kiln, 40, 4);
        _town.Building(BuildingType.BrickHouse, 40, 14);
        var quarry = _town.Building(BuildingType.Quarry, 40, 50);
        var store = _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60));
        Assert.Equal(("Store", null), Next());
        var site = _town.Site(BuildingType.Store, 20, 20);
        Assert.Equal(("GoodLife", null), Next());

        // With the stone in the city, the site only needs some time, and the plate says so.
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 60), (Good.Stone, 4))));
        Assert.Equal(("Store", null), Next());

        // When all others are done or wait too, the plate says what the first one waits for, and what helps.
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 60))));
        _town.Site(BuildingType.Temple, 30, 40);
        Assert.Equal(("Store", null), Next());
        Assert.Equal("Store: the site waits for 4 stones. Your stone pit gives too little. Set its importance to high.", Goals.Words(World, Texts.Load("en"), _goals.Current));

        // The importance only fills free places, so then it helps no more.
        _town.Order(new Terra.Sim.Orders.ChooseImportance(BuildingType.Quarry, Importance.High));
        _town.Run(1);
        Assert.Equal("Store: the site waits for 4 stones. Your stone pit needs more people. Send somebody there.", Goals.Words(World, Texts.Load("en"), _goals.Current));
        for (var i = 0; i < World.Get<Building>(quarry).Kind.Jobs; i++)
        {
            World.Set(_town.Person(40 + i, 48), new Job(quarry.Id, true));
        }
        Assert.Equal("Store: the site waits for 4 stones. Your stone pit has no free place for more people. Dig another stone pit (B, Village, Materials, then W).", Goals.Words(World, Texts.Load("en"), _goals.Current));
        World.Destroy(quarry);
        Assert.Equal("Store: it needs 4 stones. Dig a stone pit", Goals.Words(World, Texts.Load("en"), _goals.Current));
        _town.Site(BuildingType.Quarry, 40, 50);
        Assert.Equal("Store: the site waits for 4 stones. The stone comes when the stone pit is ready.", Goals.Words(World, Texts.Load("en"), _goals.Current));
        World.Remove<Site>(site);
        Assert.Equal(("GoodLife", "Store"), Next());
    }

    // More wood is work for the player, so the plate stays there.
    [Fact]
    public void A_site_that_also_lacks_logs_does_not_only_wait()
    {
        AddFirstSteps();
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.ClayPit, 40, 50);
        _town.Site(BuildingType.Mill, 4, 12);
        Assert.Equal(("Mill", null), Next());
        Assert.Equal("Mill: the site waits for 8 logs and 4 stones and 4 bundles of straw", Goals.Words(World, Texts.Load("en"), _goals.Current));
    }

    [Fact]
    public void A_goal_with_a_missing_building_does_not_wait()
    {
        AddFirstSteps(huts: 3);
        AddFood();
        _town.Building(BuildingType.Quarry, 40, 50);
        _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60), (Good.Bricks, 60));
        _town.Site(BuildingType.BrickHouse, 20, 20);
        Assert.Equal(("Homes", null), Next());
        _town.Site(BuildingType.BrickHouse, 20, 30);
        Assert.Equal(("Store", null), Next());
    }

    // The player gave the stone of the start to a road. Now only the quarry helps.
    [Fact]
    public void Food_that_waits_for_stone_does_not_send_the_player_past_the_quarry()
    {
        AddFirstSteps(isEgypt: true);
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60), (Good.Straw, 10));
        _town.Site(BuildingType.Mill, 4, 12);
        _town.Site(BuildingType.Bakery, 4, 20);
        Assert.Equal(("Quarry", null), Next());
        _town.Site(BuildingType.Quarry, 40, 40);
        Assert.Equal(("Quarry", null), Next());
    }

    // Nobody can show the way to a rock that nobody saw. The stone of the start brings the bread first.
    [Fact]
    public void On_a_land_to_explore_the_quarry_comes_after_the_food()
    {
        Sights.Begin(World, new Vision(false, true));
        Assert.Equal(["Straw", "Tools", "NewHome", "Well", "Shrine", "ClayPit", "Mill", "Oven", "FirstBread", "Quarry", "Homes"], Goals.Steps(World).Take(11).Select(goal => goal.Name));
    }

    // Mud and straw need no more hands than the first families have.
    [Fact]
    public void The_first_goals_ask_for_things_that_seven_people_can_do()
    {
        var people = Culture.PeopleOf(World);
        var first = Goals.Steps(World).TakeWhile(goal => goal.Name != "ClayPit").Select(goal => goal.Types[0]).ToArray();
        Assert.All(first, type => Assert.Equal((1, 0), (people.Of(type).Stage, StageRules.Of(World, type))));
        // Somebody is at the tool bench only for a short time.
        Assert.InRange(first.Where(type => people.Of(type).Role != Role.Tools).Append(people.First(Role.Farm)).Append(people.First(Role.Wood)).Sum(type => people.Of(type).Jobs), 1, 7);
    }

    // Each log is for the fires now. A site that already stands may go on.
    [Fact]
    public void In_the_last_half_of_the_first_autumn_no_new_goal_comes()
    {
        Assert.Equal(("Straw", null), Next());
        World.Set(_town.Building(BuildingType.Hut, 20, 20), new Household(4, true, 0, false, false));
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 60));
        _town.WaitUntil((5 * Calendar.TicksPerDay / 2) - 1);
        Assert.Equal(("Straw", null), Next());
        _town.WaitUntil(5 * Calendar.TicksPerDay / 2);
        Assert.Null(Next().Next);
        _town.Site(BuildingType.GatherersCamp, 40, 40);
        Assert.Equal(("Straw", null), Next());
    }

    private void AddFood()
    {
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Mill, 4, 12);
        _town.Building(BuildingType.Oven, 4, 20);
        FirstLoaves(World);
    }

    internal static void FirstLoaves(World world) =>
        world.Set(world.All<Land>()[0].Entity, GoodsLog.Of(world) with { Made = Amounts.Of((Good.Bread, 6)) });

    // An oven alone bakes nothing, so the plate says what it waits for.
    [Fact]
    public void After_the_oven_the_goal_is_the_first_bread()
    {
        AddFirstSteps();
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Mill, 4, 12);
        Assert.Equal(("ClayPit", null), Next());
        _town.Building(BuildingType.ClayPit, 40, 50);
        Assert.Equal(("Oven", "ClayPit"), Next());
        var oven = _town.Building(BuildingType.Oven, 4, 20);
        Assert.Equal(("FirstBread", "Oven"), Next());
        Assert.EndsWith("Waits for flour and water.", Words(), StringComparison.Ordinal);
        World.Set(oven, new Stock(Amounts.Of((Good.Flour, 1), (Good.Water, 1), (Good.Wood, 1))));
        Assert.EndsWith("Nobody works here yet.", Words(), StringComparison.Ordinal);
        World.Set(oven, Stock.Empty);
        World.Set(_town.Person(20, 20), new Job(oven.Id, true));
        Assert.EndsWith("Waits for flour and water.", Words(), StringComparison.Ordinal);
        World.Set(oven, new Stock(Amounts.Of((Good.Flour, 1), (Good.Water, 1))));
        Assert.Contains("No wood for the fire", Words(), StringComparison.Ordinal);
        FirstLoaves(World);
        Assert.Equal(("Quarry", "FirstBread"), Next());

        // In autumn, the homes get the logs that lie in the store.
        _town.WaitUntil(2 * Calendar.TicksPerDay);
        World.Set(_town.Building(BuildingType.Hut, 30, 50), new Household(4, true, 0, false, false));
        World.Set(_town.Building(BuildingType.Store, 30, 30), new Stock(Amounts.Of((Good.Wood, 2))));
        World.Set(oven, new Stock(Amounts.Of((Good.Flour, 1), (Good.Water, 1))));
        Assert.Equal("The homes get the wood first", BuildingWords.State(World, Texts.Load("en"), oven.Id));

        // The baker leaves for other work then, and nobody may send the player to look for a new one.
        foreach (var (person, _) in World.All<Job>().ToArray())
        {
            World.Remove<Job>(person);
        }
        Assert.Equal("The homes get the wood first", BuildingWords.State(World, Texts.Load("en"), oven.Id));
        Assert.False(ImportanceWords.LacksPeople(World, oven));

        string Words() => Goals.Words(World, Texts.Load("en"), _goals.Current);
    }

    // The oven is ready, but it bakes nothing before the mill has its stones.
    [Fact]
    public void The_first_bread_does_not_hide_the_quarry_while_the_mill_waits_for_stone()
    {
        AddFirstSteps();
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.ClayPit, 40, 50);
        _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60), (Good.Straw, 10));
        _town.Site(BuildingType.Mill, 4, 12);
        _town.Building(BuildingType.Oven, 4, 20);
        Assert.Equal(("Quarry", null), Next());
    }

    // A city of an old game has a bakery and no clay.
    [Fact]
    public void A_city_with_a_bakery_needs_no_clay_pit()
    {
        AddFirstSteps();
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Mill, 4, 12);
        _town.Building(BuildingType.Bakery, 4, 20);
        FirstLoaves(World);
        Assert.Equal(("Quarry", null), Next());
    }

    // The town learns to burn bricks, builds the kiln, and then the first red roof.
    [Fact]
    public void After_the_school_the_goals_lead_to_the_first_brick_house()
    {
        var texts = Texts.Load("en");
        AddFirstSteps();
        _town.Person(10, 10, 5, 5);
        foreach (var (type, x, z) in new[] { (BuildingType.Well, 4, 4), (BuildingType.Mill, 4, 12), (BuildingType.Bakery, 4, 20), (BuildingType.Quarry, 4, 28), (BuildingType.Hut, 4, 36), (BuildingType.Store, 12, 4), (BuildingType.Store, 12, 12), (BuildingType.Market, 12, 20), (BuildingType.School, 12, 30) })
        {
            _town.Building(type, x, z);
        }
        FirstLoaves(World);
        World.Tick();
        KnowledgeRules.Teach(World, [Piece.Weights]);
        Assert.Equal("Kiln", Next().Next);
        Assert.StartsWith("Red roofs: a brick kiln needs the piece", Goals.Words(World, texts, _goals.Current));
        KnowledgeRules.Teach(World, [Piece.Bricks]);
        Assert.Equal("Kiln", Next().Next);
        Assert.StartsWith("Red roofs: build a brick kiln", Goals.Words(World, texts, _goals.Current));
        _town.Building(BuildingType.Kiln, 20, 4);
        Assert.Equal(("BrickHouse", "Kiln"), Next());

        // A house of wood has no red roof.
        _town.Building(BuildingType.TimberHouse, 20, 14);
        Assert.Equal(("BrickHouse", null), Next());
        _town.Building(BuildingType.BrickHouse, 20, 24);
        Assert.Equal("BrickHouse", Next().Reached);
    }

    // Somebody with a brick house does not read again how to get straw for a hut.
    [Fact]
    public void Beside_a_brick_house_no_goal_speaks_of_straw()
    {
        Assert.Equal("Straw", Next().Next);
        _town.Building(BuildingType.BrickHouse, 20, 24);
        Assert.Equal("Well", Next().Next);
    }

    private (string? Next, string? Reached) Next()
    {
        var reached = _goals.Update(World);
        var steps = Goals.Steps(World);
        return (_goals.Current < 0 ? null : steps[_goals.Current].Name, reached < 0 ? null : steps[reached].Name);
    }
}
