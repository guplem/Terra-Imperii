using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// The people of a store, and the stack of a wood camp where the logs wait for them.
public sealed class StoreWorkTests
{
    private static (SmallTown Town, Entity Camp, Entity Cutter) CampWithLogs(int stacked, int onGround)
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 20, 20, 0, (Good.StoneAxe, 3), (Good.Wood, stacked));
        town.Tree(20, 32);
        if (onGround > 0)
        {
            Piles.Drop(town.World, SmallTown.At(30, 28), Good.Wood, onGround);
        }
        var cutter = town.Person(24, 26);
        town.World.Set(cutter, new Job(camp.Id, true));
        return (town, camp, cutter);
    }

    private static int InStore(SmallTown town, Entity store) => HireSystem.Workers(town.World, store).Count;

    private static (SmallTown Town, Entity Store) StoreFor(int people)
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 20, 20);
        for (var i = 0; i < people; i++)
        {
            town.Person(4 + (i % 25 * 2), 40 + (i / 25 * 2));
        }
        town.Run(20);
        return (town, store);
    }

    [Fact]
    public void The_cutters_bring_the_logs_of_a_tree_to_the_stack_of_the_camp_with_the_axe_in_the_belt()
    {
        var (town, camp, cutter) = CampWithLogs(0, 0);
        town.Until(() => town.World.Get<Hands>(cutter) is { Load: Good.Wood, HasTool: true }, 3_000);
        town.Until(() => town.World.All<Pile>().Count == 0 && town.Stored(camp, Good.Wood) == town.Total(Good.Wood), 3_000);
        Assert.InRange(town.Stored(camp, Good.Wood), 2, 8);
    }

    [Fact]
    public void A_full_stack_stops_the_axes()
    {
        var (town, camp, _) = CampWithLogs(30, 0);
        town.Run(1_500);
        Assert.Equal((30, 1), (town.Stored(camp, Good.Wood), town.World.All<Tree>().Count));

        // With some logs there and no lack of wood, the cutters carry for others.
        town.World.Set(camp, new Stock(Amounts.Of((Good.StoneAxe, 3), (Good.Wood, 14))));
        town.Run(1_500);
        Assert.Single(town.World.All<Tree>());
        town.World.Set(camp, new Stock(Amounts.Of((Good.StoneAxe, 3), (Good.Wood, 4))));
        town.Until(() => town.World.All<Tree>().Count == 0, 3_000);
    }

    [Fact]
    public void The_player_can_set_the_most_of_the_stack()
    {
        var (town, camp, _) = CampWithLogs(6, 0);
        town.Order(new FixShelf(camp.Id, Good.Wood, 0, 6));
        town.Run(1_500);
        Assert.Single(town.World.All<Tree>());
    }

    [Fact]
    public void One_adult_in_four_stays_free_in_a_village_and_the_people_of_a_store_count_as_helpers_in_a_city()
    {
        static (int Free, int Stores) With(int people)
        {
            var (town, store) = StoreFor(people);
            Assert.Empty(HireSystem.Workers(town.World, store));
            for (var i = 0; i < 5; i++)
            {
                town.Building(BuildingType.TrainingGround, 2 + (i * 12), 4);
                town.Building(BuildingType.TrainingGround, 2 + (i * 12), 28);
            }
            // Far more goods wait than the store can bring.
            town.World.Set(store, new StoreCall(4, true, StoreState.Waits, town.World.Now + Calendar.TicksPerDay));
            town.Run(400);
            return (people - town.World.All<Job>().Count, InStore(town, store));
        }
        Assert.Equal((6, 4), With(24));
        Assert.Equal((6, 4), With(40));
    }

    [Fact]
    public void A_store_takes_somebody_from_another_job_only_when_goods_wait_for_too_long()
    {
        static int With(bool isLate)
        {
            var town = new SmallTown();
            var ground = town.Building(BuildingType.TrainingGround, 4, 4);
            for (var i = 0; i < 16; i++)
            {
                var person = town.Person(4 + (i * 2), 40);
                if (i < 12)
                {
                    town.World.Set(person, new Job(ground.Id, false));
                }
            }
            var store = town.Building(BuildingType.Store, 20, 20);
            var pit = town.Building(BuildingType.ClayPit, 50, 50);
            for (var i = 0; i < 6; i++)
            {
                // A full pit cannot go on. A pit with some room can, so its clay has time.
                town.World.Set(pit, new Stock(Amounts.Of((Good.Clay, isLate ? Storage.Limit(town.World, pit, Good.Clay) : 6))));
                town.Run(10);
            }
            Assert.True(StoreWork.Wanted(town.World, store) > 0);
            return InStore(town, store);
        }
        Assert.Equal((1, 0), (With(true), With(false)));
    }

    [Fact]
    public void A_place_that_is_full_for_half_a_day_calls_for_help_and_an_empty_one_does_not()
    {
        var town = new SmallTown();
        town.World.Set(town.Puppet(40, 40), Needs.Fresh);
        town.Building(BuildingType.Store, 4, 4);
        var quarry = town.Building(BuildingType.Quarry, 30, 30, 0, (Good.Stone, 12));
        bool Calls() => town.World.All<Notice>().Any(item => item.Component.Kind == NoticeKind.GoodsWait);
        town.Run(Calendar.TicksPerDay / 4);
        Assert.False(Calls());
        town.Run(Calendar.TicksPerDay / 2);
        Assert.True(Calls());
        town.Order(new FixShelf(quarry.Id, Good.Stone, 0, 0));
        town.World.Set(quarry, new Stock(Amounts.Empty));
        town.Run(100);
        Assert.False(Calls());
    }

    [Fact]
    public void A_carrier_fetches_from_the_far_stack_and_leaves_the_near_wall_to_others()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8);
        var camp = town.Building(BuildingType.WoodCamp, 50, 50, 0, (Good.Wood, 10));
        var site = town.Site(BuildingType.Hut, 20, 8);
        town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 8))));
        var carrier = town.Person(16, 16);
        town.World.Set(carrier, new Job(store.Id, true));
        town.Until(() => town.World.Has<Errand>(carrier), 20);
        var errand = town.World.Get<Errand>(carrier);
        Assert.Equal((ErrandKind.Haul, camp.Id, store.Id), (errand.Kind, errand.From, errand.To));

        // Who works at the site builds.
        var helper = town.Person(16, 17);
        town.World.Set(helper, new Job(site.Id, false));
        town.Until(() => town.World.Has<Errand>(helper), 20);
        Assert.Equal(ErrandKind.Build, town.World.Get<Errand>(helper).Kind);
    }

    [Fact]
    public void Four_carriers_bring_clearly_more_stone_from_a_far_quarry_than_one()
    {
        static int With(int carriers)
        {
            var town = new SmallTown();
            var store = town.Building(BuildingType.Store, 4, 4);
            var quarry = town.Building(BuildingType.Quarry, 54, 54, 0, (Good.Stone, 12));
            for (var i = 0; i < carriers; i++)
            {
                town.World.Set(town.Person(12 + i, 12), new Job(store.Id, true));
            }
            for (var i = 0; i < 8; i++)
            {
                town.Run(300);
                town.World.Set(quarry, new Stock(Amounts.Of((Good.Stone, 12))));
            }
            return town.Stored(store, Good.Stone);
        }
        var (one, four) = (With(1), With(4));
        Assert.True(four >= one * 2, $"{one} with one, {four} with four.");
    }

    [Fact]
    public void A_cutter_with_a_log_goes_on_to_the_own_cold_home_after_a_pause()
    {
        var (town, _, cutter) = CampWithLogs(0, 0);
        town.WaitUntil(2 * Calendar.TicksPerDay);
        var home = town.Building(BuildingType.Hut, 40, 40);
        town.World.Set(home, new Household(1, false, 0, false, false));
        town.World.Set(cutter, new Resident(home.Id));
        town.World.Remove<Errand>(cutter);
        town.World.Remove<Doing>(cutter);
        town.World.Set(cutter, new Hands(Good.Wood, 1, Good.None));
        town.Until(() => town.World.TryGet<Errand>(cutter, out var errand) && errand.To == home.Id, 5);
    }

    [Fact]
    public void Nobody_brings_a_new_pile_from_the_forest_past_the_stack()
    {
        var (town, camp, _) = CampWithLogs(4, 4);
        town.Building(BuildingType.Store, 44, 44);
        var helper = town.Person(32, 30);
        town.Until(() => town.World.Has<Errand>(helper), 20);
        Assert.Equal(camp.Id, town.World.Get<Errand>(helper).From);
    }
}
