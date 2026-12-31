using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Each place has a least and a most of each good. The city sets them, and the player can fix them.
public sealed class ShelfTests
{
    private const int Day = Calendar.TicksPerDay;

    private static (SmallTown Town, Entity Near, Entity Far) TwoStores(int near, int far, Good good = Good.Stone)
    {
        var town = new SmallTown();
        var (first, second) = (town.Building(BuildingType.Store, 8, 8, 0, (good, near)), town.Building(BuildingType.Store, 40, 40, 0, (good, far)));
        for (var i = 0; i < 4; i++)
        {
            town.Person(20 + i, 20);
        }
        return (town, first, second);
    }

    [Fact]
    public void Carriers_fill_a_store_to_the_least_of_the_player_and_then_stop()
    {
        var (town, near, far) = TwoStores(70, 0);
        town.Run(600);
        Assert.Equal((70, 0), (town.Stored(near, Good.Stone), town.Stored(far, Good.Stone)));

        town.Order(new FixShelf(far.Id, Good.Stone, 40, ShelfRules.AsMuchAsFits));
        town.Until(() => town.Stored(far, Good.Stone) == 40, 2 * Day);
        town.Run(1_000);
        Assert.Equal((30, 40), (town.Stored(near, Good.Stone), town.Stored(far, Good.Stone)));
    }

    [Fact]
    public void Two_stores_never_push_the_same_goods_back_and_forth()
    {
        var (town, near, far) = TwoStores(45, 5);
        town.Order(new FixShelf(near.Id, Good.Stone, 40, 80));
        town.Order(new FixShelf(far.Id, Good.Stone, 40, 80));
        town.Run(Day);
        Assert.Equal((40, 10), (town.Stored(near, Good.Stone), town.Stored(far, Good.Stone)));
        Assert.Empty(town.World.All<Errand>());
    }

    [Fact]
    public void A_store_with_a_most_of_zero_gets_nothing_and_gives_away_what_it_has()
    {
        var (town, near, far) = TwoStores(6, 0);
        town.Order(new FixShelf(near.Id, Good.Stone, 0, 0));
        for (var i = 0; i < 5; i++)
        {
            Piles.Drop(town.World, SmallTown.At(12 + i, 20), Good.Stone, 2);
        }
        town.Until(() => town.Stored(far, Good.Stone) == 16, 2 * Day);
        Assert.Equal(0, town.Stored(near, Good.Stone));
    }

    [Fact]
    public void A_site_takes_the_goods_below_the_least_too()
    {
        var (town, near, _) = TwoStores(8, 0);
        town.Order(new FixShelf(near.Id, Good.Stone, 8, 80));
        var well = town.Site(BuildingType.Well, 24, 24);
        Piles.Drop(town.World, SmallTown.At(24, 20), Good.Wood, 4);
        Piles.Drop(town.World, SmallTown.At(26, 20), Good.Bricks, 4);
        town.Until(() => !town.World.Has<Site>(well), 2 * Day);
    }

    [Fact]
    public void Loose_goods_go_to_the_store_that_has_less_than_its_part()
    {
        // Both stores are about equally far, and the first one has its part of the goal.
        var town = new SmallTown();
        var (full, empty) = (town.Building(BuildingType.Store, 10, 20, 0, (Good.Stone, 40)), town.Building(BuildingType.Store, 36, 20));
        Piles.Drop(town.World, SmallTown.At(24, 28), Good.Stone, 2);
        town.Person(24, 30);
        town.Until(() => town.World.All<Pile>().Count == 0 && town.World.All<Errand>().Count == 0, 1_500);
        Assert.Equal((40, 2), (town.Stored(full, Good.Stone), town.Stored(empty, Good.Stone)));
    }

    [Fact]
    public void The_cutters_stop_at_the_most_of_the_player()
    {
        var (town, camp, store) = SupplyTests.Forest(0);
        town.Order(new FixShelf(store.Id, Good.Wood, 30, 30));
        town.Run(Day);
        Assert.InRange(town.Total(Good.Wood), 30, 37);
        Assert.Equal(30, town.Stored(store, Good.Wood));
        Assert.Equal(SupplyLevel.Plenty, Supply.Of(town.World, Ownership.FirstCity, BuildingType.WoodCamp));

        // With the numbers of the city, they go on.
        town.Order(new FreeShelf(store.Id, Good.Wood));
        town.Run(Day);
        Assert.InRange(town.Total(Good.Wood), 40, 47);
        Assert.Empty(town.World.All<Shelves>());
        Assert.True(town.World.Has<Building>(camp));
    }

    [Fact]
    public void The_goal_of_the_city_is_the_sum_of_its_stores()
    {
        var (town, near, far) = TwoStores(0, 0);
        int Goal() => Supply.Goal(town.World, Ownership.FirstCity, Good.Stone);
        (int, int) Parts() => (ShelfRules.Of(town.World, near, Good.Stone).Least, ShelfRules.Of(town.World, far, Good.Stone).Least);
        Assert.Equal((40, (20, 20)), (Goal(), Parts()));

        // Another store keeps the rest, so the city does not want more in all.
        town.Order(new FixShelf(far.Id, Good.Stone, 30, 80));
        town.Run(1);
        Assert.Equal((40, (10, 30)), (Goal(), Parts()));
        town.Order(new FixShelf(far.Id, Good.Stone, 60, 80));
        town.Run(1);
        Assert.Equal((60, (0, 60)), (Goal(), Parts()));

        // When the player fixed all of them, only these numbers count.
        town.Order(new FixShelf(far.Id, Good.Stone, 5, 80, true));
        town.Run(1);
        Assert.Equal((10, (5, 5)), (Goal(), Parts()));
    }

    [Fact]
    public void No_number_of_the_player_leaves_the_homes_with_no_wood_for_the_winter()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8);
        var home = town.Building(BuildingType.Hut, 20, 20);
        town.World.Set(town.Settler(21, 24), new Terra.Sim.Homes.Resident(home.Id));
        town.Order(new FixShelf(store.Id, Good.Wood, 0, 0));
        town.Run(60);
        Assert.Equal(Terra.Sim.Homes.Pantry.LogsPerWinter, Supply.Goal(town.World, Ownership.FirstCity, Good.Wood));
    }

    [Fact]
    public void The_logs_in_the_homes_do_not_count_for_the_store_of_the_player()
    {
        var (town, _, store) = SupplyTests.Forest(0);
        var home = town.Building(BuildingType.Hut, 20, 20, 0, (Good.Wood, 6));
        town.World.Set(home, new Terra.Sim.Homes.Household(3, false, 10, false, false));
        town.World.Set(store, Shelves.None.With(Good.Wood, 6, 80));
        Assert.Equal(6 + Terra.Sim.Homes.Pantry.LogsPerWinter, Supply.Goal(town.World, Ownership.FirstCity, Good.Wood));
        Assert.NotEqual(SupplyLevel.Plenty, Supply.Of(town.World, Ownership.FirstCity, BuildingType.WoodCamp));
    }

    [Fact]
    public void A_small_most_leaves_room_for_one_batch_and_only_zero_stops_the_work()
    {
        var town = new SmallTown();
        var bakery = town.Building(BuildingType.Bakery, 20, 20, 0, (Good.Flour, 1), (Good.Water, 1), (Good.Wood, 1));
        town.World.Set(bakery, Shelves.None.With(Good.Bread, 0, 2));
        Assert.True(Storage.CanCraft(town.World, bakery));
        town.World.Set(bakery, Shelves.None.With(Good.Bread, 0, 0));
        Assert.False(Storage.CanCraft(town.World, bakery));
    }

    [Fact]
    public void A_workshop_stops_at_its_most_and_always_gets_the_goods_for_one_piece()
    {
        var town = new SmallTown();
        var mill = town.Building(BuildingType.Mill, 20, 20);
        town.Order(new FixShelf(mill.Id, Good.Flour, 0, 5));
        town.Order(new FixShelf(mill.Id, Good.Grain, 0, 0));
        town.Run(1);
        Assert.Equal((0, 5, 12), Numbers(Good.Flour));
        Assert.Equal((1, 1, 4), Numbers(Good.Grain));
        Assert.True(Storage.Wants(town.World, mill, Good.Grain));
        town.World.Set(mill, new Stock(Amounts.Of((Good.Grain, 1), (Good.Flour, 5))));
        Assert.False(Storage.CanCraft(town.World, mill));
        Assert.False(Storage.Wants(town.World, mill, Good.Grain));

        (int, int, int) Numbers(Good good)
        {
            var shelf = ShelfRules.Of(town.World, mill, good);
            return (shelf.Least, shelf.Most, shelf.Room);
        }
    }

    [Fact]
    public void A_wish_for_bread_keeps_the_kitchen_at_work()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8, 0, (Good.Bread, 40));
        town.Settler(20, 20);
        SupplyLevel Level(BuildingType type) => Supply.Of(town.World, Ownership.FirstCity, type);
        Assert.Equal((SupplyLevel.Plenty, SupplyLevel.Plenty), (Level(BuildingType.Bakery), Level(BuildingType.Farm)));
        town.Order(new FixShelf(store.Id, Good.Bread, 60, 80));
        town.Run(1);
        Assert.Equal((SupplyLevel.Fine, SupplyLevel.Fine), (Level(BuildingType.Bakery), Level(BuildingType.Farm)));
    }
}
