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
        Assert.Equal("Winter, year 2", CityWords.Date(English, Calendar.TicksPerYear + (3 * Calendar.TicksPerSeason)));
    }

    [Fact]
    public void A_pill_for_each_day_shows_how_far_the_season_is()
    {
        // The middle of the second day of the first summer: one day is over, one is half over, and all others are still to come.
        var now = Calendar.TicksPerSeason + (Calendar.TicksPerDay * 3 / 2);
        var days = CityWords.SeasonDays(now);
        Assert.Equal(Calendar.DaysPerSeason, days.Count);
        Assert.Equal([1f, 0.5f], days.Take(2));
        Assert.All(days.Skip(2), day => Assert.Equal(0, day));

        Assert.Equal($"Day 2 of {Calendar.DaysPerSeason}. The winter comes in {(2 * Calendar.DaysPerSeason) - 1} days.", CityWords.DayOfSeason(English, now));
        Assert.Equal($"Day {Calendar.DaysPerSeason} of {Calendar.DaysPerSeason}. The winter comes in 1 day.", CityWords.DayOfSeason(English, (3 * Calendar.TicksPerSeason) - 10));
        Assert.Equal($"Day 1 of {Calendar.DaysPerSeason}. The spring comes in {Calendar.DaysPerSeason} days.", CityWords.DayOfSeason(English, 3 * Calendar.TicksPerSeason));
        Assert.Equal("Summer, day 2, year 1", CityWords.Day(English, now));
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
        Assert.Equal(("Well: it needs stone. Dig a stone pit", site.Id, BuildingType.Quarry, "Well waits for stone"), Said());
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
        Assert.Equal("Leaves for ever", PersonWords.Doing(town.World, English, person.Id));
    }

    [Fact]
    public void A_bench_with_nothing_to_make_lacks_nobody()
    {
        var town = new SmallTown();
        var bench = town.Building(BuildingType.ToolBench, 20, 20);
        town.Run(1);
        Assert.Equal((false, "No tool is missing"), (ImportanceWords.LacksPeople(town.World, bench), BuildingWords.State(town.World, English, bench.Id)));
        var maker = town.Settler(22, 25);
        town.World.Set(maker, new Job(bench.Id, true));
        Assert.Equal("No tool is missing", PersonWhy.Of(town.World, English, maker.Id));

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

    // A loaded game has a new list, and the player already heard the good news.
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
}
