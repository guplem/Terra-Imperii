using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class SiteShareTests
{
    private readonly SmallTown _town = new();

    private World World => _town.World;

    // Straw alone builds only its own part of the hut, however often the player sends more of it.
    [Fact]
    public void The_work_stops_at_the_share_of_the_goods_that_came_and_no_more_of_a_good_goes_in()
    {
        const int straw = 40;
        var store = _town.Building(BuildingType.Store, 10, 10, 0, (Good.Straw, straw));
        var site = _town.Site(BuildingType.Hut, 24, 10);
        var cost = World.Get<Building>(site).Kind.Cost;
        Entity[] people = [_town.Person(16, 18), _town.Person(18, 18), _town.Person(20, 18)];
        for (var i = 0; i < 40; i++)
        {
            foreach (var person in people)
            {
                _town.Order(new Send(person.Id, new(ErrandKind.Haul, site.Id, store.Id, Good.Straw, 4)));
            }
            _town.Run(150);
            Assert.InRange(_town.Stored(site, Good.Straw), 0, cost[Good.Straw]);
        }
        _town.Until(() => Construction.Progress(World, site) == 1000 * cost[Good.Straw] / cost.Total, 5_000);
        _town.Run(2_000);
        Assert.Equal((cost[Good.Straw], 1000 * cost[Good.Straw] / cost.Total), (_town.Stored(site, Good.Straw), Construction.Progress(World, site)));
        Assert.False(Construction.CanBuild(World, site));
    }
}
