using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Xunit;

namespace Terra.Sim.Tests.Money;

// No way in a circle gives coins. Each test is one circle.
public sealed class PayLoopTests
{
    private const int Load = 7 * CoinRules.Hundred;

    private readonly PayTown _town = new();
    private readonly Entity _carrier;
    private readonly Entity _store;
    private readonly Entity _other;

    public PayLoopTests()
    {
        _carrier = _town.Town.Puppet(30, 30);
        _store = _town.Town.Building(BuildingType.Store, 30, 34, goods: [(Good.Wood, 10)]);
        _other = _town.Town.Building(BuildingType.Store, 40, 34);
    }

    [Fact]
    public void A_new_load_pays_one_time_in_a_store()
    {
        var logs = _town.Logs(30, 28, 4);
        Assert.Equal(Load, _town.Carry(_carrier, logs, _store, Good.Wood, 2));
        Assert.Equal(Load / 2, _town.Carry(_carrier, logs, _store, Good.Wood, 1));
    }

    [Fact]
    public void A_load_that_returns_to_its_place_pays_nothing()
    {
        Assert.Equal(0, _town.Carry(_carrier, _store, _store, Good.Wood, 2));

        // It is the same with a stop on the ground.
        Assert.Equal(0, _town.Carry(_carrier, _store, null, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, _town.Pile(Good.Wood), _store, Good.Wood, 2));
    }

    [Fact]
    public void A_load_between_stores_pays_only_the_first_way()
    {
        var third = _town.Town.Building(BuildingType.Store, 50, 34);
        Assert.Equal(Load, _town.Carry(_carrier, _store, _other, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, _other, _store, Good.Wood, 2));
        var all = 0L;
        for (var i = 0; i < 10; i++)
        {
            all += _town.Carry(_carrier, _store, _other, Good.Wood, 2) + _town.Carry(_carrier, _other, third, Good.Wood, 2) + _town.Carry(_carrier, third, _store, Good.Wood, 2);
        }

        // Each of the ten logs can go to another store for coins one time, and never more.
        Assert.InRange(all, 0, 4 * Load);
    }

    [Fact]
    public void The_food_of_a_home_pays_nothing_in_a_store()
    {
        var home = _town.Town.Building(BuildingType.Hut, 20, 34, goods: [(Good.Bread, 6)]);
        _town.World.Set(home, new Household(2, false, 0, false, false));
        Assert.Equal(0, _town.Carry(_carrier, home, _store, Good.Bread, 6));
        Assert.Equal(0, _town.Carry(_carrier, _store, _other, Good.Bread, 6));
    }

    [Fact]
    public void The_logs_of_a_camp_pay_one_time_there_and_one_time_in_a_store()
    {
        var camp = _town.Town.Building(BuildingType.WoodCamp, 20, 20);
        Assert.Equal(7 * CoinRules.Hundred, _town.Carry(_carrier, _town.Logs(30, 28, 2), camp, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, camp, null, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, _town.Pile(Good.Wood), camp, Good.Wood, 2));
        Assert.Equal(Load, _town.Carry(_carrier, camp, _other, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, _other, camp, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, camp, _other, Good.Wood, 2));
    }

    // The player can pay for the materials of a workshop too.
    [Fact]
    public void The_materials_of_a_workshop_pay_one_time()
    {
        var mill = _town.Town.Building(BuildingType.Mill, 20, 20);
        _town.World.Set(_store, new Stock(Amounts.Of((Good.Grain, 6))));
        Assert.Equal(0, _town.Carry(_carrier, _store, mill, Good.Grain, 3));
        Assert.Equal(Refusal.None, PayRules.ChooseOwn(_town.World, 0, mill, new(PayWay.Thing, 7, 9)));
        Assert.Equal(900, _town.Carry(_carrier, _store, mill, Good.Grain, 1) * 3);
        _town.World.Set(mill, new Demolition(0, null));
        Assert.Equal(0, _town.Carry(_carrier, mill, _store, Good.Grain, 3));
    }

    // The family fetched it, so the goods of the basket pay nothing, at the door and on the way back.
    [Fact]
    public void To_shop_for_the_own_home_pays_nothing()
    {
        _town.World.Set(_store, new Stock(Amounts.Of((Good.Berries, 2))));
        var home = _town.Town.Building(BuildingType.Hut, 20, 34);
        var camp = _town.Town.Building(BuildingType.GatherersCamp, 50, 20);
        _town.World.Set(home, new Household(2, false, 0, false, false));
        var keeper = _town.Town.Person(30, 31);
        _town.World.Set(keeper, new Resident(home.Id));
        _town.World.Set(keeper, new Terra.Sim.Work.Job(camp.Id, true));
        _town.World.Set(keeper, new Terra.Sim.Work.Errand(Terra.Sim.Work.ErrandKind.Fetch, home.Id, _store.Id, Good.Berries, 2) { List = Amounts.Of((Good.Berries, 2)) });
        _town.Town.Do(keeper, Terra.Sim.Actions.Act.WalkTo(_store));
        _town.Town.Do(keeper, Terra.Sim.Actions.Act.Take(_store, Good.Berries, 2));
        _town.Town.Do(keeper, Terra.Sim.Actions.Act.Drop(Good.Berries, 1));
        _town.Town.Do(keeper, Terra.Sim.Actions.Act.WalkTo(home));
        _town.Town.Do(keeper, Terra.Sim.Actions.Act.Put(home, Good.Berries, 1));
        Assert.Equal(0, _town.Earned(keeper));
        Assert.Equal(0, _town.Carry(_carrier, _town.Pile(Good.Berries), _store, Good.Berries, 1));
    }

    [Fact]
    public void The_goods_of_a_site_that_the_player_takes_away_pay_nothing_again()
    {
        var site = _town.Town.Site(BuildingType.Hut, 20, 20);
        Assert.Equal(500, _town.Carry(_carrier, _store, site, Good.Wood, 2));
        Assert.Equal(Refusal.None, Construction.Cancel(_town.World, site));
        Assert.Equal(0, _town.Carry(_carrier, _town.Pile(Good.Wood), _store, Good.Wood, 2));
    }

    // To empty a store is work, and it pays as a way between two stores: one time.
    [Fact]
    public void The_goods_of_a_store_that_comes_down_pay_one_time()
    {
        _town.World.Set(_store, new Demolition(0, null));
        Assert.Equal(Load, _town.Carry(_carrier, _store, _other, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, _other, null, Good.Wood, 2));
        Assert.Equal(0, _town.Carry(_carrier, _town.Pile(Good.Wood), _other, Good.Wood, 2));
    }

    [Fact]
    public void An_old_load_that_somebody_ate_does_not_lower_the_next_pay()
    {
        _town.Town.Do(_carrier, Terra.Sim.Actions.Act.WalkTo(_store));
        _town.Town.Do(_carrier, Terra.Sim.Actions.Act.Take(_store, Good.Wood, 2));
        _town.World.Set(_carrier, Citizens.Hands.Empty);
        Assert.Equal(Load, _town.Carry(_carrier, _town.Logs(30, 28, 2), _store, Good.Wood, 2));
    }
}
