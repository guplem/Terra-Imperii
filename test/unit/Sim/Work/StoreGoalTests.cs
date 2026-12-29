using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// A store has a goal for each good, and its own worker brings goods until all of them are met.
public sealed class StoreGoalTests
{
    private const int Day = Calendar.TicksPerDay;

    private static Entity Worker(SmallTown town, Entity store, int c, int r)
    {
        var person = town.Person(c, r);
        town.World.Set(person, new Job(store.Id, true, true));
        return person;
    }

    private static Errand FirstErrand(SmallTown town, Entity person)
    {
        town.Until(() => town.World.Has<Errand>(person), 20);
        return town.World.Get<Errand>(person);
    }

    [Fact]
    public void The_own_worker_brings_flour_from_the_mill_until_the_goal_is_met()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8, 0, (Good.Flour, 10));
        var mill = town.Building(BuildingType.Mill, 30, 8, 0, (Good.Flour, 12));
        town.Order(new FixShelf(store.Id, Good.Flour, 0, 30));
        var worker = Worker(town, store, 16, 16);
        for (var i = 0; i < 6; i++)
        {
            town.Run(Day / 6);
            town.World.Set(mill, new Stock(Amounts.Of((Good.Flour, 12))));
        }
        Assert.Equal(30, town.Stored(store, Good.Flour));

        // Now nobody walks for the store, and who the player sent stays in it.
        town.Run(200);
        Assert.False(town.World.Has<Errand>(worker));
        town.Run(Day);
        Assert.Equal((30, store.Id), (town.Stored(store, Good.Flour), town.World.Get<Job>(worker).Workplace));
    }

    [Fact]
    public void The_people_of_a_store_work_for_the_store_and_not_for_other_places()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8, 0, (Good.Grain, 20));
        var quarry = town.Building(BuildingType.Quarry, 40, 40, 0, (Good.Stone, 4));
        var mill = town.Building(BuildingType.Mill, 20, 8);
        var worker = Worker(town, store, 14, 14);
        var first = FirstErrand(town, worker);
        Assert.Equal((quarry.Id, store.Id), (first.From, first.To));

        // The miller brings the grain, and nobody of the store does it.
        for (var i = 0; i < Day; i++)
        {
            town.Run(1);
            Assert.False(town.World.TryGet<Errand>(worker, out var errand) && errand.To == mill.Id);
        }
        Assert.Equal((4, 0), (town.Stored(store, Good.Stone), town.Stored(mill, Good.Grain)));
    }

    [Fact]
    public void The_most_empty_shelf_goes_first()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20, 0, (Good.Stone, 60), (Good.Wood, 5));
        town.Building(BuildingType.Quarry, 30, 20, 0, (Good.Stone, 5));
        town.Building(BuildingType.WoodCamp, 20, 44, 0, (Good.Wood, 10));
        Assert.Equal(Good.Wood, FirstErrand(town, Worker(town, store, 26, 28)).Good);
    }

    [Fact]
    public void Food_goes_first_when_the_city_has_little_of_it()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 4));
        town.Building(BuildingType.Quarry, 30, 20, 0, (Good.Stone, 11));
        var bakery = town.Building(BuildingType.Bakery, 20, 44, 0, (Good.Bread, 4));
        var worker = Worker(town, store, 26, 28);
        for (var i = 0; i < 6; i++)
        {
            town.Settler(40 + i, 10);
        }
        Assert.Equal(bakery.Id, FirstErrand(town, worker).From);
    }

    [Fact]
    public void Two_stores_share_and_no_good_goes_back_and_forth()
    {
        var town = new SmallTown();
        var (left, right) = (town.Building(BuildingType.Store, 6, 20, 0, (Good.Stone, 30)), town.Building(BuildingType.Store, 46, 20));
        var quarry = town.Building(BuildingType.Quarry, 26, 20);
        (int Left, int Right) most = (30, 0);
        foreach (var store in new[] { left, right })
        {
            Worker(town, store, 24, 30);
            Worker(town, store, 25, 30);
        }
        for (var i = 0; i < 5 * Day; i++)
        {
            if (i % 600 == 0 && i < 2 * Day)
            {
                town.World.Set(quarry, new Stock(Amounts.Of((Good.Stone, 4))));
            }
            town.Run(1);
            var now = (Left: town.Stored(left, Good.Stone), Right: town.Stored(right, Good.Stone));
            Assert.True(now.Left >= most.Left && now.Right >= most.Right, $"A store gave stone away: {most} and then {now}.");
            most = now;
        }

        // The empty one gets more, and both are about equal at the end.
        Assert.True(most.Right >= 30 && Math.Abs(most.Left - most.Right) <= 14, $"{most}");
        Assert.Empty(town.World.All<Errand>());
    }

    [Fact]
    public void A_store_calls_a_worker_when_a_place_is_full_also_in_a_small_village()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8);
        for (var i = 0; i < 6; i++)
        {
            town.Person(12 + i, 20);
        }
        town.Run(300);
        Assert.Empty(HireSystem.Workers(town.World, store));

        // Clay lies in a pit that has nothing left to dig, so nobody works there.
        var pit = town.Building(BuildingType.ClayPit, 50, 50);
        town.Until(
            () =>
            {
                town.World.Set(pit, new Stock(Amounts.Of((Good.Clay, Storage.Limit(town.World, pit, Good.Clay)))));
                return HireSystem.Workers(town.World, store).Count > 0;
            },
            300);

        // The clay is home, so the people wait a while and then take other work.
        town.World.Set(pit, new Stock(Amounts.Empty));
        town.Run(300);
        Assert.NotEmpty(HireSystem.Workers(town.World, store));
        town.Until(() => HireSystem.Workers(town.World, store).Count == 0, Day);
    }

    [Fact]
    public void A_far_goal_calls_somebody_until_it_is_met_also_when_no_place_is_full()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8, 0, (Good.Bread, 10));
        var bakery = town.Building(BuildingType.Bakery, 40, 8, 0, (Good.Bread, 14));
        town.Order(new FixShelf(store.Id, Good.Bread, 0, 60));
        town.Run(20);
        Assert.True(StoreWork.Wanted(town.World, store) > 0);

        // A full load calls somebody also when the shelf has more than the half. Nobody comes for a few loaves.
        void Look(int inStore, int inBakery)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, inStore))));
            town.World.Set(bakery, new Stock(Amounts.Of((Good.Bread, inBakery))));
            town.Run(Day);
        }
        Look(40, 14);
        Assert.True(StoreWork.Wanted(town.World, store) > 0);
        Look(40, 4);
        Assert.Equal(0, StoreWork.Wanted(town.World, store));
        Look(60, 14);
        Assert.Equal(0, StoreWork.Wanted(town.World, store));
    }

    [Fact]
    public void Goods_that_nobody_can_reach_call_nobody()
    {
        var town = new SmallTown(ground: (c, _) => c is > 28 and < 34 ? Ground.River : Ground.Grass);
        var store = town.Building(BuildingType.Store, 8, 8);
        town.Building(BuildingType.Quarry, 44, 8, 0, (Good.Stone, 12));
        town.Run(200);
        Assert.Equal((0, StoreState.Idle), (StoreWork.Wanted(town.World, store), StoreWork.StateOf(town.World, store)));
        town.Building(BuildingType.Quarry, 16, 20, 0, (Good.Stone, 12));
        town.Run(200);
        Assert.True(StoreWork.Wanted(town.World, store) > 0);
        Assert.Equal(StoreState.Waits, StoreWork.StateOf(town.World, store));
    }

    [Fact]
    public void A_least_of_the_player_calls_goods_from_another_store()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 8, 8, 0, (Good.Stone, 80));
        var store = town.Building(BuildingType.Store, 40, 8);
        town.Run(20);
        Assert.Equal(StoreState.Idle, StoreWork.StateOf(town.World, store));
        town.Order(new FixShelf(store.Id, Good.Stone, 30, 80));
        town.Run(200);
        Assert.Equal(StoreState.Waits, StoreWork.StateOf(town.World, store));
        Assert.True(StoreWork.Wanted(town.World, store) > 0);
    }

    [Fact]
    public void The_number_of_people_alone_calls_nobody()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20);
        for (var i = 0; i < 60; i++)
        {
            town.Person(4 + (i % 25 * 2), 40 + (i / 25 * 2));
        }
        town.Run(300);
        Assert.Empty(HireSystem.Workers(town.World, store));
        Assert.Equal(0, StoreWork.Wanted(town.World, store));
    }

    [Fact]
    public void More_and_farther_goods_call_more_workers()
    {
        static int Wanted(int quarries, int at)
        {
            var town = new SmallTown();
            var store = town.Building(BuildingType.Store, 4, 4);
            for (var i = 0; i < quarries; i++)
            {
                town.Building(BuildingType.Quarry, at, 4 + (i * 8), 0, (Good.Stone, 4));
            }
            town.Run(200);
            return StoreWork.Wanted(town.World, store);
        }
        var (one, near, far) = (Wanted(1, 14), Wanted(3, 14), Wanted(3, 54));
        Assert.True(one == 1 && one < near && near < far && far <= 6, $"{one}, {near} and {far}");
    }
}
