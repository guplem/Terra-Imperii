using Terra.Play.Achievements;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Achievements;

public sealed class AchievementSheetTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly World _world = new(1, []);

    private AchievementSheet Sheet() => AchievementSheet.Of(_world, English);

    private Achievement[] Near() => [.. Sheet().Near.Select(line => line.Achievement)];

    private Entity Person()
    {
        var person = _world.Create();
        _world.Set(person, new Citizen(Sex.Female, 0, 50, 50, 50));
        return person;
    }

    private void Earn(params IEnumerable<Achievement> achievements)
    {
        foreach (var achievement in achievements)
        {
            _world.Set(_world.Create(), new Earned(achievement, _world.Now));
        }
    }

    private Entity Building(BuildingType type)
    {
        var building = _world.Create();
        _world.Set(building, new Building(type, 0, 0, 0));
        _world.Set(building, Stock.Empty);
        return building;
    }

    private void Home(int waterMetres, int logs)
    {
        var home = Building(BuildingType.Hut);
        _world.Set(home, new Household(3, false, waterMetres, false, false));
        _world.Set(home, new Stock(Amounts.Of((Good.Wood, logs))));
    }

    private void Work(BuildingType type) => _world.Set(Person(), new Job(Building(type).Id, false));

    [Fact]
    public void The_nearest_of_each_branch_stand_first_and_the_one_that_is_almost_there_leads()
    {
        for (var i = 0; i < 27; i++)
        {
            Person();
        }
        Home(10, 0);
        Home(10, 0);
        Assert.Equal([Achievement.Village, Achievement.FreshWater, Achievement.FirstCamp], Near());
        var near = Sheet().Near;
        Assert.Equal(("27/30", "2/4"), (near[0].Way.Text, near[1].Way.Text));
        Assert.Equal(3, near.Select(line => AchievementKinds.Of(line.Achievement).Branch).Distinct().Count());
    }

    // It is done or not, so it has no part to compare. It must not hide behind the twelve workplaces that come much later.
    [Fact]
    public void The_school_comes_after_the_bread_and_before_the_long_goals()
    {
        BuildingType[] first = [BuildingType.WoodCamp, BuildingType.Farm, BuildingType.Mill, BuildingType.Bakery];
        Array.ForEach(first, Work);
        Earn(Achievement.FirstCamp, Achievement.OwnBread);
        Assert.Contains(Achievement.FirstSchool, Near());
        for (var i = 0; i < 40; i++)
        {
            Building(BuildingType.Road);
        }
        Assert.Contains(Achievement.PavedRoads, Near());
        Assert.DoesNotContain(Achievement.FirstSchool, Near());
    }

    [Fact]
    public void Full_stores_of_wood_wait_for_the_autumn_and_say_so()
    {
        Home(1000, 60);
        var line = Sheet().Branches[0].Lines.Single(line => line.Achievement == Achievement.WinterWood);
        Assert.False(line.IsDone);
        Assert.Equal("In autumn", line.Way.Text);
        Assert.Equal($"{line.Way.Most} of {line.Way.Most} logs. It counts in autumn", line.State);

        // Nothing that the player does brings it now, so it is no advice.
        Assert.DoesNotContain(Achievement.WinterWood, Near());
    }

    [Fact]
    public void With_no_home_the_wood_for_the_winter_speaks_of_no_season()
    {
        Building(BuildingType.Store);
        var line = Sheet().Branches[0].Lines.Single(line => line.Achievement == Achievement.WinterWood);
        Assert.Equal((false, false, "", 0f), (line.IsDone, line.IsLater, line.State, line.Share));
    }

    [Fact]
    public void Each_branch_says_how_many_are_done_and_a_full_one_is_a_win()
    {
        Earn(AchievementKinds.Of(Branch.Families).Select(kind => kind.Achievement));
        var before = Sheet();
        Assert.Equal("Complete one branch to win", before.Now.Words);
        _world.Set(_world.Create(), new Won(Branch.Families, 5));
        var sheet = Sheet();
        Assert.Equal([Branch.Welfare, Branch.Families, Branch.Crafts], sheet.Branches.Select(branch => branch.Branch));
        Assert.Equal([$"Welfare 0/{sheet.Branches[0].Lines.Count}", "Families 7/7", $"Crafts 0/{sheet.Branches[2].Lines.Count}"], sheet.Branches.Select(branch => branch.Title));
        Assert.Equal((false, true, false), (sheet.Branches[0].IsWon, sheet.Branches[1].IsWon, sheet.Branches[2].IsWon));
        Assert.DoesNotContain(sheet.Near, line => AchievementKinds.Of(line.Achievement).Branch == Branch.Families);
        Assert.Equal("You won: Families", sheet.Now.Words);
    }

    [Fact]
    public void With_everything_done_nothing_is_near()
    {
        Earn(AchievementKinds.All.Select(kind => kind.Achievement));
        Assert.Empty(Sheet().Near);
    }
}
