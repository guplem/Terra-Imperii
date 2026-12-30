using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Without this, a town with no log had no way to a place that makes logs: each older site and each cold home came first.
public sealed class FirstLogsTests
{
    private readonly SmallTown _town = new();

    private World World => _town.World;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_people_of_a_woodcutters_site_cut_its_first_logs_when_the_city_has_none(bool isSent)
    {
        _town.Site(BuildingType.Hut, 40, 10);
        World.Tick();
        var site = _town.Site(BuildingType.ChoppingPlace, 20, 20);
        var person = _town.Person(22, 28);
        Trees(3);
        if (isSent)
        {
            _town.Order(new AssignJob(person.Id, site.Id));
        }
        _town.Until(() => !World.Has<Site>(site), 20_000);
    }

    // The first load of a tree by order goes to a home that lacks wood. Here, the site is the reason for the tree.
    [Fact]
    public void The_first_load_goes_to_the_site_and_not_to_the_empty_home_of_the_person()
    {
        var site = _town.Site(BuildingType.ChoppingPlace, 20, 20);
        var person = _town.Person(22, 28);
        World.Set(person, new Resident(_town.Building(BuildingType.Hut, 40, 10).Id));
        Trees(1);
        _town.Order(new AssignJob(person.Id, site.Id));
        _town.Until(() => World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Chop), 2_000);
        _town.Until(() => World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Haul), 5_000);
        Assert.Equal(site.Id, World.Get<Errand>(person).To);
    }

    [Fact]
    public void One_tree_is_enough_so_two_people_do_not_cut_two()
    {
        var site = _town.Site(BuildingType.ChoppingPlace, 20, 20);
        Trees(3);
        foreach (var c in new[] { 22, 24 })
        {
            _town.Order(new AssignJob(_town.Person(c, 28).Id, site.Id));
        }
        _town.Until(() =>
        {
            Assert.True(World.All<Errand>().Count(item => item.Component.Kind == ErrandKind.Chop) <= 1);
            return Storage.Room(World, site, Good.Wood) == 0;
        }, 20_000);
    }

    [Fact]
    public void Logs_that_lie_in_the_city_go_first_and_no_tree_falls()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 20), (Good.Straw, 20));
        var site = _town.Site(BuildingType.ChoppingPlace, 20, 20);
        Trees(1);
        _town.Order(new AssignJob(_town.Person(22, 28).Id, site.Id));
        _town.Until(() =>
        {
            Assert.DoesNotContain(World.All<Errand>(), item => item.Component.Kind == ErrandKind.Chop);
            return Storage.Room(World, site, Good.Wood) == 0;
        }, 20_000);
    }

    // The other sites wait for the woodcutters. Else each site would send its own people into the wood.
    [Fact]
    public void The_people_of_another_site_cut_nothing()
    {
        var site = _town.Site(BuildingType.Hut, 20, 20);
        Trees(2);
        _town.Order(new AssignJob(_town.Person(22, 28).Id, site.Id));
        for (var i = 0; i < 2_000; i++)
        {
            World.Tick();
            Assert.DoesNotContain(World.All<Errand>(), item => item.Component.Kind == ErrandKind.Chop);
        }
    }

    private void Trees(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _town.Tree(32 + (3 * i), 24);
        }
    }
}
