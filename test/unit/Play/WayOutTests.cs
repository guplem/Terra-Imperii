using Terra.Play.Cities;
using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Deals;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Play.Tests;

/// <summary>The notices about wood and food have one button with the best way out, and the button does what it says.</summary>
public sealed class WayOutTests
{
    private const string Fuel = "notice.LittleFuel";
    private const string Food = "notice.LittleFood";
    private static readonly Texts English = Texts.Load("en");

    // A village on a warm morning of summer, with food and nearly no wood.
    internal static (SmallTown Town, Entity Store) Village(int day = 1, int logs = 0, int bread = 80, int couples = 3)
    {
        var (town, store) = Hamlet(2, couples, (Good.Bread, 80 * Math.Max(1, day)), (Good.Wood, 60));
        town.WaitUntil(day * Calendar.TicksPerSeason);
        foreach (var (home, _) in town.World.All<Household>())
        {
            town.World.Set(home, new Stock(Amounts.Empty));
        }
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, bread), (Good.Wood, logs))));
        return (town, store);
    }

    // The rules look at the city each ten seconds.
    internal static (Notice Row, NextStep? Step) Look(SmallTown town, string key)
    {
        town.Run(100);
        var all = Told(town.World);
        var row = Assert.Single(all, notice => notice.Key == key);
        return (row, NextSteps.Of(town.World, English, all, row.Target, row.Id));
    }

    // The first look at the list begins the search for food in the land, and the next one has its answer.
    private static IReadOnlyList<Notice> Told(World world)
    {
        CityWords.AllNotices(world, English);
        WayOut.Wait(world);
        return CityWords.AllNotices(world, English);
    }

    private static void FillCamp(SmallTown town, Entity camp)
    {
        for (var i = HireSystem.Workers(town.World, camp).Count; i < town.World.Get<Building>(camp).Kind.Jobs; i++)
        {
            town.World.Set(town.Person(40 + i, 20), new Job(camp.Id, true));
        }
    }

    private static Entity Camp(SmallTown town, int trees = 12)
    {
        for (var i = 0; i < trees; i++)
        {
            town.Tree(44 + (i % 4 * 2), 12 + (i / 4 * 2));
        }
        return town.Building(BuildingType.ChoppingPlace, 44, 20);
    }

    [Fact]
    public void With_no_place_for_the_woodcutters_the_button_builds_the_first_one()
    {
        var (town, _) = Village();
        var (row, step) = Look(town, Fuel);
        Assert.Equal((StepKind.Build, BuildingType.ChoppingPlace, "Build a chopping place"), (step!.Kind, step.Build, step.Text));
        Assert.EndsWith("Build a chopping place", row.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_place_that_people_build_already_is_what_the_button_shows()
    {
        var (town, _) = Village();
        var site = town.Site(BuildingType.ChoppingPlace, 44, 20);
        var (row, step) = Look(town, Fuel);
        Assert.Equal((StepKind.Look, site.Id, "See the building site"), (step!.Kind, step.Thing, step.Text));
        Assert.Contains("Finish the chopping place", row.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Woodcutters_with_no_trees_get_another_place()
    {
        var (town, _) = Village();
        var camp = Camp(town, trees: 0);
        var (row, step) = Look(town, Fuel);
        Assert.True(town.World.Has<BareCamp>(camp));
        Assert.Equal((StepKind.Build, BuildingType.ChoppingPlace), (step!.Kind, step.Build));
        Assert.Contains("beside a forest", row.Text, StringComparison.Ordinal);
    }

    // Seven homes still want 35 logs for the winter and the city wants 75. With 30, the work is not urgent for the rules, so the player decides.
    private static (SmallTown Town, Entity Camp) BigVillage()
    {
        var (town, store) = Hamlet(7, 4, (Good.Bread, 200), (Good.Wood, 60));
        town.WaitUntil(Calendar.TicksPerSeason);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 200), (Good.Wood, 30))));
        foreach (var (home, _) in town.World.All<Household>())
        {
            town.World.Set(home, new Stock(Amounts.Of((Good.Wood, Pantry.LogsPerWinter - 5))));
        }
        var camp = Camp(town);
        var people = town.World.All<Needs>().Select(item => item.Entity).Where(person => Body.IsAdult(town.World.Get<Citizen>(person), town.World.Now)).ToArray();
        for (var i = 0; i < people.Length / 2; i++)
        {
            // Other work that is as useful has all the people. They came alone, so they can leave it.
            var other = town.Building(BuildingType.GatherersCamp, 4, 16 + (i * 5));
            town.Wild(WildType.HighGrass, 10, 16 + (i * 5));
            town.World.Set(people[2 * i], new Job(other.Id));
            town.World.Set(people[(2 * i) + 1], new Job(other.Id));
        }
        return (town, camp);
    }

    [Fact]
    public void A_free_place_gets_a_higher_importance_when_that_brings_people()
    {
        var (town, camp) = BigVillage();
        var (row, step) = Look(town, Fuel);
        Assert.Equal((StepKind.Importance, BuildingType.ChoppingPlace, "Chopping place: high priority"), (step!.Kind, step.Build, step.Text));
        Assert.Contains("Raise its priority", row.Text, StringComparison.Ordinal);

        // The button can stand in the panel of a store, so it names the work, and its tip begins with what the click does.
        Assert.StartsWith("People who are not pinned fill its free places first. The homes need", step.Tip, StringComparison.Ordinal);
        Assert.Equal(2, step.Tip.Split(". ").Length);

        // In a pause, the order waits. The button must not ask for what the player just did.
        var order = step.Choice!;
        Assert.Equal(new(BuildingType.ChoppingPlace, Importance.High), order);
        Assert.Null(NextSteps.Of(town.World, English, [row], row.Target, row.Id, [order]));
        var workers = HireSystem.Workers(town.World, camp).Count;
        town.Order(order);
        town.Run(100);
        Assert.True(HireSystem.Workers(town.World, camp).Count > workers, $"{workers} before");
    }

    // The rules send people there before all else, so a higher importance would change nothing.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void When_the_wood_is_short_the_button_shows_the_free_places(int day)
    {
        var (town, _) = Village(day, couples: 1);
        var camp = Camp(town);
        foreach (var (person, _) in town.World.All<Needs>())
        {
            // The player sent both to other work.
            town.World.Set(person, new Job(town.World.All<Building>().First(item => item.Component.Role == Role.Store).Entity.Id, true));
        }
        var (row, step) = Look(town, Fuel);
        Assert.Equal((StepKind.Look, camp.Id, "See where people are missing"), (step!.Kind, step.Thing, step.Text));
        Assert.Contains("pinned people are busy elsewhere", row.Text, StringComparison.Ordinal);

        // The button selects the place, and its panel has the free places. A click on one calls somebody.
        Assert.Null(step.Choice);
        town.Person(40, 24);
        var call = new SmartClick(town.World).Call(new(step.Thing), [])!;
        Assert.NotEmpty(call.Orders);
        Assert.All(call.Orders, town.Order);
        town.Run(100);
        Assert.NotEmpty(HireSystem.Workers(town.World, camp));
    }

    [Fact]
    public void A_full_place_gets_one_more()
    {
        var (town, _) = Village(day: 2);
        town.WaitUntil((3 * Calendar.TicksPerSeason) - 1_000);
        FillCamp(town, Camp(town));
        var (row, step) = Look(town, Fuel);
        Assert.Equal((StepKind.Build, BuildingType.ChoppingPlace), (step!.Kind, step.Build));
        Assert.EndsWith("Build another chopping place", row.Text, StringComparison.Ordinal);
    }

    // Else a village of ten people reads "build another one" until it has four places for the wood.
    [Fact]
    public void Woodcutters_who_bring_enough_in_time_need_no_second_place()
    {
        var (town, _) = Village();
        FillCamp(town, Camp(town));
        var (row, step) = Look(town, Fuel);
        Assert.Null(step);
        Assert.EndsWith("The woodcutters bring enough before the snow", row.Text, StringComparison.Ordinal);
    }

    // Two hands cut fast, but they cannot cut a tree that is not there.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Woodcutters_with_too_few_trees_left_promise_nothing(int trees)
    {
        var (town, _) = Village();
        town.Building(BuildingType.Hut, 4, 40);
        FillCamp(town, Camp(town, trees));
        var (row, step) = Look(town, Fuel);
        Assert.Equal((StepKind.Build, BuildingType.ChoppingPlace), (step!.Kind, step.Build));
        Assert.EndsWith("beside a forest", row.Text, StringComparison.Ordinal);
    }

    // The camp still says that its people work in the forest, so the notice must not say that the forest is gone.
    [Theory]
    [InlineData("en", 0, "The woodcutters have no trees near")]
    [InlineData("en", 2, "The woodcutters have too few trees near")]
    [InlineData("es", 0, "A los leñadores no les quedan árboles cerca")]
    [InlineData("es", 2, "A los leñadores les quedan muy pocos árboles cerca")]
    public void No_trees_and_too_few_trees_are_two_different_texts(string language, int trees, string words)
    {
        var (town, _) = Village();
        town.Building(BuildingType.Hut, 4, 40);
        FillCamp(town, Camp(town, trees));
        Look(town, Fuel);
        var row = Assert.Single(CityWords.AllNotices(town.World, Texts.Load(language)), notice => notice.Key == Fuel);
        Assert.Contains($"{words}.", row.Text, StringComparison.Ordinal);
    }

    // The sites take their logs first, so the winter gets only what comes after them.
    [Fact]
    public void Woodcutters_who_cut_only_for_the_open_sites_do_not_bring_enough()
    {
        var (town, _) = Village();
        FillCamp(town, Camp(town));
        for (var i = 0; i < 10; i++)
        {
            town.Site(BuildingType.Hut, 4 + (i % 5 * 6), 2 + (i / 5 * 6));
        }
        Assert.Equal((StepKind.Build, BuildingType.ChoppingPlace), (Look(town, Fuel).Step!.Kind, Look(town, Fuel).Step!.Build));
    }

    // The store has the logs of the winter. Somebody must carry them, and one more tree helps nobody.
    [Fact]
    public void A_cold_home_beside_enough_logs_asks_for_no_woodcutters()
    {
        var (town, _) = Village(day: 3, logs: 30);
        for (var i = 0; i < 6; i++)
        {
            town.Site(BuildingType.Hut, 4 + (i * 6), 4);
        }
        var person = town.World.All<Resident>()[0].Entity;
        town.World.Set(person, town.World.Get<Needs>(person) with { Warmth = 0, Health = 500 });
        var (row, step) = Look(town, "notice.Freezing");
        Assert.True(Pantry.MissingFuel(town.World) <= 0);
        Assert.True(Pantry.MissingWinterLogs(town.World) > 0);
        Assert.Null(step);
        Assert.EndsWith("home needs wood", row.Text, StringComparison.Ordinal);
    }

    // More woodcutters would only make another heap.
    [Fact]
    public void Logs_that_nobody_carries_away_ask_for_people_in_a_store_and_then_for_room()
    {
        var (town, camp) = BigVillage();
        var store = town.World.All<Building>().First(item => item.Component.Type == BuildingType.Store).Entity;
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 200))));
        town.World.Set(camp, new Stock(Amounts.Of((Good.Wood, 20))));
        var (row, step) = Say();
        Assert.Null(step);
        Assert.EndsWith("Send more people to a store", row.Text, StringComparison.Ordinal);

        // The player wants no log in the store, so more shelves are not the answer.
        town.Order(new FixShelf(store.Id, Good.Wood, 0, 0));
        town.Run(1);
        (row, step) = Say();
        Assert.Null(step);
        Assert.Contains("you chose to keep fewer logs", row.Text, StringComparison.Ordinal);
        town.Order(new FreeShelf(store.Id, Good.Wood));
        town.Run(1);
        town.World.Set(store, new Stock(Amounts.Of((Good.Wood, Storage.Capacity(town.World, store, Good.Wood)))));
        (row, step) = Say();
        Assert.Equal(StepKind.Build, step!.Kind);
        Assert.Contains(Good.Wood, GoodKinds.All.Where(PeopleKinds.Of(Civilization.Rome).Of(step.Build!.Value).Stores));
        Assert.EndsWith("Build one", row.Text, StringComparison.Ordinal);

        (Notice, NextStep?) Say()
        {
            var said = RuleNotices.Say(town.World, English, new(NoticeKind.LittleFuel, Severity.Info, SmallTown.At(9, 9), store.Id, 5, 0, 0), "row");
            return (said, NextSteps.Of(town.World, English, [said], store.Id));
        }
    }

    [Fact]
    public void The_words_say_how_many_logs_the_open_sites_need()
    {
        var (town, _) = Village(logs: 20);
        for (var i = 0; i < 3; i++)
        {
            town.Site(BuildingType.Hut, 4 + (i * 6), 4);
        }
        var row = Look(town, Fuel).Row;
        Assert.StartsWith($"The homes need {Pantry.MissingWinterLogs(town.World)} more logs for the winter. The open sites still need ", row.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_frozen_person_has_the_way_to_wood_and_the_notice_about_the_logs_is_quiet()
    {
        var (town, _) = Village(day: 3);
        var person = town.World.All<Resident>()[0].Entity;
        town.World.Set(person, town.World.Get<Needs>(person) with { Warmth = 0, Health = 500 });
        var (row, step) = Look(town, "notice.Freezing");
        Assert.Equal(person.Id, row.Target);
        Assert.Equal((StepKind.Build, BuildingType.ChoppingPlace), (step!.Kind, step.Build));
        Assert.DoesNotContain(CityWords.AllNotices(town.World, English), notice => notice.Key == Fuel);
    }

    // A hamlet must never read about the wood camp, the farm or the bakery of the town.
    [Fact]
    public void No_step_names_a_building_of_a_closed_stage()
    {
        foreach (var key in (string[])[Fuel, Food])
        {
            var town = new SmallTown(stage: 0);
            town.Building(BuildingType.Shelter, 30, 30);
            town.Building(BuildingType.Hut, 22, 38, 2);
            town.WaitUntil((2 * Calendar.TicksPerSeason) - (2 * Day));
            town.Couple(28, 35);
            town.WaitUntil((2 * Calendar.TicksPerSeason) - Day);
            var step = Look(town, key).Step!;
            Assert.True(StageRules.IsOpen(town.World, step.Build!.Value), $"{step.Build}");
        }
    }

    // All that a button can build, for each people and in each language.
    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_place_of_wood_and_food_has_its_words(string language)
    {
        var texts = Texts.Load(language);
        foreach (var people in Enum.GetValues<Civilization>().Select(PeopleKinds.Of))
        {
            foreach (var type in people.FoodChain.Append(Role.Wood).Append(Role.Hunt).SelectMany(people.All))
            {
                Assert.True(texts.Has($"step.{type}"), $"step.{type}");
                Assert.All(Enum.GetValues<PlaceLack>(), lack => Assert.DoesNotContain("growth.", new WeakPlace(lack, type, 0).Say(texts), StringComparison.Ordinal));
            }
        }
    }
}
