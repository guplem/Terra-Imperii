using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Asks;

// The player asks a place to make or to bring goods.
public sealed class AskTests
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
            town.World.Set(town.Person(20 + i, 20), new Job(ground.Id, true, true));
        }
        return (town, ground, store);
    }

    private static AskLine? Line(SmallTown town, Entity place, int number = 0) => AskRules.Of(town.World, place).ElementAtOrDefault(number);

    [Fact]
    public void A_place_with_several_recipes_makes_the_number_that_the_player_asked_for_and_then_the_next_line()
    {
        var (town, ground, _) = Yard();
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Once, 8));
        town.Order(new AskFor(ground.Id, Good.Sling, AskForm.Once, 2));
        town.Run(1);
        Assert.Equal(new AskLine(Good.Spear, AskForm.Once, 8, 0), Line(town, ground));

        // The second line may work while the wood for the first one is on the way.
        town.Until(() => Line(town, ground) is { Good: Good.Spear, Done: 3 }, 2 * Day);
        Assert.Equal(3, town.Stored(ground, Good.Spear));
        town.Until(() => Line(town, ground) == null, 2 * Day);
        Assert.Equal((8, 2), (town.Stored(ground, Good.Spear), town.Stored(ground, Good.Sling)));
        Assert.Equal(40, town.Total(Good.Wood) + 8);
    }

    [Fact]
    public void A_line_without_its_materials_lets_the_next_one_go_first()
    {
        var (town, ground, store) = Yard(wood: 0);
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Once, 1));
        town.Order(new AskFor(ground.Id, Good.Sling, AskForm.Once, 1));
        town.Until(() => town.Stored(ground, Good.Sling) == 1, Day);
        Assert.Equal((Good.Spear, AskWait.Materials), (Line(town, ground)!.Good, AskRules.WaitOf(town.World, ground, Line(town, ground)!)));

        Storage.Change(town.World, store, Good.Wood, 1);
        town.Until(() => town.Stored(ground, Good.Spear) == 1, 2 * Day);
    }

    [Fact]
    public void Always_goes_on_until_the_place_is_full_and_says_so()
    {
        var (town, ground, _) = Yard();
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Always, 0));
        var most = Storage.Capacity(town.World, ground, Good.Spear);
        town.Until(() => town.Stored(ground, Good.Spear) == most, 6 * Day);
        town.Run(200);
        Assert.Equal((most, AskWait.Full), (town.Stored(ground, Good.Spear), AskRules.WaitOf(town.World, ground, Line(town, ground)!)));

        Storage.Change(town.World, ground, Good.Spear, -1);
        town.Until(() => town.Stored(ground, Good.Spear) == most, Day);
    }

    [Fact]
    public void Keep_is_the_most_of_the_shelf_and_no_second_number()
    {
        var (town, ground, _) = Yard();
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Keep, 6));
        town.Until(() => town.Stored(ground, Good.Spear) == 6, 4 * Day);
        town.Run(Day / 2);
        Assert.Equal((6, 6), (town.Stored(ground, Good.Spear), ShelfRules.Of(town.World, ground, Good.Spear).Most));

        town.Order(new StopAsking(ground.Id, Good.Spear, false));
        town.Run(1);
        Assert.False(ShelfRules.Of(town.World, ground, Good.Spear).IsOwn);
        Assert.Empty(AskRules.Of(town.World, ground));
    }

    [Fact]
    public void Arms_in_the_hands_of_soldiers_keep_their_place()
    {
        var (town, ground, _) = Yard();
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Keep, 2));
        town.Until(() => town.Stored(ground, Good.Spear) == 2, 2 * Day);
        var soldier = town.Puppet(30, 30);
        Storage.Change(town.World, ground, Good.Spear, -1);
        town.World.Set(soldier, Hands.Empty.With(Good.Spear, 1));
        town.Run(Day / 2);
        Assert.Equal(1, town.Stored(ground, Good.Spear));
    }

    [Fact]
    public void Without_a_list_a_training_ground_only_replaces_the_arms_that_the_city_lost()
    {
        var (town, ground, _) = Yard();
        town.World.Set(ground, new Stock(Amounts.Of((Good.Spear, 4), (Good.Sling, 3), (Good.Shield, 4), (Good.Sword, 4))));
        town.Until(() => town.Stored(ground, Good.Sling) == 4, Day);
        town.Run(Day / 2);
        Assert.All(GoodKinds.All.Where(GoodKinds.IsArm), arm => Assert.Equal(4, town.Stored(ground, arm)));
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
    public void The_batch_that_began_is_finished_after_a_new_order()
    {
        var (town, ground, _) = Yard(people: 1);
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Once, 1));
        town.Until(() => town.World.TryGet<WorkDone>(ground, out var work) && work.Amount > 20_000, Day);
        town.Order(new StopAsking(ground.Id, Good.Spear, false));
        town.Order(new AskFor(ground.Id, Good.Sling, AskForm.Once, 1));
        town.Until(() => town.Stored(ground, Good.Sling) == 1, Day);
        Assert.Equal(1, town.Stored(ground, Good.Spear));
    }

    [Fact]
    public void Carriers_bring_the_number_that_the_player_asked_for_to_a_far_store()
    {
        var town = new SmallTown();
        var (near, far) = (town.Building(BuildingType.Store, 8, 8, 0, (Good.Stone, 30)), town.Building(BuildingType.Store, 40, 40, 0, (Good.Stone, 5)));
        town.Person(20, 20);
        town.Person(21, 20);
        town.Order(new AskFor(far.Id, Good.Stone, AskForm.Bring, 10));
        town.Until(() => town.Stored(far, Good.Stone) == 9, 2 * Day);
        Assert.Equal(new AskLine(Good.Stone, AskForm.Bring, 10, 4), Line(town, far));

        town.Until(() => Line(town, far) == null, 2 * Day);
        town.Run(1_000);
        Assert.Equal((20, 15), (town.Stored(near, Good.Stone), town.Stored(far, Good.Stone)));
    }

    [Fact]
    public void A_site_gets_what_the_player_asked_for_before_the_other_sites()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 8, 8, 0, (Good.Stone, 6));
        var (first, second) = (town.Site(BuildingType.Well, 14, 20), town.Site(BuildingType.Well, 44, 44));
        town.Person(12, 20);
        town.Order(new AskFor(second.Id, Good.Stone, AskForm.Bring, 6));
        town.Until(() => !town.World.Has<Site>(second), 3 * Day);
        Assert.True(town.World.Has<Site>(first));
        Assert.Empty(AskRules.Of(town.World, second));
    }

    [Fact]
    public void A_place_has_at_most_six_lines_and_one_for_each_good()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 8, 8);
        Good[] goods = [Good.Wood, Good.Stone, Good.Grain, Good.Flour, Good.Bread, Good.Straw, Good.StoneAxe];
        foreach (var good in goods.Append(Good.Wood))
        {
            town.Order(new AskFor(store.Id, good, AskForm.Bring, 5));
        }
        town.Run(1);
        Assert.Equal(goods.Take(AskRules.MostLines), AskRules.Of(town.World, store).Select(line => line.Good));
        Assert.Equal(Refusal.ListFull, Assert.Single(town.World.All<RefusedOrder>()).Component.Reason);
    }

    [Fact]
    public void Another_city_asks_only_its_own_places()
    {
        var (town, ground, store) = Yard();
        town.World.Set(ground, new Owner(7));
        OrderSystem.Give(town.World, new AskFor(ground.Id, Good.Spear, AskForm.Once, 2), city: 7);
        OrderSystem.Give(town.World, new AskFor(store.Id, Good.Stone, AskForm.Bring, 2), city: 7);
        town.Run(1);
        Assert.Equal(2, Line(town, ground)?.Amount);
        Assert.Empty(AskRules.Of(town.World, store));
    }

    [Fact]
    public void People_take_a_job_where_the_player_asked_for_work()
    {
        var town = new SmallTown();
        var ground = town.Building(BuildingType.TrainingGround, 8, 8, 0, (Good.Wood, 4));
        for (var i = 0; i < 4; i++)
        {
            town.Person(20 + i, 20);
        }
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Once, 2));
        town.Until(() => town.Stored(ground, Good.Spear) == 2, 2 * Day);
        Assert.Equal(2, town.Total(Good.Spear));
    }

    [Fact]
    public void A_small_number_stops_the_work_but_not_the_arms_that_come_back()
    {
        var (town, ground, _) = Yard();
        Storage.Change(town.World, ground, Good.Spear, 2);
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Keep, 2));
        town.Run(1);
        Assert.Equal(0, AskRules.RoomToMake(town.World, ground, Good.Spear));
        Assert.Equal(10, Storage.Room(town.World, ground, Good.Spear));
    }

    [Fact]
    public void An_order_without_materials_in_the_city_takes_nobody_from_other_work()
    {
        var (town, ground, store) = Yard(wool: 0);
        town.Order(new AskFor(ground.Id, Good.Sling, AskForm.Once, 2));
        town.Run(1);
        Assert.False(AskRules.IsAsked(town.World, ground));
        Storage.Change(town.World, store, Good.Wool, 1);
        Assert.True(AskRules.IsAsked(town.World, ground));
    }

    [Fact]
    public void A_building_that_the_player_keeps_after_all_has_its_lines()
    {
        var (town, ground, _) = Yard(people: 0);
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Keep, 3));
        town.Order(new Demolish(ground.Id));
        town.Run(30);
        Assert.True(town.World.Has<Demolition>(ground));
        town.Order(new CancelSite(ground.Id));
        town.Run(30);
        Assert.Equal((AskForm.Keep, 3), (Line(town, ground)!.Form, ShelfRules.Of(town.World, ground, Good.Spear).Most));
    }

    [Fact]
    public void The_line_that_keeps_a_number_goes_away_when_the_city_sets_the_number_again()
    {
        var (town, ground, _) = Yard();
        town.Order(new AskFor(ground.Id, Good.Spear, AskForm.Keep, 2));
        town.Order(new FreeShelf(ground.Id, Good.Spear));
        town.Run(1);
        Assert.Null(Line(town, ground));
    }
}
