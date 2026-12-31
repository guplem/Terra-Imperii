using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using RuleNotice = Terra.Sim.Notices.Notice;

namespace Terra.Play.Tests;

// The advice looks at the stock first, and the player has one choice of the importance for each kind of work.
public sealed class ImportanceWordTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new(128);

    private string[] Lines() => [.. CityWords.AllNotices(_town.World, English).Select(notice => notice.Text)];

    private void EmptyCamp(Severity severity) =>
        _town.World.Set(_town.World.Create(), new RuleNotice(NoticeKind.NoTrees, severity, SmallTown.At(9, 9), 0, 1, 0, 0));

    [Theory]
    // With 40 logs to spare nobody needs a camp. The last camp is worth a word early, and another one only when wood is low.
    [InlineData(45, Severity.Warning, false)]
    [InlineData(20, Severity.Warning, true)]
    [InlineData(20, Severity.Info, false)]
    [InlineData(5, Severity.Info, true)]
    public void A_camp_without_trees_asks_for_another_one_only_when_the_city_needs_wood(int logs, Severity severity, bool isSaid)
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, logs));
        EmptyCamp(severity);
        Assert.Equal(isSaid ? ["The wood camp has no trees near it. Build another one beside a forest"] : [], Lines());
    }

    [Fact]
    public void A_camp_that_nobody_needs_says_so_and_is_no_problem()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 45));
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40);
        Assert.Equal("You have enough wood", BuildingWords.State(_town.World, English, camp.Id));
        var cutter = _town.Person(41, 47);
        _town.World.Set(cutter, new Job(camp.Id, true));
        Assert.Equal("You have enough wood", BuildingWords.State(_town.World, English, camp.Id));
        _town.World.Destroy(cutter);
        Assert.Empty(Lines());
        Assert.Equal(Level.Good, LifeWords.Of(_town.World, English, LifePage.Work, LifeTime.Day).Rows.Single(line => line.Work == BuildingType.WoodCamp).Level);

        Assert.Equal(0, ImportanceWords.OpenJobs(_town.World, camp));

        _town.World.Set(store, new Stock(Amounts.Empty));
        Assert.Equal(3, ImportanceWords.OpenJobs(_town.World, camp));
        Assert.Equal("Nobody works here yet", BuildingWords.State(_town.World, English, camp.Id));
        Assert.Equal(["Wood camp: nobody works here"], Lines());
        var row = LifeWords.Of(_town.World, English, LifePage.Work, LifeTime.Day).Rows.Single(line => line.Work == BuildingType.WoodCamp);
        Assert.Equal((Level.Bad, BuildingType.WoodCamp), (row.Level, row.Work));
    }

    [Fact]
    public void A_place_of_food_that_nobody_needs_is_no_problem()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 80));
        var bakery = _town.Building(BuildingType.Bakery, 40, 40);
        var well = _town.Building(BuildingType.Well, 50, 40);
        _town.World.Set(_town.Person(10, 10), Needs.Fresh);
        Assert.Equal("You have enough food", BuildingWords.State(_town.World, English, bakery.Id));
        Assert.Equal("Nobody needs more of this work now", BuildingWords.State(_town.World, English, well.Id));
        Assert.Equal(0, ImportanceWords.OpenJobs(_town.World, bakery));
        Assert.DoesNotContain(Lines(), line => line.Contains("nobody works here", StringComparison.Ordinal));

        _town.World.Set(store, new Stock(Amounts.Empty));
        Assert.DoesNotContain(Lines(), line => line.StartsWith("Bakery: nobody works here", StringComparison.Ordinal));
        _town.World.Set(bakery, new Stock(Amounts.Of((Good.Flour, 1), (Good.Water, 1))));
        Assert.Contains(Lines(), line => line.StartsWith("Bakery: nobody works here", StringComparison.Ordinal));
    }

    [Fact]
    public void An_empty_farm_is_a_problem_only_while_something_grows()
    {
        var farm = _town.Farm(20, 20, 30);
        Assert.Equal(["Farm: nobody works here"], Lines());
        while (!Clock.IsWinter(_town.World.Now))
        {
            _town.World.Tick();
        }
        Assert.Equal("The field sleeps until spring", BuildingWords.State(_town.World, English, farm.Id));
        Assert.Equal(0, ImportanceWords.OpenJobs(_town.World, farm));
        Assert.Empty(Lines());
        Assert.Equal(Level.Good, LifeWords.Of(_town.World, English, LifePage.Work, LifeTime.Day).Rows.Single().Level);
    }

    [Fact]
    public void An_empty_camp_with_no_trees_asks_for_trees_and_not_for_people()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40);
        Assert.Equal(["Wood camp: nobody works here"], Lines());
        _town.World.Set(_town.World.Create(), new RuleNotice(NoticeKind.NoTrees, Severity.Warning, SmallTown.At(9, 9), camp.Id, 1, 0, 0));
        _town.World.Set(camp, new BareCamp());
        Assert.Equal("No trees are left near it", BuildingWords.State(_town.World, English, camp.Id));
        Assert.Equal(["The wood camp has no trees near it. Build another one beside a forest"], Lines());
        Assert.Equal(0, ImportanceWords.OpenJobs(_town.World, camp));

        // A second empty camp has trees, so it waits for people.
        _town.Building(BuildingType.WoodCamp, 60, 40);
        Assert.Contains("Wood camp: nobody works here", Lines());
    }

    // The rules look for the trees here, and not the test: camp A has none, and camp B stands beside a forest.
    private (Entity Bare, Entity Green) TwoCamps(int sent, int free)
    {
        var (bare, green) = (_town.Building(BuildingType.WoodCamp, 8, 8), _town.Building(BuildingType.WoodCamp, 100, 100));
        for (var i = 0; i < 40; i++)
        {
            _town.Tree(98 + (i % 10), 106 + (i / 10));
        }
        for (var i = 0; i < sent; i++)
        {
            _town.Order(new AssignJob(_town.Settler(8 + i, 16).Id, bare.Id, true));
        }
        for (var i = 0; i < free; i++)
        {
            _town.Settler(98 + i, 98);
        }
        _town.Run(60);
        return (bare, green);
    }

    [Fact]
    public void A_camp_beside_a_forest_lacks_people_and_not_trees_also_when_the_player_sent_everybody_to_the_camp_without_trees()
    {
        var (bare, green) = TwoCamps(sent: 3, free: 0);
        Assert.Equal("Nobody works here yet", BuildingWords.State(_town.World, English, green.Id));
        Assert.Equal("No trees are left near it", BuildingWords.State(_town.World, English, bare.Id));
        Assert.Equal((3, 0), (ImportanceWords.OpenJobs(_town.World, green), ImportanceWords.OpenJobs(_town.World, bare)));
        Assert.Contains("Wood camp: nobody works here", Lines());

        // The forest still has free jobs, so a third camp would not help.
        Assert.Contains("The wood camp has no trees near it", Lines());
    }

    // The notice names only the first one.
    [Fact]
    public void Each_of_two_camps_without_trees_says_so_also_with_people_in_it()
    {
        Entity[] camps = [_town.Building(BuildingType.WoodCamp, 8, 8), _town.Building(BuildingType.WoodCamp, 40, 8)];
        foreach (var camp in camps)
        {
            _town.Order(new AssignJob(_town.Settler(20, 20).Id, camp.Id));
        }
        _town.Run(60);
        Assert.All(camps, camp => Assert.Single(HireSystem.Workers(_town.World, camp)));
        Assert.All(camps, camp => Assert.Equal("No trees are left near it", BuildingWords.State(_town.World, English, camp.Id)));
    }

    [Fact]
    public void The_page_of_the_work_counts_the_free_jobs_of_the_camp_with_trees()
    {
        var (bare, green) = TwoCamps(sent: 0, free: 2);
        Assert.Single(HireSystem.Workers(_town.World, green));
        Assert.Equal((2, 0), (ImportanceWords.OpenJobs(_town.World, green), ImportanceWords.OpenJobs(_town.World, bare)));
        Assert.Equal("No trees are left near it", BuildingWords.State(_town.World, English, bare.Id));
        var row = LifeWords.Of(_town.World, English, LifePage.Work, LifeTime.Day).Rows.Single(item => item.Work == BuildingType.WoodCamp);
        Assert.Equal(Level.Low, row.Level);
    }

    // A city with 20 homes and one full store. The trees that somebody cuts now count for the camp, so they count here too.
    [Fact, Trait("Time", "Long")]
    public void The_camp_never_says_enough_wood_while_a_notice_asks_for_more_logs()
    {
        _town.WaitUntil((2 * Calendar.TicksPerSeason) - Calendar.TicksPerDay);
        _town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 80), (Good.Bread, 80));
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40, 0, (Good.StoneAxe, 3));
        for (var i = 0; i < 80; i++)
        {
            _town.Tree(38 + (i % 10), 46 + (i / 10));
        }
        for (var i = 0; i < 20; i++)
        {
            var hut = _town.Building(BuildingType.Hut, 4 + (i % 10 * 11), 80 + (i / 10 * 12), 0, (Good.Wood, Pantry.LogsPerWinter - 5));
            _town.World.Set(_town.Settler(36 + i, 38), new Resident(hut.Id));
        }
        var (asked, enough) = (0, 0);
        for (var i = 0; i < Calendar.TicksPerDay / 2; i++)
        {
            _town.Run(1);
            var isAsked = Lines().Any(line => line.Contains("more logs for the winter", StringComparison.Ordinal));
            var isEnough = BuildingWords.State(_town.World, English, camp.Id).StartsWith("You have enough wood", StringComparison.Ordinal);
            Assert.False(isAsked && isEnough, $"Both after {i} ticks.");

            // The bar at the top has the color of the message.
            Assert.Equal(isAsked ? Level.Low : Level.Good, CityState.Of(_town.World).Fuel);
            (asked, enough) = (asked + (isAsked ? 1 : 0), enough + (isEnough ? 1 : 0));
        }

        // The player heard of the logs, and the camp brought them.
        Assert.True(asked > 0 && enough > 0, $"{asked}, {enough}");
    }

    [Fact]
    public void A_full_shelf_is_only_worth_a_word_when_no_store_has_room_for_a_good_that_the_city_needs()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 80), (Good.Bread, 80));
        Assert.Equal(["No store has more room for bread. Build a granary"], Lines());
        _town.Building(BuildingType.Store, 40, 20);
        Assert.Empty(Lines());
    }

    [Fact]
    public void A_choice_shows_at_once_also_while_its_order_waits()
    {
        Assert.Equal(Importance.Normal, ImportanceWords.Of(_town.World, [], BuildingType.Quarry));
        ChooseImportance[] waiting = [new(BuildingType.Quarry, Importance.Low), new(BuildingType.Quarry, Importance.High), new(BuildingType.Farm, Importance.Low)];
        Assert.Equal(Importance.High, ImportanceWords.Of(_town.World, waiting, BuildingType.Quarry));
        _town.Order(waiting[0]);
        _town.Run(1);
        Assert.Equal(Importance.Low, ImportanceWords.Of(_town.World, [], BuildingType.Quarry));
        Assert.Equal(2, ImportanceWords.OpenJobs(_town.World, _town.Building(BuildingType.Quarry, 40, 40)));

        // The key goes through all of them.
        var (all, now) = (new HashSet<Importance>(), Importance.Normal);
        while (all.Add(now))
        {
            now = ImportanceWords.After(now);
        }
        Assert.Equal(ImportanceWords.All.Count, all.Count);
    }

    // The importance changes no stock, so the help says where the player chooses it.
    [Fact]
    public void The_help_says_when_nobody_comes_to_a_work_with_a_stock()
    {
        Assert.EndsWith("With enough stone, nobody comes. You choose in a store how much to keep.", ImportanceWords.Help(_town.World, English, BuildingType.Quarry, Importance.High), StringComparison.Ordinal);
        Assert.EndsWith("With enough pots, nobody comes.", ImportanceWords.Help(_town.World, English, BuildingType.Potter, Importance.High), StringComparison.Ordinal);
        Assert.EndsWith("With enough food, other work goes first.", ImportanceWords.Help(_town.World, English, BuildingType.Farm, Importance.High), StringComparison.Ordinal);
        Assert.Equal(English["importance.Low.help"], ImportanceWords.Help(_town.World, English, BuildingType.WoodCamp, Importance.Low));
    }

    // The player chose it, so an empty place is no fault.
    [Fact]
    public void An_unimportant_place_with_nobody_waits_and_warns_of_nothing()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 80));
        var quarry = _town.Building(BuildingType.ClayPit, 40, 40, 0);
        var before = ImportanceWords.LacksPeople(_town.World, quarry);
        _town.Order(new ChooseImportance(BuildingType.ClayPit, Importance.Low));
        _town.Run(1);
        Assert.Equal((true, false), (before, ImportanceWords.LacksPeople(_town.World, quarry)));
        Assert.Equal("Low priority: waits for somebody with nothing else to do", BuildingWords.State(_town.World, English, quarry.Id));
    }
}
