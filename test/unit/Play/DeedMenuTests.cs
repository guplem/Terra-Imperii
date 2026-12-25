using Terra.Play.Orders;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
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
}
