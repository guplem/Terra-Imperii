using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Orders;

public sealed class OrderTests
{
    private static SmallTown Village()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 28, 28, 0, (Good.Wood, 40), (Good.Stone, 20), (Good.StoneAxe, 8), (Good.StonePick, 8), (Good.StoneFieldTools, 8));
        town.Farm(20, 34, 20);
        for (var i = 0; i < 20; i++)
        {
            town.Tree(40 + (i % 5), 40 + (i / 5));
        }
        for (var i = 0; i < 9; i++)
        {
            town.Person(26 + i, 36);
        }
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.WoodCamp, 34, 40, 0));
        OrderSystem.Give(town.World, new PlaceRoad(new(Enumerable.Range(32, 6).Select(r => new Cell(31, r)))), 50);
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Hut, 40, 28, 1), 400);
        return town;
    }

    [Fact]
    public void The_same_orders_give_the_same_world()
    {
        var (first, second) = (Village(), Village());
        for (var i = 0; i < 6; i++)
        {
            first.Run(300);
            second.Run(300);
            Assert.Equal(first.World.StateHash(), second.World.StateHash());
        }
        Assert.Equal(3, first.World.All<Building>().Count(item => item.Component.Type is not (BuildingType.Road or BuildingType.Farm)));
    }

    // The caches of the loaded game are empty when the first order changes the map.
    [Fact]
    public void An_order_in_the_first_tick_of_a_loaded_game_changes_the_ways_as_in_the_first_one()
    {
        var town = Village();
        town.Run(700);
        var loaded = town.World.Copy(GameRules.Systems());
        foreach (var world in (World[])[town.World, loaded])
        {
            OrderSystem.Give(world, new PlaceBuilding(BuildingType.Hut, 12, 12, 0));
        }
        for (var i = 0; i < 400; i++)
        {
            town.World.Tick();
            loaded.Tick();
            Assert.Equal(town.World.StateHash(), loaded.StateHash());
        }
        Assert.Contains(town.World.All<Building>(), item => item.Component is { Column: 12, Row: 12 });
    }

    [Fact]
    public void A_loaded_game_goes_on_like_the_first_one_so_no_cache_changes_the_rules()
    {
        var town = Village();
        town.Run(700);
        var loaded = town.World.Copy(GameRules.Systems());
        for (var i = 0; i < 1_500; i++)
        {
            town.World.Tick();
            loaded.Tick();
        }
        Assert.Equal(town.World.StateHash(), loaded.StateHash());
    }

    [Fact]
    public void An_order_waits_for_its_tick()
    {
        var town = new SmallTown();
        OrderSystem.Give(town.World, new PlaceBuilding(BuildingType.Hut, 20, 20, 0), 5);
        town.Run(5);
        Assert.Empty(town.World.All<Site>());
        town.Run(1);
        Assert.Single(town.World.All<Site>());
    }

    [Fact]
    public void A_person_whom_the_player_chose_takes_the_place_of_another_one()
    {
        var town = new SmallTown();
        var well = town.Building(BuildingType.Well, 20, 20);
        var near = town.Person(21, 22);
        var far = town.Person(50, 50);
        town.Run(15);
        Assert.Equal([near], HireSystem.Workers(town.World, well));
        town.Order(new AssignJob(far.Id, well.Id));
        town.Run(15);
        Assert.Equal([far], HireSystem.Workers(town.World, well));
        town.Order(new AssignJob(near.Id, well.Id));
        town.Run(1);
        Assert.Equal(Refusal.NoJobs, town.World.All<RefusedOrder>().Single().Component.Reason);
        town.Order(new FixJob(far.Id, false));
        town.Order(new AssignJob(near.Id, well.Id));
        town.Run(1);
        Assert.Equal([near], HireSystem.Workers(town.World, well));
    }

    [Theory]
    [InlineData(8, BuildingType.Well, Refusal.TooYoung)]
    [InlineData(30, BuildingType.Hut, Refusal.NoJobs)]
    public void A_job_needs_an_adult_and_a_workplace(int age, BuildingType type, Refusal reason)
    {
        var town = new SmallTown();
        var place = town.Building(type, 20, 20);
        town.Order(new AssignJob(town.Person(30, 30, age).Id, place.Id));
        town.Run(1);
        Assert.Equal(reason, town.World.All<RefusedOrder>().Single().Component.Reason);
    }

    [Fact]
    public void A_person_can_be_sent_to_one_tree()
    {
        var town = new SmallTown();
        var tree = town.Tree(40, 40);
        var person = town.Person(20, 20);
        town.Order(new Send(person.Id, new(ErrandKind.Chop, tree.Id)));
        town.Until(() => !town.World.Has<Tree>(tree), 2_000);
    }

    [Fact]
    public void A_body_under_direct_control_waits_for_the_player_and_then_goes_back_to_work()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20);
        var wood = Piles.Drop(town.World, SmallTown.At(40, 40), Good.Wood, 1);
        var person = town.Carrier(store, 30, 30);
        town.Order(new TakeControl(person.Id));
        town.Run(300);
        Assert.Equal(SmallTown.At(30, 30), town.World.Get<Position>(person));
        Assert.True(town.World.Has<Pile>(wood));
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(33, 30))));
        town.Run(100);
        Assert.Equal(SmallTown.At(33, 30), town.World.Get<Position>(person));
        town.Order(new ReleaseControl(person.Id));
        town.Until(() => !town.World.Has<Pile>(wood), 600);
    }

    [Fact]
    public void A_person_stays_for_some_time_where_the_player_sent_them_and_then_works()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20);
        var wood = Piles.Drop(town.World, SmallTown.At(40, 40), Good.Wood, 1);
        var person = town.Carrier(store, 30, 30);
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(33, 30))));
        town.Run(ActionSystem.StayTicks - 50);
        Assert.Equal(SmallTown.At(33, 30), town.World.Get<Position>(person));
        Assert.True(town.World.Has<Stay>(person));
        town.Until(() => !town.World.Has<Pile>(wood), 1_000);
        Assert.False(town.World.Has<Stay>(person));

        // A new order ends the stay at once.
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(33, 30))));
        town.Until(() => town.World.TryGet<Stay>(person, out var stay) && stay.Until > 0, 500);
        town.Order(new Send(person.Id, new(ErrandKind.Chop, town.Tree(36, 30).Id)));
        town.Run(1);
        Assert.False(town.World.Has<Stay>(person));
    }

    // In a shared city, another player could give these orders and break off the work of the body.
    [Fact]
    public void Nobody_changes_the_job_of_a_body_under_direct_control()
    {
        var town = new SmallTown();
        var well = town.Building(BuildingType.Well, 20, 20);
        var other = town.Person(50, 50);
        town.Person(21, 22);
        town.Run(15);
        var me = HireSystem.Workers(town.World, well).Single();
        var camp = town.Building(BuildingType.WoodCamp, 28, 20);
        town.Order(new TakeControl(me.Id));
        town.Run(1);
        var job = town.World.Get<Job>(me);
        foreach (var order in (Order[])[new AssignJob(me.Id, camp.Id), new FixJob(me.Id, true), new AssignJob(other.Id, well.Id)])
        {
            town.Order(order);
            town.Run(1);
            Assert.NotEqual(Refusal.None, town.World.All<RefusedOrder>()[^1].Component.Reason);
            Assert.Equal(job, town.World.Get<Job>(me));
        }
    }

    [Fact]
    public void A_body_under_direct_control_takes_no_errand_so_the_tree_stays_free_for_others()
    {
        var town = new SmallTown();
        var tree = town.Tree(30, 30);
        var me = town.Puppet(20, 20);
        town.Order(new Send(me.Id, new(ErrandKind.Chop, tree.Id)));
        town.Run(1);
        Assert.Equal(Refusal.UnderControl, town.World.All<RefusedOrder>().Single().Component.Reason);
        Assert.Empty(town.World.All<Errand>());
    }

    [Fact]
    public void A_game_that_is_loaded_while_people_pave_a_road_has_the_same_paths()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 8, 30, 0, (Good.Stone, 40));
        town.Site(BuildingType.WoodCamp, 50, 34);
        for (var i = 0; i < 8; i++)
        {
            town.Person(10 + i, 36);
            Piles.Drop(town.World, SmallTown.At(48 + i, 40), Good.Wood, 9);
        }
        town.Order(new PlaceRoad(new(Enumerable.Range(12, 34).Select(c => new Cell(c, 38)))));
        for (var part = 0; part < 6; part++)
        {
            town.Run(350);
            var loaded = town.World.Copy(GameRules.Systems());
            for (var i = 0; i < 350; i++)
            {
                town.World.Tick();
                loaded.Tick();
            }
            Assert.Equal(town.World.StateHash(), loaded.StateHash());
        }
        var roads = town.World.All<Building>().Count(item => item.Component.Kind.Open && !town.World.Has<Site>(item.Entity));
        Assert.True(roads > 10, $"{roads} cells");
    }
}
