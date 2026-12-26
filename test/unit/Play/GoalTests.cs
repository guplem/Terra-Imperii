using Terra.Play.Build;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Sight;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

// A new city has little stone, and the rock can be far away. The goals must always name something that the player can do.
public sealed class GoalTests
{
    private readonly SmallTown _town = new();
    private readonly GoalList _goals = new();

    private World World => _town.World;

    // What the first half hour of Rome asks for, but the well. It stands in a corner, far from the rest of each test.
    private void AddFirstSteps(int huts = 4)
    {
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
        AddFirstSteps();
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
        AddFirstSteps();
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
        Assert.Equal("Store: the site waits for 4 stones. Your quarry gives too little. Choose more work there.", Goals.Words(World, Texts.Load("en"), _goals.Current));
        World.Destroy(quarry);
        Assert.Equal("Store: it needs 4 stones. Build a quarry", Goals.Words(World, Texts.Load("en"), _goals.Current));
        _town.Site(BuildingType.Quarry, 40, 50);
        Assert.Equal("Store: the site waits for 4 stones. The stone comes when the quarry is ready.", Goals.Words(World, Texts.Load("en"), _goals.Current));
        World.Remove<Site>(site);
        Assert.Equal(("GoodLife", "Store"), Next());
    }

    // More wood is work for the player, so the plate stays there.
    [Fact]
    public void A_site_that_also_lacks_logs_does_not_only_wait()
    {
        AddFirstSteps();
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Quarry, 40, 50);
        _town.Site(BuildingType.Mill, 4, 12);
        Assert.Equal(("Mill", null), Next());
        Assert.Equal("Mill: the site waits for 8 logs and 8 stones", Goals.Words(World, Texts.Load("en"), _goals.Current));
    }

    [Fact]
    public void A_goal_with_a_missing_building_does_not_wait()
    {
        AddFirstSteps(huts: 3);
        AddFood();
        _town.Building(BuildingType.Quarry, 40, 50);
        _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60));
        _town.Site(BuildingType.BrickHouse, 20, 20);
        Assert.Equal(("Homes", null), Next());
        _town.Site(BuildingType.BrickHouse, 20, 30);
        Assert.Equal(("Store", null), Next());
    }

    // The player gave the stone of the start to a road. Now only the quarry helps.
    [Fact]
    public void Food_that_waits_for_stone_does_not_send_the_player_past_the_quarry()
    {
        AddFirstSteps();
        _town.Building(BuildingType.Well, 4, 4);
        _town.Building(BuildingType.Store, 20, 4, 0, (Good.Wood, 60));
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
        Assert.Equal(["Straw", "Tools", "NewHome", "Well", "Shrine", "Mill", "Bakery", "Quarry", "Homes"], Goals.Steps(World).Take(9).Select(goal => goal.Name));
    }

    // Mud and straw need no more hands than the first families have.
    [Fact]
    public void The_first_goals_ask_for_things_that_seven_people_can_do()
    {
        var people = Culture.PeopleOf(World);
        var first = Goals.Steps(World).TakeWhile(goal => goal.Name != "Quarry").Select(goal => goal.Types[0]).ToArray();
        Assert.All(first, type => Assert.Equal((1, 0), (people.Of(type).Stage, BuildMenu.PageWith(type))));
        Assert.InRange(first.Append(people.First(Role.Farm)).Append(people.First(Role.Wood)).Sum(type => people.Of(type).Jobs), 1, 7);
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
        _town.Building(BuildingType.Bakery, 4, 20);
    }

    private (string? Next, string? Reached) Next()
    {
        var reached = _goals.Update(World);
        var steps = Goals.Steps(World);
        return (_goals.Current < 0 ? null : steps[_goals.Current].Name, reached < 0 ? null : steps[reached].Name);
    }
}
