using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Goods;

// The bars of a store and of a workshop, and what the player reads about them.
public sealed class ShelfRowTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private ShelfRow Row(Entity place, Good good, params Order[] waiting) => ShelfRows.Of(_town.World, English, waiting, place).Single(row => row.Good == good);

    private static string Read(ShelfRow row) => $"{row.Held}/{row.Goal} of {row.Room}{(row.IsOwn ? ", own" : "")}";

    [Fact]
    public void A_store_shows_each_good_with_the_goal_of_the_city_or_of_the_player()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Stone, 12));
        Assert.Equal("12/40 of 80", Read(Row(store, Good.Stone)));
        Assert.Equal(("12/40", "Here: 12"), (Row(store, Good.Stone).Count, Row(store, Good.Stone).State));
        Assert.Equal("People make or gather more until 40 are here. More also fits, up to 80.", Row(store, Good.Stone).Rule);
        Assert.False(Row(store, Good.Clothes).IsUsed);
        Assert.Equal(5, Row(store, Good.Stone).Step);

        _town.Order(new FixShelf(store.Id, Good.Stone, 20, 80));
        _town.Run(1);
        Assert.Equal("12/20 of 80, own", Read(Row(store, Good.Stone)));
        Assert.Equal("People bring this until 20 are here, also from other stores. More also fits, up to 80.", Row(store, Good.Stone).Rule);
    }

    [Fact]
    public void A_good_with_no_goal_only_says_how_much_is_here()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Clothes, 12));
        var row = Row(store, Good.Clothes);
        Assert.Equal((0, "12", new Terra.Play.Panels.MeterState(12, 80)), (row.Goal, row.Count, row.Meter with { Words = null }));
        Assert.Equal(("none", "Keep none"), (Row(store, Good.Stone, new FixShelf(store.Id, Good.Stone, 0, 0)).Count, Row(store, Good.Stone, new FixShelf(store.Id, Good.Stone, 0, 0)).State));
    }

    [Fact]
    public void An_order_that_waits_already_moves_the_goal()
    {
        var (store, other) = (_town.Building(BuildingType.Store, 20, 20), _town.Building(BuildingType.Store, 40, 20));
        var fix = new FixShelf(store.Id, Good.Stone, 30, 80);
        Assert.Equal("0/30 of 80, own", Read(Row(store, Good.Stone, fix)));
        Assert.Equal("0/20 of 80", Read(Row(other, Good.Stone, fix)));
        Assert.Equal("0/30 of 80, own", Read(Row(other, Good.Stone, fix with { IsForAll = true })));
        Assert.Equal("0/20 of 80", Read(Row(store, Good.Stone, fix, new FreeShelf(store.Id, Good.Stone))));
        Assert.Equal(2, ShelfRows.Alike(_town.World, store, Good.Stone));
    }

    [Fact]
    public void A_goal_moves_in_steps_and_stays_in_its_room()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        var row = Row(store, Good.Stone);
        Assert.Equal((45, 7), (ShelfRows.Move(row, 47).Goal, ShelfRows.Move(row, 7).Goal));
        Assert.Equal((0, 80), (ShelfRows.Move(row, -5).Goal, ShelfRows.Move(row, 99).Goal));
        Assert.Equal(new FixShelf(store.Id, Good.Stone, 45, ShelfRules.AsMuchAsFits), ShelfRows.Fix(_town.World, store, ShelfRows.Move(row, 45)));
        Assert.Equal(new FixShelf(store.Id, Good.Stone, 0, 0, true), ShelfRows.Fix(_town.World, store, ShelfRows.Move(row, 0), true));
    }

    // "Automatic" with no goal means that the good still comes in, so nothing may turn it into "none" by chance.
    [Fact]
    public void Only_a_press_on_less_turns_no_goal_into_none()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Clothes, 12));
        var row = Row(store, Good.Clothes);
        Assert.False(ShelfRows.CanTurn(row));
        Assert.True(ShelfRows.CanTurn(Row(store, Good.Stone)));
        Assert.Equal(new FixShelf(store.Id, Good.Clothes, 0, 0), ShelfRows.Fix(_town.World, store, ShelfRows.Next(row, -1)!));
        Assert.Null(ShelfRows.Next(row with { IsOwn = true, IsNone = true }, -1));
        int[] starts = [15, 10, 3, 1];
        int[] steps = [.. starts.Select(goal => ShelfRows.Next(row with { Goal = goal }, -1)!.Goal)];
        Assert.Equal([10, 9, 2, 0], steps);
        Assert.Equal((10, 15), (ShelfRows.Next(row with { Goal = 9 }, 1)!.Goal, ShelfRows.Next(row with { Goal = 10 }, 1)!.Goal));
    }

    [Fact]
    public void A_workshop_shows_what_it_needs_and_makes_and_a_home_keeps_its_numbers_for_itself()
    {
        var bakery = _town.Building(BuildingType.Bakery, 20, 20, 0, (Good.Water, 2));
        Assert.Equal(["Flour", "Water", "Wood", "makes Bread"], ShelfRows.Of(_town.World, English, [], bakery).Select(row => $"{(row.IsMade ? "makes " : "")}{row.Good}").Order().ToArray().OrderBy(text => text.StartsWith("makes", StringComparison.Ordinal)));
        var bread = Row(bakery, Good.Bread);
        Assert.Equal(("0/36 of 36", 8, "The work goes on until 36 are ready."), (Read(bread), bread.Step, bread.Rule));
        Assert.True(Row(bakery, Good.Flour).IsMissing);
        Assert.Equal("0/1 of 4", Read(ShelfRows.Move(Row(bakery, Good.Flour), 0)));
        Assert.Equal(new FixShelf(bakery.Id, Good.Flour, 3, 3), ShelfRows.Fix(_town.World, bakery, ShelfRows.Move(Row(bakery, Good.Flour), 3)));
        Assert.Equal(new FixShelf(bakery.Id, Good.Bread, 0, 16), ShelfRows.Fix(_town.World, bakery, ShelfRows.Move(bread, 16)));
        Assert.False(Row(_town.Building(BuildingType.Quarry, 40, 40), Good.StonePick).CanChoose);
        Assert.Empty(ShelfRows.Of(_town.World, English, [], _town.Building(BuildingType.Hut, 30, 40)));
        Assert.Empty(ShelfRows.Of(_town.World, English, [], _town.Site(BuildingType.Store, 50, 50)));
    }

    [Fact]
    public void A_bench_shows_each_tool_and_counts_the_ones_that_are_ready_in_the_city()
    {
        var bench = _town.Building(BuildingType.ToolBench, 20, 20);
        _town.Building(BuildingType.Store, 40, 20, 0, (Good.StoneAxe, 1), (Good.Stone, 20), (Good.Wood, 20));
        var axe = Row(bench, Good.StoneAxe, new FixShelf(bench.Id, Good.StoneAxe, 0, 3));
        Assert.Equal((true, "1/3", "In all: 1"), (axe.IsMade, axe.Count, axe.State));
        Assert.Equal(("none", "No goal"), (Row(bench, Good.StonePick).Count, Row(bench, Good.StonePick).State));
        Assert.Equal("Make none", Row(bench, Good.StonePick, new FixShelf(bench.Id, Good.StonePick, 0, 0)).State);
    }

    [Fact]
    public void A_training_ground_shows_the_arms_of_others_only_while_they_lie_there()
    {
        var ground = _town.Building(BuildingType.TrainingGround, 8, 40, 0, (Good.Spear, 4));
        bool Shows() => ShelfRows.Of(_town.World, English, [], ground).Any(row => row.Good == Good.HardenedSpear);
        Assert.False(Shows());
        Storage.Change(_town.World, ground, Good.HardenedSpear, 1);
        Assert.Equal((0, "1"), (Row(ground, Good.HardenedSpear).Goal, Row(ground, Good.HardenedSpear).Count));
    }

    [Fact]
    public void What_nobody_can_bring_or_make_is_a_trouble_and_what_is_on_the_way_is_none()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        Assert.Equal((false, "Here: 0"), (Row(store, Good.Stone).IsMissing, Row(store, Good.Stone).State));
        var metal = Row(store, Good.Metal, new FixShelf(store.Id, Good.Metal, 5, 1_000));
        Assert.Equal((true, "None to spare"), (metal.IsMissing, metal.State));

        var other = _town.Building(BuildingType.Store, 40, 20, 0, (Good.Stone, 30));
        _town.World.Set(_town.Person(24, 24), new Errand(ErrandKind.Haul, store.Id, other.Id, Good.Stone, 2));
        var row = Row(store, Good.Stone);
        Assert.Equal((false, 2, "Here: 0, on the way: 2"), (row.IsMissing, row.Coming, row.State));

        var ground = _town.Building(BuildingType.TrainingGround, 8, 40);
        Assert.Equal((true, "You have no wool to spare"), (Row(ground, Good.Sling).IsMissing, Row(ground, Good.Sling).State));
    }

    [Fact]
    public void The_camp_and_the_carrier_name_the_number_of_the_player()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 30));
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40);
        _town.Order(new FixShelf(store.Id, Good.Wood, 30, 30));
        _town.Run(1);
        Assert.Equal("The stores have as much wood as you want", BuildingWords.State(_town.World, English, camp.Id));

        var other = _town.Building(BuildingType.Store, 20, 40);
        var person = _town.Person(24, 24);
        _town.Order(new FixShelf(other.Id, Good.Wood, 10, 80));
        _town.Run(1);
        _town.World.Set(person, new Errand(ErrandKind.Haul, other.Id, store.Id, Good.Wood, 2));
        Assert.Equal("You want at least 10 logs in this store. It has 0", PersonWhy.Of(_town.World, English, person.Id));
    }

    [Fact]
    public void Who_brings_goods_to_the_own_place_reads_that_the_own_work_needs_them()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 30));
        var mill = _town.Building(BuildingType.Mill, 40, 40);
        var person = _town.Person(24, 24);
        _town.World.Set(person, new Errand(ErrandKind.Haul, mill.Id, store.Id, Good.Grain, 3));
        Assert.Equal("The work there needs grain", PersonWhy.Of(_town.World, English, person.Id));
        _town.World.Set(person, new Job(mill.Id, true));
        Assert.Equal("Needs grain for the own work", PersonWhy.Of(_town.World, English, person.Id));
    }

    [Fact]
    public void The_panel_says_that_the_homes_still_get_their_wood()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        _town.World.Set(_town.Building(BuildingType.Hut, 30, 30), new Terra.Sim.Homes.Household(3, false, 10, false, false));
        _town.World.Set(store, Shelves.None.With(Good.Wood, 20, 20));
        Assert.Equal("", Row(store, Good.Wood).Note);
        _town.World.Set(store, Shelves.None.With(Good.Wood, 0, 0));
        Assert.Equal("The homes still get their wood for the winter.", Row(store, Good.Wood).Note);
    }
}
