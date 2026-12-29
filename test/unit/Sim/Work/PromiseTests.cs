using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Small rules that keep people out of each other's way.
public sealed class PromiseTests
{
    [Fact]
    public void Small_children_do_not_work()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 20, 20);
        town.Building(BuildingType.Well, 26, 20);
        Piles.Drop(town.World, SmallTown.At(24, 26), Good.Bread, 1);
        var child = town.Person(22, 26, age: 7);
        for (var i = 0; i < 200; i++)
        {
            town.Run(1);
            Assert.False(town.World.Has<Errand>(child) || town.World.Has<Job>(child));
        }
    }

    [Fact]
    public void Carriers_do_not_bring_more_than_the_store_has_room_for()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 79));
        for (var i = 0; i < 3; i++)
        {
            Piles.Drop(town.World, SmallTown.At(20 + (i * 2), 30), Good.Wood, 1);
            town.Carrier(store, 20 + (i * 2), 28);
        }
        town.Run(1);
        Assert.Single(town.World.All<Errand>());
        town.Run(400);
        Assert.Equal(80, town.Stored(store, Good.Wood));
        Assert.All(town.World.All<Citizen>(), item => Assert.Equal(Hands.Empty, town.World.Get<Hands>(item.Entity)));
    }

    [Fact]
    public void A_quarry_stops_when_its_yard_is_full()
    {
        var town = new SmallTown(ground: (_, _) => Ground.Stone);
        var quarry = town.Building(BuildingType.Quarry, 20, 20, 0, (Good.Stone, 11), (Good.StonePick, 1));
        town.Order(new AssignJob(town.Person(22, 24).Id, quarry.Id));
        town.Run(1_400);
        Assert.Equal(12, town.Stored(quarry, Good.Stone));
    }

    [Fact]
    public void A_person_whom_the_player_chose_never_moves_to_another_workplace()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20);
        for (var i = 0; i < 3; i++)
        {
            town.Order(new AssignJob(town.Person(20 + i, 24).Id, camp.Id));
        }
        town.Person(26, 24);
        var well = town.Building(BuildingType.Well, 30, 20);
        town.Run(60);
        Assert.Equal(3, HireSystem.Workers(town.World, camp).Count);
        Assert.Empty(HireSystem.Workers(town.World, well));
    }

    [Fact]
    public void Two_farmers_never_go_to_the_same_plot()
    {
        var town = new SmallTown();
        var farm = town.Farm(20, 20, 8);
        for (var i = 0; i < 3; i++)
        {
            town.Order(new AssignJob(town.Person(21, 24).Id, farm.Id));
        }
        for (var i = 0; i < 400; i++)
        {
            town.Run(1);
            var plots = town.World.All<Errand>().Select(item => item.Component.To).ToArray();
            Assert.Equal(plots.Distinct().Count(), plots.Length);
        }
        Assert.DoesNotContain(town.World.All<Plot>(), item => item.Component.IsBare);
    }

    [Fact]
    public void Direct_control_ends_the_errand_so_that_another_person_can_take_it()
    {
        var town = new SmallTown();
        var tree = town.Tree(40, 40);
        var person = town.Person(20, 20);
        town.Order(new Send(person.Id, new(ErrandKind.Chop, tree.Id)));
        town.Run(10);
        Assert.True(town.World.Has<Errand>(person));
        town.Order(new TakeControl(person.Id));
        town.Run(1);
        Assert.False(town.World.Has<Errand>(person) || town.World.Has<Doing>(person));
    }

    [Fact]
    public void A_cancelled_farm_takes_its_field_away()
    {
        var town = new SmallTown();
        town.Know(BuildingType.Farm);
        var field = Farms.Suggest(town.World, new(BuildingType.Farm, 20, 20, 0), 12);
        town.Order(new PlaceFarm(20, 20, 0, field));
        town.Run(1);
        Assert.Equal(12, town.World.All<Plot>().Count);
        town.Order(new CancelSite(town.World.All<Site>().Single().Entity.Id));
        town.Run(1);
        Assert.Empty(town.World.All<Plot>());
    }

    [Fact]
    public void A_road_makes_nobody_faster_before_it_is_ready()
    {
        var town = new SmallTown();
        town.Site(BuildingType.Road, 20, 20);
        town.Building(BuildingType.Road, 22, 20);
        var ways = new Ways();
        Assert.Equal(ways.Cost(town.World, new(30, 30)), ways.Cost(town.World, new(20, 20)));
        Assert.True(ways.Cost(town.World, new(22, 20)) < ways.Cost(town.World, new(20, 20)));
    }

    [Fact]
    public void Builders_work_inside_the_site_and_not_from_the_street()
    {
        var town = new SmallTown();
        var site = town.Site(BuildingType.Hut, 20, 20);
        town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 8))));
        var me = town.Puppet(21, 25);
        town.Do(me, Act.WalkTo(site));
        Assert.Equal(Refusal.WrongPlace, ActionRules.Check(town.World, me, Act.Work(Deed.Build, site)));
        town.Do(me, Act.Enter(site));
        Assert.Equal(Refusal.None, ActionRules.Check(town.World, me, Act.Work(Deed.Build, site)));
    }
}
