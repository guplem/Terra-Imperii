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

    private static string Read(ShelfRow row) => $"{row.Held} of {row.Room}, {row.Least} to {row.Most}{(row.IsOwn ? ", own" : "")}";

    [Fact]
    public void A_store_shows_each_good_with_the_numbers_of_the_city_or_of_the_player()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Stone, 12));
        Assert.Equal("12 of 80, 40 to 80", Read(Row(store, Good.Stone)));
        Assert.Equal("People bring what there is, up to the goal of 80. Below 40, people make or gather more of it.", Row(store, Good.Stone).Rule);
        Assert.Equal("0 of 80, 0 to 80", Read(Row(store, Good.Clothes)));
        Assert.False(Row(store, Good.Clothes).IsUsed);
        Assert.Equal(5, Row(store, Good.Stone).Step);

        _town.Order(new FixShelf(store.Id, Good.Stone, 20, 60));
        _town.Run(1);
        Assert.Equal("12 of 80, 20 to 60, own", Read(Row(store, Good.Stone)));
        Assert.Equal("People bring what there is, up to the goal of 60. Below 20, they also take it from other stores.", Row(store, Good.Stone).Rule);
    }

    [Fact]
    public void An_order_that_waits_already_moves_the_marks()
    {
        var (store, other) = (_town.Building(BuildingType.Store, 20, 20), _town.Building(BuildingType.Store, 40, 20));
        var fix = new FixShelf(store.Id, Good.Stone, 0, 0);
        Assert.Equal("0 of 80, 0 to 0, own", Read(Row(store, Good.Stone, fix)));
        Assert.Equal("It takes none of this.", Row(store, Good.Stone, fix).Rule);
        Assert.Equal("0 of 80, 20 to 80", Read(Row(other, Good.Stone, fix)));
        Assert.Equal("0 of 80, 0 to 0, own", Read(Row(other, Good.Stone, fix with { IsForAll = true })));
        Assert.Equal("0 of 80, 20 to 80", Read(Row(store, Good.Stone, fix, new FreeShelf(store.Id, Good.Stone))));
        Assert.Equal(2, ShelfRows.Alike(_town.World, store, Good.Stone));
    }

    [Fact]
    public void A_mark_moves_in_steps_and_the_other_one_gives_way()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        var row = Row(store, Good.Stone);
        Assert.Equal("0 of 80, 30 to 30", Read(ShelfRows.Move(row, true, 0.37f)));
        Assert.Equal("0 of 80, 60 to 60", Read(ShelfRows.Move(ShelfRows.Move(row, true, 0.37f), false, 0.75f)));
        Assert.Equal(new FixShelf(store.Id, Good.Stone, 10, ShelfRules.AsMuchAsFits), ShelfRows.Fix(store, ShelfRows.Move(row, false, 0.12f)));
        Assert.Equal(new FixShelf(store.Id, Good.Stone, 30, 30, true), ShelfRows.Fix(store, ShelfRows.Move(row, true, 0.37f), true));
    }

    [Fact]
    public void A_workshop_shows_what_it_needs_and_makes_and_a_home_keeps_its_numbers_for_itself()
    {
        var bakery = _town.Building(BuildingType.Bakery, 20, 20, 0, (Good.Water, 2));
        Assert.Equal(["Flour", "Water", "Wood", "makes Bread"], ShelfRows.Of(_town.World, English, [], bakery).Select(row => $"{(row.IsMade ? "makes " : "")}{row.Good}").Order().ToArray().OrderBy(text => text.StartsWith("makes", StringComparison.Ordinal)));
        var bread = Row(bakery, Good.Bread);
        Assert.Equal((false, 8, "The work stops at 36."), (bread.HasLeast, bread.Step, bread.Rule));
        Assert.True(Row(bakery, Good.Flour).IsMissing);
        Assert.Equal("0 of 4, 1 to 4", Read(ShelfRows.Move(Row(bakery, Good.Flour), false, 0)));
        Assert.False(Row(_town.Building(BuildingType.Quarry, 40, 40), Good.StonePick).CanChoose);
        Assert.Empty(ShelfRows.Of(_town.World, English, [], _town.Building(BuildingType.Hut, 30, 40)));
        Assert.Empty(ShelfRows.Of(_town.World, English, [], _town.Site(BuildingType.Store, 50, 50)));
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
