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

    [Fact]
    public void The_nearest_free_adult_comes_to_build()
    {
        var (site, mill) = (ReadySite(), _town.Building(BuildingType.Mill, 10, 10));
        var (miller, child, near, far) = (_town.Person(29, 27), _town.Person(28, 27, 9), _town.Person(24, 27), _town.Person(12, 27));
        World.Set(miller, new Job(mill.Id, false));
        var order = Assert.IsType<Send>(Call(site).Orders.Single());
        Assert.Equal((near.Id, ErrandKind.Build), (order.Person, order.Errand.Kind));

        // During a pause, the first order still waits. The next click means the next person.
        Assert.Equal(far.Id, Assert.IsType<Send>(Call(site, order).Orders.Single()).Person);
        World.Set(near, new Errand(ErrandKind.Build, site.Id));
        World.Set(far, new Errand(ErrandKind.Sleep, mill.Id));
        Assert.Equal(("call.nobody", 0), (Call(site).Text, Call(site).Orders.Count));
        Assert.Equal(9, Body.Age(World.Get<Citizen>(child), World.Now));
    }

    [Fact]
    public void Who_has_nothing_to_do_comes_before_who_works_nearer()
    {
        var (site, other) = (ReadySite(), _town.Site(BuildingType.Hut, 45, 30));
        var (busy, idle) = (_town.Person(29, 27), _town.Person(12, 27));
        World.Set(busy, new Errand(ErrandKind.Build, other.Id));
        Assert.Equal(idle.Id, Assert.IsType<Send>(Call(site).Orders.Single()).Person);
        World.Set(idle, new Job(other.Id, false));
        Assert.Equal(busy.Id, Assert.IsType<Send>(Call(site).Orders.Single()).Person);

        // The player already sent this one somewhere.
        World.Set(busy, new Sent(ErrandKind.Build, other.Id));
        Assert.Equal("call.nobody", Call(site).Text);
    }

    [Fact]
    public void A_workshop_gets_its_worker_and_a_site_with_no_goods_says_why_nobody_comes()
    {
        var person = _town.Person(20, 20);
        var mill = _town.Building(BuildingType.Mill, 10, 10);
        Assert.Equal(new AssignJob(person.Id, mill.Id), Call(mill).Orders.Single());
        Assert.Equal(Answer.No, Call(_town.Site(BuildingType.Hut, 30, 30)).Answer);
    }

    // Three fast clicks bring three different loads and cut three different trees.
    [Fact]
    public void Each_click_brings_somebody_for_another_part_of_the_work()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        for (var i = 0; i < 12; i++)
        {
            _town.Person(12 + i, 20);
        }
        Send[] Clicks(Entity site, int count)
        {
            List<Order> given = [];
            for (var i = 0; i < count; i++)
            {
                given.AddRange(Call(site, [.. given]).Orders);
            }
            return [.. given.Cast<Send>()];
        }
        var site = _town.Site(BuildingType.Hut, 30, 30);
        var loads = Clicks(site, 12);
        Assert.Equal(12, loads.Sum(send => send.Errand.Amount));
        Assert.Equal(loads.Length, loads.Select(send => send.Person).Distinct().Count());
        Assert.Equal((Answer.No, "call.enough"), Call(site, loads) is var no ? (no.Answer, no.Text) : default);

        var wood = _town.Site(BuildingType.Hut, 45, 45);
        for (var i = 0; i < 3; i++)
        {
            World.Set(_town.Tree(45 + i, 46), new Felling(wood.Id));
        }
        Assert.Equal(3, Clicks(wood, 3).Select(send => send.Errand.To).Distinct().Count());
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
