using Terra.Play.Orders;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// The plus of a free place: the nearest person with nothing better to do comes.
public sealed class VolunteerTests
{
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private Response Call(Entity place, params Order[] waiting) => new SmartClick(World).Call(place, waiting);

    private Entity ReadySite()
    {
        var site = _town.Site(BuildingType.Hut, 30, 30);
        World.Set(site, new Stock(Amounts.Of((Good.Wood, 6), (Good.Straw, 6))));
        return site;
    }

    private static int Comes(Response response) => Assert.IsType<AssignJob>(response.Orders.Single()).Person;

    [Fact]
    public void The_nearest_free_adult_comes_to_work_at_a_site()
    {
        var (site, mill) = (ReadySite(), _town.Building(BuildingType.Mill, 10, 10));
        var (miller, child, near, far) = (_town.Person(29, 27), _town.Person(28, 27, 9), _town.Person(24, 27), _town.Person(12, 27));
        World.Set(miller, new Job(mill.Id, false));
        var order = Assert.IsType<AssignJob>(Call(site).Orders.Single());
        Assert.Equal(new AssignJob(near.Id, site.Id), order);

        // During a pause, the first order still waits. The next click means the next person.
        Assert.Equal(far.Id, Comes(Call(site, order)));
        World.Set(near, new Job(site.Id, true));
        World.Set(far, new Errand(ErrandKind.Sleep, mill.Id));
        Assert.Equal(("call.nobody", 0), (Call(site).Text, Call(site).Orders.Count));
        Assert.Equal(9, Body.Age(World.Get<Citizen>(child), World.Now));
    }

    [Fact]
    public void Who_came_alone_to_another_site_comes_when_nobody_else_is_free()
    {
        var (site, other) = (ReadySite(), _town.Site(BuildingType.Hut, 45, 30));
        var (busy, idle) = (_town.Person(29, 27), _town.Person(12, 27));
        World.Set(busy, new Job(other.Id, false));
        Assert.Equal(idle.Id, Comes(Call(site)));
        World.Set(idle, new Job(site.Id, true));
        Assert.Equal(busy.Id, Comes(Call(site)));

        // The player sent this one there.
        World.Set(busy, new Job(other.Id, true));
        Assert.Equal("call.nobody", Call(site).Text);
    }

    [Fact]
    public void A_site_calls_people_before_its_goods_are_there_until_its_places_are_full()
    {
        var mill = _town.Building(BuildingType.Mill, 10, 10);
        Assert.Equal(new AssignJob(_town.Person(20, 20).Id, mill.Id), Call(mill).Orders.Single());
        for (var i = 0; i < 8; i++)
        {
            _town.Person(12 + i, 20);
        }
        var site = _town.Site(BuildingType.Hut, 30, 30);
        List<Order> given = [];
        for (var i = 0; i < Construction.MostBuilders; i++)
        {
            given.AddRange(Call(site, [.. given]).Orders);
        }
        Assert.Equal(Construction.MostBuilders, given.Cast<AssignJob>().Select(order => order.Person).Distinct().Count());
        Assert.Equal(Answer.No, Call(site, [.. given]).Answer);
    }

    [Fact]
    public void Who_waits_where_the_player_said_or_works_for_the_family_stays()
    {
        var (site, home) = (ReadySite(), _town.Building(BuildingType.Hut, 10, 10));
        World.Set(_town.Person(24, 27), new Stay(long.MaxValue));
        World.Set(_town.Person(25, 27), new Errand(ErrandKind.Gather, home.Id) { ForHome = home.Id });
        Assert.Equal("call.nobody", Call(site).Text);
    }

    [Fact]
    public void Nobody_comes_over_the_sea_and_the_answer_says_so()
    {
        var town = new SmallTown(ground: (c, _) => c is >= 30 and < 34 ? Ground.Sea : Ground.Grass);
        town.Person(10, 10);
        Assert.Equal("order.no-way", new SmartClick(town.World).Call(town.Site(BuildingType.Hut, 50, 20), []).Text);
    }
}
