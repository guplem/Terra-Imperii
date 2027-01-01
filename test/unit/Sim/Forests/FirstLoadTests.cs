using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Terra.Sim.Tests.Living;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Forests;

public sealed class FirstLoadTests
{
    private const int Long = 4_000;

    private readonly SmallTown _town = new();

    private void Cut(Entity person, Entity tree)
    {
        _town.Order(new Send(person.Id, FirstLoad.Cut(tree.Id)));
        _town.Until(() => _town.World.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Haul, Long);
        _town.Until(() => _town.World.Get<Hands>(person).Holds(Good.Wood) > 0, Long);
        _town.Until(() => _town.World.Get<Hands>(person).Holds(Good.Wood) == 0, Long);
    }

    [Fact]
    public void Who_cuts_a_tree_by_order_brings_two_logs_to_the_nearest_store_or_site()
    {
        var far = _town.Building(BuildingType.Store, 5, 5);
        var near = _town.Building(BuildingType.Store, 30, 24);
        Cut(_town.Person(20, 20), _town.Tree(24, 20));
        Assert.Equal((0, 2), (_town.Stored(far, Good.Wood), _town.Stored(near, Good.Wood)));
        var site = _town.Site(BuildingType.Hut, 40, 40);
        Cut(_town.Person(40, 34), _town.Tree(40, 36));
        Assert.True(_town.Stored(site, Good.Wood) >= 2);
    }

    [Fact]
    public void Everybody_else_leaves_these_logs_alone()
    {
        var store = _town.Building(BuildingType.Store, 30, 24);
        for (var i = 0; i < 4; i++)
        {
            _town.Person(26 + i, 21);
        }
        var me = _town.Person(20, 20);
        Cut(me, _town.Tree(24, 20));
        Assert.True(_town.Stored(store, Good.Wood) >= 2);
    }

    [Fact]
    public void A_home_that_lacks_wood_gets_the_logs_before_the_store_and_a_warm_one_does_not()
    {
        var store = _town.Building(BuildingType.Store, 30, 24);
        var hut = _town.Building(BuildingType.Hut, 10, 24);
        _town.WaitUntil(2 * Calendar.TicksPerSeason);
        var me = _town.Settler(20, 20);
        _town.Run(1);
        Assert.Equal(hut.Id, _town.HomeOf(me));
        _town.World.Set(hut, new Stock(Amounts.Empty));
        _town.World.Set(me, Hands.Empty);
        var rule = new FirstLoad(_town.World, new());
        Assert.Equal(new Errand(ErrandKind.Haul, hut.Id, 7, Good.Wood, 2), rule.Of(me, new(7), new(24, 20), 4));
        _town.World.Set(hut, new Stock(Amounts.Of((Good.Wood, Pantryful))));
        Assert.Equal(store.Id, new FirstLoad(_town.World, new()).Of(me, new(7), new(24, 20), 4)!.To);
    }

    [Fact]
    public void Two_people_never_fill_the_same_room_and_with_no_place_the_logs_stay()
    {
        var site = _town.Site(BuildingType.WoodCamp, 30, 30);
        var cost = _town.World.Get<Building>(site).Kind.Cost[Good.Wood];
        _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, cost - 1))));
        var (one, two) = (_town.Person(20, 20), _town.Person(21, 20));

        // Nobody brings a log to the site of others.
        Assert.Null(new FirstLoad(_town.World, new()).Of(one, new(7), new(24, 20), 4));
        _town.World.Set(one, new Job(site.Id, true));
        _town.World.Set(two, new Job(site.Id, true));
        var rule = new FirstLoad(_town.World, new());
        Assert.Equal(1, rule.Of(one, new(7), new(24, 20), 4)!.Amount);
        Assert.Null(rule.Of(two, new(7), new(24, 20), 4));
        _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, cost))));
        var tree = _town.Tree(24, 20);
        _town.Order(new Send(one.Id, FirstLoad.Cut(tree.Id)));
        _town.Until(() => !_town.World.Has<Tree>(tree), Long);
        _town.Run(Falling.Ticks + 5);
        Assert.Equal(4, Assert.Single(_town.World.All<Pile>()).Component.Amount);
    }

    private const int Pantryful = Terra.Sim.Homes.Pantry.WinterLogs;

    [Fact]
    public void The_first_load_is_still_the_order_of_the_player()
    {
        _town.Building(BuildingType.Store, 30, 24);
        var me = _town.Person(20, 20);
        _town.Order(new Send(me.Id, FirstLoad.Cut(_town.Tree(24, 20).Id)));
        _town.Until(() => _town.World.TryGet<Errand>(me, out var errand) && errand.Kind == ErrandKind.Haul, Long);
        Assert.True(Sent.Is(_town.World, me));
    }
}
