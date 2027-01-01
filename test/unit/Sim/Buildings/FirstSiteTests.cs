using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class FirstSiteTests
{
    private readonly SmallTown _town = new();

    private World World => _town.World;

    [Fact]
    public void People_bring_goods_to_the_first_site_and_build_it_before_an_older_and_nearer_one()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        var old = _town.Site(BuildingType.Hut, 20, 10);
        var wished = _town.Site(BuildingType.Hut, 40, 30);
        _town.Person(12, 18);
        _town.Person(14, 18);
        _town.Order(new GoFirst(wished.Id, true));
        _town.Until(() => Construction.CanBuild(World, wished) && _town.Stored(wished, Good.Wood) + _town.Stored(wished, Good.Straw) == 12, 20_000);
        Assert.InRange(_town.Stored(old, Good.Wood) + _town.Stored(old, Good.Straw), 0, 3);
        _town.Until(() => !World.Has<Site>(wished), 20_000);
        Assert.True(World.Has<Site>(old));
        Assert.Empty(World.All<FirstSite>());
        _town.Until(() => !World.Has<Site>(old), 20_000);
    }

    [Fact]
    public void Wood_in_the_hands_goes_to_the_own_site_or_to_a_cold_home_and_never_to_the_site_of_others()
    {
        _town.WaitUntil(3 * Calendar.TicksPerSeason);
        var home = _town.Building(BuildingType.Hut, 12, 20);
        World.Set(home, new Household(4, true, 0, false, false));
        var site = _town.Site(BuildingType.Hut, 50, 20);
        World.Set(site, new FirstSite(0));
        TaskBoard Board() => new(World, Ownership.FirstCity, new Ways(), new Ledger(World), new Foraging(new Ways()), new FirstLogs(new Ways(), new(), new()), (_, _) => Pantry.WinterLogs);
        Assert.Equal((home, site), (Board().PlaceFor(Good.Wood, 1, new(30, 24)), Board().PlaceFor(Good.Wood, 1, new(30, 24), site.Id)));
        World.Set(home, new Stock(Amounts.Of((Good.Wood, Pantry.WinterLogs))));
        Assert.Null(Board().PlaceFor(Good.Wood, 1, new(30, 24)));
    }

    [Fact]
    public void Only_one_site_of_a_city_is_the_first_one()
    {
        var (one, two) = (_town.Site(BuildingType.Hut, 20, 10), _town.Site(BuildingType.Hut, 40, 30));
        Entity[] First() => [.. World.All<FirstSite>().Select(item => item.Entity)];
        _town.Order(new GoFirst(one.Id, true));
        _town.Order(new GoFirst(two.Id, true));
        _town.Run(1);
        Assert.Equal([two], First());

        // The other city has its own first site, and nobody else can choose it.
        World.Set(one, new Owner(99));
        OrderSystem.Give(World, new GoFirst(one.Id, true));
        _town.Run(1);
        Assert.Equal([two], First());
        _town.Order(new GoFirst(two.Id, false));
        _town.Run(1);
        Assert.Empty(First());
    }

    [Fact]
    public void The_first_site_gets_its_goods_before_older_ones_and_a_plan_after_all()
    {
        var (one, two) = (_town.Site(BuildingType.Hut, 20, 10), _town.Site(BuildingType.Hut, 40, 30));
        Assert.True(SiteOrder.IsBefore(World, one, two));
        Assert.False(SiteOrder.IsBefore(World, two, one));
        World.Set(two, new FirstSite(0));
        Assert.True(SiteOrder.IsBefore(World, two, one));
        Assert.False(SiteOrder.IsBefore(World, one, two));
        Assert.True(SiteOrder.IsBefore(World, one, default));
    }
}
