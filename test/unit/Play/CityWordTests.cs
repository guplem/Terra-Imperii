using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class CityWordTests
{
    private static readonly Texts English = Texts.Load("en");

    [Fact]
    public void A_person_has_the_same_name_for_ever_and_a_best_skill()
    {
        var town = new SmallTown();
        var person = town.Person(20, 20).Id;
        Assert.Equal(PersonWords.Name(town.World, English, person), PersonWords.Name(town.World, English, person));
        Assert.Null(PersonWords.BestSkill(town.World, person));
        town.World.Set(new(person), Skills.None.After(Skill.Baking, 6_000));
        Assert.Equal((Skill.Baking, 500), PersonWords.BestSkill(town.World, person));
    }

    [Fact]
    public void The_date_goes_through_the_seasons()
    {
        Assert.Equal("Spring, year 1", CityWords.Date(English, 0));
        Assert.Equal("Winter, year 2", CityWords.Date(English, Calendar.TicksPerYear + (3 * Calendar.TicksPerDay)));
        Assert.Equal(0.5f, CityWords.SeasonShare(Calendar.TicksPerDay / 2));
    }

    [Fact]
    public void A_calm_warning_says_which_good_is_missing()
    {
        var town = new SmallTown();
        Piles.Drop(town.World, SmallTown.At(26, 20), Good.Wood, 4);
        Piles.Drop(town.World, SmallTown.At(26, 24), Good.Bricks, 4);
        var site = town.Site(BuildingType.Well, 20, 20);
        Assert.Empty(CityWords.Notices(town.World, English));
        town.Run(1_000);
        Assert.Equal(("Well: it needs stone. Build a quarry", site.Id, BuildingType.Quarry, "Well waits for stone"), Said());
        town.Site(BuildingType.Quarry, 40, 40);
        Assert.Equal(("Well: the site waits for stone", site.Id, null, "Well waits for stone"), Said());
        town.Building(BuildingType.Mill, 30, 30, 0, (Good.Grain, 1));
        Assert.Contains("Mill: nobody works here", CityWords.Notices(town.World, English).Select(notice => notice.Text));

        (string, int, BuildingType?, string) Said() => CityWords.Notices(town.World, English)[0] is var notice ? (notice.Text, notice.Target, notice.Build, notice.Line) : default;
    }

    [Theory]
    [InlineData(ErrandKind.Eat, Deed.Take, "Goes to eat")]
    [InlineData(ErrandKind.Eat, Deed.Eat, "Eats")]
    [InlineData(ErrandKind.Drink, Deed.Walk, "Goes to drink")]
    [InlineData(ErrandKind.Sleep, Deed.Enter, "Goes to bed")]
    [InlineData(ErrandKind.Sleep, Deed.Sleep, "Sleeps")]
    [InlineData(ErrandKind.Warm, Deed.Kindle, "Gets warm at the fire")]
    public void The_needs_of_the_body_have_words(ErrandKind kind, Deed deed, string words)
    {
        var town = new SmallTown();
        var (person, place) = (town.Person(20, 20), town.Building(BuildingType.Store, 30, 30));
        town.World.Set(person, new Errand(kind, 0, place.Id, Good.Bread, 1));
        town.World.Set(person, new Doing(new(deed, place.Id), 0, 10));
        Assert.Equal(words, PersonWords.Doing(town.World, English, person.Id));
        town.World.Set(person, new Leaving(new(0, 0), 0));
        Assert.Equal("Leaves the city for ever", PersonWords.Doing(town.World, English, person.Id));
    }

    private static int Step(SmallTown town, string name) => Enumerable.Range(0, Goals.Steps(town.World).Count).Single(step => Goals.Steps(town.World)[step].Name == name);

    [Fact]
    public void A_bench_with_nothing_to_make_lacks_nobody()
    {
        var town = new SmallTown();
        var bench = town.Building(BuildingType.ToolBench, 20, 20);
        town.Run(1);
        Assert.Equal((false, "The city has all the tools that it needs"), (ImportanceWords.LacksPeople(town.World, bench), BuildingWords.State(town.World, English, bench.Id)));
        var maker = town.Settler(22, 25);
        town.World.Set(maker, new Job(bench.Id, true));
        Assert.Equal("The city has all the tools that it needs", PersonWhy.Of(town.World, English, maker.Id));

        // The bench looks only at the list, so it knows nothing of the other tools.
        town.World.Set(bench, new Stock(Amounts.Of((Good.StonePick, 1))));
        town.Order(new AskFor(bench.Id, Good.StonePick, AskForm.Keep, 1));
        town.Run(2);
        Assert.Equal("Nothing of your list is missing", BuildingWords.State(town.World, English, bench.Id));
        town.Order(new StopAsking(bench.Id, Good.StonePick, false));

        // A tool is missing here, and the city has nothing to make it from.
        town.World.Set(town.Settler(12, 15), new Job(town.Building(BuildingType.WoodCamp, 10, 10).Id, true));
        town.Run(200);
        Assert.StartsWith("Waits for", BuildingWords.State(town.World, English, bench.Id), StringComparison.Ordinal);
    }

    // What Rome does before its first well, and the shrine after it.
    private static SmallTown AfterTheStart()
    {
        var town = new SmallTown();
        town.Building(BuildingType.GatherersCamp, 58, 58);
        town.Building(BuildingType.ToolBench, 52, 58);
        town.Building(BuildingType.Shrine, 46, 58);
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Hut, 58, 4 + (i * 6));
        }
        return town;
    }

    [Fact]
    public void Each_goal_comes_after_the_last_one_and_has_words()
    {
        var town = AfterTheStart();

        // After the first winter, so no goal waits.
        town.WaitUntil(Calendar.TicksPerYear);
        KnowledgeRules.Teach(town.World, [Piece.Arch, Piece.Weights]);
        var goals = new GoalList();
        var well = Step(town, "Well");
        var site = town.Site(BuildingType.Well, 10, 10);
        Piles.Drop(town.World, SmallTown.At(12, 14), Good.Wood, 4);
        Piles.Drop(town.World, SmallTown.At(14, 14), Good.Bricks, 4);
        Assert.Equal("Well: it needs 8 stones. Build a quarry", Goals.Words(town.World, English, well));
        town.World.Set(site, new Stock(BuildingKinds.Of(BuildingType.Well, Civilization.Rome).Cost));
        Assert.StartsWith("Well: work in progress", Goals.Words(town.World, English, well), StringComparison.Ordinal);
        Assert.Equal((-1, well), (goals.Update(town.World), goals.Current));
        for (var i = well; i < Goals.Steps(town.World).Count; i++)
        {
            var goal = Goals.Steps(town.World)[i];
            Assert.True(English.Has($"goal.{goal.Name}"));
            Assert.DoesNotContain("goal.", Goals.Name(town.World, English, i), StringComparison.Ordinal);
            if (goal.Count == 0 || goal.Name == "Shrine")
            {
                continue;
            }
            Assert.Equal(i, goals.Current);
            if (goal.Makes != Good.None)
            {
                GoalTests.FirstLoaves(town.World);
            }
            for (var copy = 0; copy < goal.Count && goal.Types.Count > 0; copy++)
            {
                town.Building(goal.Types[^1], 5 + (i * 7), 20 + (copy * 8));
            }
            Assert.Equal(1, Goals.Share(town.World, i));
            Assert.Equal(i, goals.Update(town.World));
        }
        Assert.Equal((-1, Goals.Steps(town.World).Count - 1), (goals.Current, goals.Done));
    }

    [Fact]
    public void From_the_first_summer_the_wood_for_the_winter_comes_before_the_other_goals()
    {
        var town = new SmallTown();
        var goals = new GoalList();
        var wood = Enumerable.Range(0, Goals.Steps(town.World).Count).Single(step => Goals.IsWood(town.World, step));
        Household(town);
        goals.Update(town.World);
        Assert.Equal(0, goals.Current);
        town.WaitUntil(Calendar.TicksPerDay);
        Household(town);
        goals.Update(town.World);
        Assert.Equal(wood, goals.Current);
        Assert.StartsWith("Before the winter, keep 5 logs: 5 for each home. You have 0 free logs. Build a place for the woodcutters beside a forest (B, Village, Materials, then Q)", Goals.Words(town.World, English, wood), StringComparison.Ordinal);
        var store = town.Building(BuildingType.Store, 50, 50, 0, (Good.Wood, 2));
        var camp = town.Site(BuildingType.WoodCamp, 30, 50);
        Assert.Contains("You have 0 free logs. Finish the place of the woodcutters", Goals.Words(town.World, English, wood), StringComparison.Ordinal);
        town.World.Remove<Site>(camp);
        Assert.Contains("You have 2 free logs. Set the importance of the woodcutters to high", Goals.Words(town.World, English, wood), StringComparison.Ordinal);
        Assert.Equal(0.4f, Goals.Share(town.World, wood), 3);

        // With enough wood, the next goal comes. But a site can take the wood again, so it is no good news yet.
        town.World.Set(store, new Stock(Amounts.Of((Good.Wood, 5))));
        Assert.Equal((-1, 0), (goals.Update(town.World), goals.Current));
        var site = town.Site(BuildingType.Hut, 12, 40);
        Assert.Equal((-1, wood), (goals.Update(town.World), goals.Current));
        town.World.Destroy(site);
        Assert.Equal((-1, 0), (goals.Update(town.World), goals.Current));

        // The end of the autumn decides, and it is good news only once.
        town.WaitUntil((3 * Calendar.TicksPerDay) - 300);
        Household(town);
        // Nothing new begins so late, so no other goal takes its place before the winter.
        Assert.Equal((wood, -1), (goals.Update(town.World), goals.Current));
        Assert.Equal((-1, -1), (goals.Update(town.World), goals.Current));

        // In winter the fires burn it, and the goal stays away.
        town.World.Set(store, Stock.Empty);
        while (town.World.Now < 3 * Calendar.TicksPerDay)
        {
            town.World.Tick();
        }
        Assert.Equal((-1, 0), (goals.Update(town.World), goals.Current));
    }

    // A loaded game has a new list, and the player already heard the good news.
    [Fact]
    public void A_town_with_a_school_does_not_go_back_to_the_days_of_the_first_huts()
    {
        var town = new SmallTown();
        Assert.False(Goals.IsDone(town.World, 0));
        town.Building(BuildingType.School, 40, 40);
        Assert.Equal(["Straw", "Tools", "NewHome"], Enumerable.Range(0, Goals.Steps(town.World).Count).Where(step => Goals.IsDone(town.World, step)).Select(step => Goals.Steps(town.World)[step].Name).Intersect(["Straw", "Tools", "NewHome", "Well", "Shrine"]));
    }

    [Fact]
    public void A_goal_that_was_done_before_the_load_is_no_news()
    {
        var town = new SmallTown();
        town.WaitUntil((3 * Calendar.TicksPerDay) - 300);
        Household(town);
        var store = town.Building(BuildingType.Store, 50, 50, 0, (Good.Wood, 9));
        var goals = new GoalList();
        Assert.Equal((-1, -1), (goals.Update(town.World), goals.Current));
        town.World.Set(store, Stock.Empty);
        goals.Update(town.World);
        town.World.Set(store, new Stock(Amounts.Of((Good.Wood, 9))));
        Assert.Equal((-1, -1), (goals.Update(town.World), goals.Current));
    }

    [Fact]
    public void In_winter_it_is_too_late_for_the_goal_of_the_wood()
    {
        var town = new SmallTown();
        town.WaitUntil(3 * Calendar.TicksPerDay);
        Household(town);
        var goals = new GoalList();
        goals.Update(town.World);
        Assert.Equal(0, goals.Current);
    }

    private static void Household(SmallTown town) =>
        town.World.Set(town.World.All<Building>().FirstOrDefault(item => item.Component.Type == BuildingType.Hut).Entity is { Id: > 0 } hut ? hut : town.Building(BuildingType.Hut, 56, 8), new Household(2, false, 10, false, false));

    [Fact]
    public void Free_people_have_no_job_and_idle_people_have_no_task()
    {
        var town = new SmallTown();
        var (worker, idle) = (town.Person(20, 20), town.Person(22, 20));
        town.Person(24, 20, 7);
        town.World.Set(worker, new Job(1, true));
        town.World.Set(worker, new Errand(ErrandKind.Craft, 1));
        Assert.Equal([idle.Id], CityWords.Free(town.World));
        Assert.Equal([idle.Id], CityWords.Idle(town.World));
        town.World.Set(idle, new Doing(Act.Drop(Good.Wood, 1), 0, 10));
        Assert.Empty(CityWords.Idle(town.World));
    }

    [Fact]
    public void The_hints_go_away_one_after_another_when_the_player_did_them()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 10, 10);
        var hints = new Hints();
        Assert.False(hints.Watch(town.World));
        Assert.Equal("hint.camera", hints.Key);
        hints.CameraMoved();
        hints.Gave(town.World, new PlaceBuilding(BuildingType.Hut, 1, 1, 0));
        Assert.Equal("hint.wood-camp", hints.Key);
        hints.Gave(town.World, new PlaceBuilding(BuildingType.WoodCamp, 20, 20, 0));
        Assert.Equal("hint.people", hints.Key);

        // Only a tree or a site gives the wood that the next words speak of.
        hints.Gave(town.World, new Response(Answer.Work, "order.live-here", [new MoveHome(1, 2)]));
        hints.Gave(town.World, new Response(Answer.Work, "order.work", [new AssignJob(1, store.Id)]));
        hints.Gave(town.World, new Send(1, new(ErrandKind.Drink, 2)));
        Assert.Equal("hint.people", hints.Key);
        hints.Gave(town.World, new Send(1, new(ErrandKind.Chop, 2)));
        Assert.Equal("hint.first-log", hints.Key);
        town.Building(BuildingType.WoodCamp, 20, 20);
        town.World.Set(store, new Stock(Amounts.Of((Good.Wood, 1))));
        Assert.True(hints.Watch(town.World));
        Assert.Null(hints.Key);
        Assert.False(hints.Watch(town.World));
        var skipped = new Hints();
        skipped.Skip();
        Assert.Equal(-1, skipped.Current);
    }
}
