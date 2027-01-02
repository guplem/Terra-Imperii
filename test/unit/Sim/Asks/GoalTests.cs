using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Asks;

// The player sets one goal for a good of a place. People work until it is there, and the city sets all other goals.
public sealed class GoalTests
{
    private const int Day = Calendar.TicksPerDay;

    // A training ground makes three goods. One of them needs only wood, and one only wool.
    private static (SmallTown Town, Entity Ground, Entity Store) Yard(int wood = 40, int wool = 40, int people = 4)
    {
        var town = new SmallTown();
        var ground = town.Building(BuildingType.TrainingGround, 8, 8, 0, (Good.Spear, 0));
        var store = town.Building(BuildingType.Store, 24, 8, 0, (Good.Wood, wood), (Good.Wool, wool));
        for (var i = 0; i < people; i++)
        {
            town.World.Set(town.Person(20 + i, 20), new Job(ground.Id, true));
        }
        return (town, ground, store);
    }

    private static int GoalOf(SmallTown town, Entity place, Good good) => Goals.Of(town.World, place, good, ShelfRules.Of(town.World, place, good));

    private static void Set(SmallTown town, Entity place, Good good, int goal) => town.Order(Goals.Order(town.World, place, good, goal));

    [Fact]
    public void A_workshop_works_until_the_goal_is_there_and_replaces_what_goes_away()
    {
        var (town, ground, _) = Yard();
        Set(town, ground, Good.Spear, 6);
        town.Until(() => town.Stored(ground, Good.Spear) == 6, 4 * Day);
        town.Run(Day / 2);
        Assert.Equal((6, 6), (town.Stored(ground, Good.Spear), GoalOf(town, ground, Good.Spear)));

        Storage.Change(town.World, ground, Good.Spear, -1);
        town.Until(() => town.Stored(ground, Good.Spear) == 6, Day);
    }

    [Fact]
    public void A_goal_for_one_good_leaves_all_others_to_the_city()
    {
        var (town, ground, _) = Yard();
        Assert.Equal(4, GoalOf(town, ground, Good.Sling));
        Set(town, ground, Good.Spear, 1);
        town.Until(() => town.Stored(ground, Good.Sling) == 4, 3 * Day);
        Assert.Equal(1, town.Stored(ground, Good.Spear));
    }

    [Fact]
    public void A_goal_of_zero_stops_only_this_good()
    {
        var (town, ground, _) = Yard();
        Set(town, ground, Good.Spear, 0);
        town.Until(() => town.Stored(ground, Good.Sling) == 4, 3 * Day);
        Assert.Equal(0, town.Stored(ground, Good.Spear));
    }

    [Fact]
    public void What_has_no_materials_lets_the_next_good_go_first()
    {
        var (town, ground, store) = Yard(wood: 0);
        Set(town, ground, Good.Spear, 1);
        town.Until(() => town.Stored(ground, Good.Sling) == 1, Day);
        Storage.Change(town.World, store, Good.Wood, 1);
        town.Until(() => town.Stored(ground, Good.Spear) == 1, 2 * Day);
    }

    [Fact]
    public void Arms_in_the_hands_of_soldiers_count_for_the_goal()
    {
        var (town, ground, _) = Yard();
        Set(town, ground, Good.Spear, 2);
        town.Until(() => town.Stored(ground, Good.Spear) == 2, 2 * Day);
        var soldier = town.Puppet(30, 30);
        Storage.Change(town.World, ground, Good.Spear, -1);
        town.World.Set(soldier, Hands.Empty.With(Good.Spear, 1));
        town.Run(Day / 2);
        Assert.Equal(1, town.Stored(ground, Good.Spear));
        Assert.Equal(2, Goals.Ready(town.World, ground, ShelfRules.Of(town.World, ground, Good.Spear)));
    }

    [Fact]
    public void A_training_ground_of_the_city_only_replaces_the_arms_that_it_lost()
    {
        var (town, ground, _) = Yard();
        town.World.Set(ground, new Stock(Amounts.Of((Good.Spear, 4), (Good.Sling, 3), (Good.Shield, 4), (Good.Sword, 4))));
        town.Until(() => town.Stored(ground, Good.Sling) == 4, Day);
        town.Run(Day / 2);
        Assert.Equal(Amounts.Of((Good.Spear, 4), (Good.Sling, 4), (Good.Shield, 4), (Good.Sword, 4)), town.World.Get<Stock>(ground).Held);
        Assert.Equal(40, town.Total(Good.Wood));
    }

    [Fact]
    public void A_place_that_makes_nothing_calls_no_materials()
    {
        var (town, ground, _) = Yard();
        town.World.Set(ground, new Stock(Amounts.Of((Good.Spear, 4), (Good.Sling, 4), (Good.Shield, 4), (Good.Sword, 4))));
        town.Run(Day / 2);
        Assert.Equal((0, 0), (town.Stored(ground, Good.Wood), town.Stored(ground, Good.Wool)));
    }

    [Fact]
    public void The_batch_that_began_is_finished_after_a_new_goal()
    {
        var (town, ground, _) = Yard(people: 1, wool: 0);
        Set(town, ground, Good.Spear, 1);
        town.Until(() => town.World.TryGet<WorkDone>(ground, out var work) && work.Amount > 20_000, Day);
        town.Order(new FreeShelf(ground.Id, Good.Spear));
        town.Until(() => town.Stored(ground, Good.Spear) >= 1, Day / 4);
    }

    [Fact]
    public void People_bring_the_goal_to_a_far_store_from_another_one()
    {
        var town = new SmallTown();
        var (near, far) = (town.Building(BuildingType.Store, 8, 8, 0, (Good.Stone, 60)), town.Building(BuildingType.Store, 40, 40, 0, (Good.Stone, 5)));
        town.Carrier(far, 42, 42);
        Set(town, far, Good.Stone, 15);
        town.Until(() => town.Stored(far, Good.Stone) >= 15, 2 * Day);
        Assert.Equal(65, town.Total(Good.Stone));
        Assert.Equal(15, GoalOf(town, far, Good.Stone));
    }

    // To ask for a little more must never empty a store that has much more.
    [Fact]
    public void A_store_keeps_what_it_has_over_its_goal()
    {
        var town = new SmallTown();
        var (full, other) = (town.Building(BuildingType.Store, 8, 8, 0, (Good.Stone, 60)), town.Building(BuildingType.Store, 24, 8));
        town.Carrier(full, 12, 12);
        Set(town, full, Good.Stone, 25);
        town.World.Set(other, Shelves.None.With(Good.Stone, 0, 80));
        town.Run(Day);
        Assert.Equal(60, town.Stored(full, Good.Stone));
        Assert.Equal(ShelfRules.Of(town.World, full, Good.Stone).Room, Storage.Limit(town.World, full, Good.Stone));
    }

    [Fact]
    public void A_goal_of_zero_lets_a_store_take_none()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8);
        Set(town, store, Good.Stone, 0);
        town.Run(1);
        Assert.Equal((0, 0), (GoalOf(town, store, Good.Stone), Storage.Limit(town.World, store, Good.Stone)));
    }

    [Fact]
    public void People_take_a_job_where_the_player_set_a_goal()
    {
        var town = new SmallTown();
        var ground = town.Building(BuildingType.TrainingGround, 8, 8, 0, (Good.Wood, 4));
        for (var i = 0; i < 4; i++)
        {
            town.Person(20 + i, 20);
        }
        Set(town, ground, Good.Spear, 2);
        town.Until(() => town.Stored(ground, Good.Spear) == 2, 2 * Day);
    }

    [Fact]
    public void A_small_goal_stops_the_work_but_not_the_arms_that_come_back()
    {
        var (town, ground, _) = Yard();
        Storage.Change(town.World, ground, Good.Spear, 2);
        Set(town, ground, Good.Spear, 2);
        town.Run(1);
        Assert.Equal(0, AskRules.RoomToMake(town.World, ground, Good.Spear));
        Assert.Equal(10, Storage.Room(town.World, ground, Good.Spear));
    }

    [Fact]
    public void A_goal_without_materials_in_the_city_takes_nobody_from_other_work()
    {
        var (town, ground, store) = Yard(wool: 0);
        Set(town, ground, Good.Sling, 2);
        town.Run(1);
        Assert.False(AskRules.IsAsked(town.World, ground));
        Storage.Change(town.World, store, Good.Wool, 1);
        Assert.True(AskRules.IsAsked(town.World, ground));
    }

    [Fact]
    public void A_goal_of_the_ground_does_not_starve_the_armory()
    {
        var (town, ground, _) = Yard(wool: 0);
        var armory = town.Building(BuildingType.Armory, 24, 24);
        town.Carrier(armory, 26, 26);
        Set(town, ground, Good.Spear, 2);
        Set(town, armory, Good.Spear, 4);
        town.Until(() => town.Stored(armory, Good.Spear) == 4 && town.Stored(ground, Good.Spear) == 2, 5 * Day);
        town.Run(Day);
        Assert.Equal((2, 4), (town.Stored(ground, Good.Spear), town.Stored(armory, Good.Spear)));
    }

    [Fact]
    public void Somebody_brings_a_lost_spear_back_also_with_a_goal_of_the_player()
    {
        var (town, ground, _) = Yard();
        town.World.Set(ground, new Stock(Amounts.Of((Good.Spear, 3), (Good.Sling, 4), (Good.Shield, 4), (Good.Sword, 4))));
        Set(town, ground, Good.Spear, 4);
        var pile = town.World.Create();
        town.World.Set(pile, new Pile(Good.Spear, 1, 0));
        town.World.Set(pile, new Cell(26, 26).Center);
        town.Until(() => town.Stored(ground, Good.Spear) == 4, Day);
        Assert.Equal(40, town.Total(Good.Wood));
    }

    [Fact]
    public void Each_ground_works_for_its_own_goal()
    {
        var (town, ground, _) = Yard();
        town.World.Set(ground, new Stock(Amounts.Of((Good.Spear, 10))));
        Set(town, ground, Good.Spear, 10);
        town.Building(BuildingType.TrainingGround, 30, 30);
        town.Run(1);
        Assert.Equal((14, 0), (Storage.ArmsWanted(town.World, 0, Good.Spear), AskRules.RoomToMake(town.World, ground, Good.Spear)));
    }

    [Fact]
    public void The_arms_that_soldiers_took_from_the_armory_still_count()
    {
        var town = new SmallTown();
        town.Building(BuildingType.TrainingGround, 4, 4, 0, (Good.Spear, 4));
        var armory = town.Building(BuildingType.Armory, 24, 4, 0, (Good.Spear, 7));
        town.World.Set(town.Puppet(30, 30), Hands.Empty.With(Good.Spear, 1));
        Assert.Equal(8, Goals.Ready(town.World, armory, ShelfRules.Of(town.World, armory, Good.Spear)));
    }

    [Fact]
    public void An_armory_keeps_the_number_of_its_goal()
    {
        var town = new SmallTown();
        town.Building(BuildingType.TrainingGround, 4, 4, 0, (Good.Spear, 4), (Good.Sling, 4), (Good.Shield, 4));
        var armory = town.Building(BuildingType.Armory, 24, 4);
        Assert.Equal((8, 0), (GoalOf(town, armory, Good.Spear), GoalOf(town, armory, Good.HardenedSpear)));
        Set(town, armory, Good.Spear, 25);
        town.Run(1);
        Assert.Equal((25, 29), (GoalOf(town, armory, Good.Spear), Storage.ArmsWanted(town.World, 0, Good.Spear)));
    }
}
