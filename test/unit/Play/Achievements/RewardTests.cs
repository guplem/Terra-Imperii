using Terra.Play.Achievements;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Achievements;

public sealed class RewardTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly World _world = new(1, []);

    private void Earn(params Achievement[] achievements)
    {
        foreach (var achievement in achievements)
        {
            _world.Set(_world.Create(), new Earned(achievement, _world.Now));
        }
    }

    [Fact]
    public void News_comes_once_and_all_of_one_look_together()
    {
        Earn(Achievement.FirstCamp);
        var rewards = new Rewards(_world, "");
        Assert.Empty(rewards.Look(_world));
        Earn(Achievement.OwnBread, Achievement.FreshWater);
        Assert.Equal([Achievement.FreshWater, Achievement.OwnBread], rewards.Look(_world));
        Assert.Empty(rewards.Look(_world));
    }

    [Fact]
    public void A_win_waits_until_the_player_saw_it_also_after_a_load()
    {
        _world.Set(_world.Create(), new Won(Branch.Crafts, 5));
        var rewards = new Rewards(_world, "Trade");
        _world.Set(_world.Create(), new Won(Branch.Welfare, 5));
        Assert.Equal([Branch.Welfare, Branch.Crafts], rewards.NewWins(_world));
        rewards.Saw([Branch.Crafts]);
        Assert.Equal([Branch.Welfare], rewards.NewWins(_world));
        Assert.Equal("Crafts,Trade", rewards.Wins);
        Assert.Equal([Branch.Welfare], new Rewards(_world, rewards.Wins).NewWins(_world));
    }

    [Fact]
    public void An_old_city_can_win_with_two_branches_at_once()
    {
        Assert.StartsWith("Alba completed the branch Crafts.", AchievementWords.Win(English, "Alba", [Branch.Crafts]), StringComparison.Ordinal);
        Assert.StartsWith("Alba completed the branches Welfare and Crafts.", AchievementWords.Win(English, "Alba", [Branch.Welfare, Branch.Crafts]), StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_says_what_is_missing_and_how_much()
    {
        for (var i = 0; i < 38; i++)
        {
            _world.Set(_world.Create(), new Citizen(Sex.Female, 0, 50, 50, 50));
        }
        Earn(Achievement.Village);
        var lines = AchievementWords.City(_world, English, Branch.Families);
        Assert.Equal(("38 of 50 people", 0.76f, false), lines.Where(line => line.Name == "A real city").Select(line => (line.State, line.Share, line.IsDone)).Single());
        Assert.Empty(lines.Single(line => line.Name == "The first child").State);
        Assert.Equal(("Spring, year 1", 1f, true), lines.Where(line => line.Name == "A real town").Select(line => (line.State, line.Share, line.IsDone)).Single());
    }

    [Fact]
    public void The_page_names_the_workplaces_with_no_worker()
    {
        string Text() => AchievementWords.City(_world, English, Branch.Crafts).Single(line => line.Achievement == Achievement.AllCrafts).Text;
        Assert.Equal("Each kind of workplace has a worker. Still without a worker: chopping place, stone pit, small field and 10 more.", Text());

        BuildingType[] last = [BuildingType.ChoppingPlace, BuildingType.Mill, BuildingType.Weaver, BuildingType.Potter];
        foreach (var type in AchievementKinds.IdleCrafts(_world).Except(last))
        {
            Work(type);
        }
        Assert.EndsWith("chopping place, mill, weaver and potter.", Text(), StringComparison.Ordinal);
        Work(BuildingType.Weaver);
        Work(BuildingType.Potter);
        Assert.Equal("Each kind of workplace has a worker. Still without a worker: chopping place and mill.", Text());

        // The city has the later building for the same work, so its own name helps more. A site counts too.
        Building(BuildingType.WoodCamp);
        Assert.Equal("Each kind of workplace has a worker. Still without a worker: wood camp and mill.", Text());
        Work(BuildingType.Mill);
        Assert.Equal("Each kind of workplace has a worker. Still without a worker: wood camp.", Text());
        Earn(Achievement.AllCrafts);
        Assert.Equal("Each kind of workplace has a worker.", Text());
    }

    [Fact]
    public void The_way_to_the_bread_names_the_buildings_that_the_city_has()
    {
        string Text() => AchievementWords.City(_world, English, Branch.Crafts).Single(line => line.Achievement == Achievement.OwnBread).Text;
        Assert.Equal("Somebody works in each of these places: small field, mill, clay oven.", Text());
        Building(BuildingType.Bakery);
        Assert.Equal("Somebody works in each of these places: small field, mill, bakery.", Text());
    }

    [Theory]
    [InlineData(BuildingType.ChoppingPlace)]
    [InlineData(BuildingType.WoodCamp)]
    public void The_first_woodcutter_counts_in_each_place_for_wood_so_the_words_name_no_building(BuildingType place)
    {
        Work(place);
        Assert.True(AchievementKinds.Of(Achievement.FirstCamp).Look(_world).IsDone);
        foreach (var texts in (Texts[])[English, Texts.Load("es")])
        {
            var words = texts["achievement.FirstCamp.help"] + texts["achievement.FirstCamp.done"];
            Assert.DoesNotContain(texts["building.WoodCamp"], words, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(texts["building.ChoppingPlace"], words, StringComparison.OrdinalIgnoreCase);
        }
    }

    private Entity Building(BuildingType type)
    {
        var building = _world.Create();
        _world.Set(building, new Building(type, 0, 0, 0));
        _world.Set(building, Stock.Empty);
        return building;
    }

    private void Work(BuildingType type)
    {
        var person = _world.Create();
        _world.Set(person, new Citizen(Sex.Female, 0, 50, 50, 50));
        _world.Set(person, new Job(Building(type).Id, false));
    }

    [Fact]
    public void The_page_of_all_games_says_when_and_where()
    {
        var lines = AchievementWords.All(Profile.Of([Achievement.Town], 1_800_000_000, "Aurelia Alba"), English, Branch.Families);
        Assert.EndsWith("/01/2027, in Aurelia Alba", lines.Single(line => line.IsDone).State, StringComparison.Ordinal);
        Assert.All(lines.Where(line => !line.IsDone), line => Assert.Empty(line.State));
    }

    [Fact]
    public void One_message_can_have_one_or_many_achievements()
    {
        Assert.Equal(("A real city", "Fifty people live here now."), AchievementWords.Message(English, [Achievement.Town]));
        Assert.Equal(("2 achievements", "The first axes · A real city"), AchievementWords.Message(English, [Achievement.FirstCamp, Achievement.Town]));
    }

    [Fact]
    public void Each_achievement_and_branch_has_all_its_words()
    {
        var keys = Enum.GetValues<Achievement>().SelectMany(item => (string[])[$"achievement.{item}", $"achievement.{item}.help", $"achievement.{item}.done"])
            .Concat(AchievementKinds.All.Where(kind => kind.Look(_world).Needs > 1).Select(kind => $"achievement.{kind.Achievement}.progress"))
            .Concat(Enum.GetValues<Branch>().Select(branch => $"branch.{branch}"));
        Assert.Equal([], keys.Where(key => !English.Has(key)));
    }
}
