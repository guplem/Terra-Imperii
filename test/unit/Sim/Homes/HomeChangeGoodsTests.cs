using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Sim.Tests.Homes;

// The new house gets its goods by the same rules as each other site, and in the place of its order.
public sealed class HomeChangeGoodsTests
{
    private const int Day = Calendar.TicksPerDay;

    private readonly SmallTown _town = new(120);

    private World World => _town.World;

    private void Settle(params (Good, int)[] goods)
    {
        _town.Building(BuildingType.Store, 30, 50, 0, goods);
        _town.Building(BuildingType.Store, 46, 50, 0, (Good.Bread, 80));
        _town.Building(BuildingType.DugWell, 60, 40, 0, (Good.Water, 8));
        _town.Know(BuildingType.BrickHouse);
        for (var i = 0; i < 6; i++)
        {
            _town.Settler(24 + i, 40);
        }
    }

    private void Change(Entity hut, BuildingType into)
    {
        _town.Order(new Replace(hut.Id, into));
        _town.Run(1);
        Assert.Empty(World.All<RefusedOrder>());
    }

    private bool IsReady(BuildingType type) => World.All<Building>().Any(item => item.Component.Type == type && Storage.IsReady(World, item.Entity));

    // The builders of a new house cut the grass around it, so its straw is no reason to wait.
    [Theory]
    [InlineData(8, ChangeWait.None)]
    [InlineData(1, ChangeWait.Goods)]
    [InlineData(0, ChangeWait.Goods)]
    public void A_home_does_not_wait_for_straw_that_its_builders_can_gather(int grass, ChangeWait wait)
    {
        var hut = _town.Building(BuildingType.Hut, 12, 20);
        Settle((Good.Wood, 60), (Good.Stone, 40));
        for (var i = 0; i < grass; i++)
        {
            _town.Wild(WildType.HighGrass, 24 + i, 24);
        }
        Change(hut, BuildingType.TimberHouse);
        Assert.Equal(wait, HomeChange.WaitOf(World, hut));
        if (wait == ChangeWait.None)
        {
            _town.Until(() => IsReady(BuildingType.TimberHouse), 2 * Day);
        }
    }

    // The family is out of its hut. So nobody takes its bricks for a house that the player ordered later.
    [Theory]
    [InlineData(5)]
    [InlineData(200)]
    public void A_newer_site_does_not_take_the_bricks_of_a_house_that_comes(int later)
    {
        var hut = _town.Building(BuildingType.Hut, 12, 20);
        Settle((Good.Wood, 80), (Good.Stone, 40), (Good.Bricks, 16));
        Change(hut, BuildingType.BrickHouse);
        Assert.True(World.Has<Demolition>(hut));
        _town.Run(later);
        var newer = _town.Site(BuildingType.BrickHouse, 30, 20);
        _town.Order(new AssignJob(_town.Person(32, 40).Id, newer.Id));
        _town.Until(
            () =>
            {
                Assert.Equal(0, _town.Stored(newer, Good.Bricks));
                return IsReady(BuildingType.BrickHouse);
            },
            2 * Day);
        Assert.True(World.Has<Site>(newer));
    }

    // The hut waits for the last bricks, and meanwhile the player orders another house. The first order gets the bricks first.
    [Fact]
    public void A_house_that_waited_keeps_its_place_before_newer_sites()
    {
        var hut = _town.Building(BuildingType.Hut, 12, 20);
        Settle((Good.Wood, 80), (Good.Stone, 40), (Good.Bricks, 15));
        Change(hut, BuildingType.BrickHouse);
        var change = World.Get<HomeChange>(hut);
        _town.Run(300);
        _town.Building(BuildingType.Store, 62, 50, 0, (Good.Bricks, 1));
        _town.Until(() => World.Has<Demolition>(hut), 200);
        Assert.Equal(change.Since, World.Get<Demolition>(hut).Since);
        var newer = _town.Site(BuildingType.BrickHouse, 30, 20);
        _town.Until(() => !World.Has<Building>(hut), Day);
        var house = World.All<Site>().Single(item => item.Entity != newer).Entity;
        Assert.True(SiteOrder.IsBefore(World, house, newer));
        Assert.False(SiteOrder.IsBefore(World, newer, house));
    }

    [Fact]
    public void Goods_across_the_water_do_not_let_a_home_change()
    {
        var town = new SmallTown(120, (c, _) => c is 60 or 61 ? Ground.Sea : Ground.Grass);
        var hut = town.Building(BuildingType.Hut, 12, 20);
        town.Building(BuildingType.Store, 30, 50, 0, (Good.Wood, 40), (Good.Stone, 40));
        town.Building(BuildingType.Store, 80, 50, 0, (Good.Bricks, 40));
        town.Know(BuildingType.BrickHouse);
        town.Person(20, 40);
        town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        town.Run(1);
        Assert.Equal((ChangeWait.Goods, 16), (HomeChange.WaitOf(town.World, hut), HomeChange.LacksOf(town.World, hut)[Good.Bricks]));
        town.Building(BuildingType.Store, 46, 50, 0, (Good.Bricks, 16));
        town.Until(() => town.World.Has<Demolition>(hut), 200);
    }

    // The store across the water has the only straw. Nobody can fetch it, so the builders cut the grass here.
    [Fact]
    public void Straw_across_the_water_does_not_stop_the_builders_from_cutting_grass()
    {
        var town = new SmallTown(120, (c, _) => c is 60 or 61 ? Ground.Sea : Ground.Grass);
        town.Building(BuildingType.Store, 80, 50, 0, (Good.Straw, 1));
        var site = town.Site(BuildingType.TimberHouse, 12, 20);
        for (var i = 0; i < 8; i++)
        {
            town.Wild(WildType.HighGrass, 24 + i, 24);
        }
        town.Person(20, 30);
        town.Until(() => town.Stored(site, Good.Straw) == 6, Day);
    }
}
