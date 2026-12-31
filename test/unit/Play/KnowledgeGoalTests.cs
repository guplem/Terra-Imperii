using Terra.Play.Knowledge;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The goals that need knowledge: the market, the good life and the school.</summary>
public sealed class KnowledgeGoalTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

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
        Assert.Equal("The first coins: a market needs the piece \"Fair weights\". Sacks of grain milled: 0 of 75. The school can help: choose it on the page of the knowledge (K).", Now());
        _town.Order(new Study(Statistic.SacksMilled));
        _town.Run(1);
        Assert.StartsWith("The first coins: the school helps with", Now());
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

    // The market of Egypt pays in grain, so its goal has words of its own. The number and the help of the school are the same.
    [Theory]
    [InlineData("en", "the school helps with")]
    [InlineData("es", "la escuela ayuda ahora con")]
    public void The_goal_of_the_market_has_its_number_in_Egypt_too(string language, string help)
    {
        var texts = Texts.Load(language);
        foreach (var key in (string[])["goal.Coins.learn@Egypt", "goal.Coins.study@Egypt"])
        {
            Assert.Contains("SACKS", texts[key, "PIECE", "SACKS"], StringComparison.Ordinal);
        }
        Assert.Contains(help, texts["goal.Coins.study@Egypt", "PIECE", "SACKS"], StringComparison.Ordinal);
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
}
