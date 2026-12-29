using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

public sealed class DeedMenuTests
{
    private readonly SmallTown _town = new();
    private readonly int _me;
    private readonly DeedMenu _menu;

    public DeedMenuTests()
    {
        _me = _town.Person(20, 20).Id;
        _menu = new(Texts.Load("en"), new(_town.World));
    }

    private bool Open(Entity target) => _menu.Open([_me], target.Id, _town.World.Get<Position>(target));

    private Chosen? Choose(string key) => _menu.Choose(_menu.Rows.ToList().FindIndex(row => row.Key == key));

    [Fact]
    public void Two_loaves_go_home_with_three_choices()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9), (Good.Wood, 4));
        var hut = _town.Building(BuildingType.Hut, 12, 20);
        _town.World.Set(hut, new Household(3, false, 0, false, false));
        _town.World.Set(new(_me), new Resident(hut.Id));
        Assert.True(Open(store));
        Assert.Null(Choose("take"));
        Assert.Equal(["Wood", "Bread"], _menu.Rows.Select(row => row.Title));
        Assert.Null(Choose("Bread"));
        Assert.Contains("2 loaves", _menu.Rows.Select(row => row.Title));
        Assert.Null(Choose("2"));
        Assert.Equal("Bring 2 loaves home", _menu.Rows[0].Title);
        var chosen = Choose("home")!;
        Assert.Equal(new Send(_me, new(Sim.Work.ErrandKind.Haul, hut.Id, store.Id, Good.Bread, 2)), Assert.Single(chosen.Response!.Orders));
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Another_place_gives_the_wish_and_back_goes_one_step()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9));
        Open(store);
        Choose("take");
        Choose("Bread");
        Choose("1");
        Assert.True(_menu.Rows[0].IsOff);
        _menu.Back();
        _menu.Back();
        Assert.Equal("Bread", _menu.Rows.Single().Key);
        _menu.Back();
        Assert.Equal("first", _menu.Rows[0].Key);
        Choose("take");
        Choose("Bread");
        Choose("1");
        Assert.Equal(new Portion(store.Id, Good.Bread, 1), Choose("place")!.Portion);
        Open(store);
        _menu.Back();
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void A_row_that_is_no_longer_possible_turns_grey_in_its_place()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9));
        Open(store);
        var at = _menu.Rows.ToList().FindIndex(row => row.Key == "take");
        _town.World.Set(store, new Stock(Amounts.Empty));
        _menu.Refresh();
        Assert.Equal(("take", true, "Not possible any more"), (_menu.Rows[at].Key, _menu.Rows[at].IsOff, _menu.Rows[at].Result));
        Assert.Null(_menu.Choose(at));
        Assert.True(_menu.IsOpen);
        Assert.Null(_menu.Choose(-1));
    }

    [Fact]
    public void The_second_row_of_a_workplace_is_one_day()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        Open(mill);
        Assert.Equal(("Mill: work here, pinned", true), (_menu.Rows[0].Title, _menu.Rows[0].HasPin));
        Assert.Equal(("day", "Mill: work here for a day", "Stays for a day. Then chooses again", false), (_menu.Rows[1].Key, _menu.Rows[1].Title, _menu.Rows[1].Result, _menu.Rows[1].HasPin));
        _town.Order(Assert.Single(Choose("day")!.Response!.Orders));
        _town.Run(1);
        Assert.NotEqual(0, _town.World.Get<Sim.Work.Job>(new(_me)).Until);
    }

    [Fact]
    public void A_site_offers_help_for_a_day()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        Open(site);
        Assert.Equal(("Build: Hut", true), (_menu.Rows[0].Title, _menu.Rows[0].HasPin));
        Assert.Equal(("Help for a day: Hut", false), (Row("day").Title, Row("day").HasPin));
        Assert.StartsWith("Stays for a day. Then chooses again", Row("day").Result, StringComparison.Ordinal);
    }

    [Fact]
    public void Many_goods_turn_their_pages_and_one_action_needs_no_list()
    {
        Assert.False(_menu.Open([_me], 0, SmallTown.At(30, 30)));
        Assert.False(_menu.IsOpen);
        Open(_town.Building(BuildingType.Store, 30, 30, 0, [.. GoodKinds.All.Where(good => GoodKinds.Of(good).Stored).Select(good => (good, 5))]));
        Choose("take");
        var first = _menu.Rows.Select(row => row.Key).ToArray();
        Assert.Equal(SmartClick.MostChoices, first.Length);
        Choose("more");
        Assert.Empty(_menu.Rows.Select(row => row.Key).Where(key => key != "more").Intersect(first));
    }

    private MenuRow Row(string key) => _menu.Rows.Single(row => row.Key == key);

    [Fact]
    public void The_first_row_never_turns_into_another_action()
    {
        _town.Building(BuildingType.Store, 30, 30);
        var pile = Piles.Drop(_town.World, SmallTown.At(24, 24), Good.Wood, 5);
        Open(pile);
        Assert.StartsWith("Bring 2 logs", Row("first").Title, StringComparison.Ordinal);
        _town.World.Destroy(pile);
        Assert.Null(Choose("first"));
        Assert.True(_menu.IsOpen);
        Assert.StartsWith("Bring 2 logs", Row("first").Title, StringComparison.Ordinal);
        Assert.Equal((true, "Not possible any more"), (Row("first").IsOff, Row("first").Result));
        Assert.False(Row("wait").IsOff);
    }

    [Fact]
    public void A_walk_stays_a_walk_when_the_hands_fill_up()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9));
        Open(store);
        Assert.Equal("Go to the store", Row("wait").Title);

        // The grey row becomes possible in the moment of the click. The player did not read that.
        _town.World.Set(new(_me), new Hands(Good.Wood, 1, Good.None));
        Assert.Null(Choose("put"));
        Assert.Equal(("Go to the store", false), (Row("wait").Title, Row("wait").IsOff));
        Assert.False(Row("put").IsOff);
        Assert.Equal("order.carry", Choose("put")!.Response!.Text);
    }

    [Fact]
    public void An_amount_and_a_good_stay_possible_when_the_store_gets_more()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 4));
        Open(store);
        Choose("take");
        _town.World.Set(store, new Stock(Amounts.Of([.. GoodKinds.All.Where(good => GoodKinds.Of(good).Stored).Select(good => (good, 30))])));
        _menu.Refresh();
        Assert.False(Row("Bread").IsOff);
        _town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 4))));
        Choose("Bread");
        _town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 30))));
        _menu.Refresh();
        Assert.False(Row("4").IsOff);
        _town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 3))));
        _menu.Refresh();
        Assert.True(Row("4").IsOff);
        Assert.False(Row("2").IsOff);
    }

    [Fact]
    public void The_list_closes_when_the_player_selects_other_people()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 4));
        _menu.Open([_me], store.Id, SmallTown.At(30, 30), 7);
        _menu.Follow(7);
        Assert.True(_menu.IsOpen);
        _menu.Follow(8);
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void Without_goods_there_are_no_more_goods()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, [.. GoodKinds.All.Where(good => GoodKinds.Of(good).Stored).Select(good => (good, 5))]);
        Open(store);
        Choose("take");
        _town.World.Set(store, new Stock(Amounts.Empty));
        Assert.Null(Choose("more"));
        Assert.True(Row("more").IsOff);
        Assert.Equal(SmartClick.MostChoices, _menu.Rows.Count);
    }

    [Fact]
    public void Who_leaves_the_city_while_the_list_is_open_takes_no_order()
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9));
        Open(store);
        _town.World.Set(new(_me), new Leaving(SmallTown.At(0, 28), 0));
        _menu.Refresh();
        Assert.All(_menu.Rows, row => Assert.True(row.IsOff));
        Assert.False(Open(store));
    }

    [Theory]
    [InlineData("take")]
    [InlineData("take", "Bread")]
    [InlineData("take", "Bread", "1")]
    public void An_open_list_always_has_a_row_on_each_page(params string[] steps)
    {
        var store = _town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9), (Good.Wood, 9));
        Open(store);
        Assert.All(steps, step => Assert.Null(Choose(step)));

        // Who begins to leave the city can choose nothing any more.
        _town.World.Set(new(_me), new Leaving(SmallTown.At(0, 28), 0));
        _menu.Refresh();
        Assert.All(_menu.Rows, row => Assert.True(row.IsOff));
        Assert.Null(_menu.Choose(0));
        Assert.NotEmpty(_menu.Rows);
        _town.World.Remove<Leaving>(new(_me));

        // The way back leads past the pages that are empty now.
        _town.World.Set(store, new Stock(Amounts.Empty));
        _menu.Refresh();
        Assert.All(_menu.Rows, row => Assert.True(row.IsOff));
        _menu.Back();
        Assert.True(_menu.IsOpen);
        Assert.Equal("first", _menu.Rows[0].Key);
        _menu.Back();
        Assert.False(_menu.IsOpen);
    }
}
