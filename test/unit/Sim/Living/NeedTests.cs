using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Living;

// How a person serves the body, with no order from the player.
public sealed class NeedTests
{
    private static readonly Needs Hungry = Needs.Fresh with { Food = 100, Water = 1000 };

    [Fact]
    public void A_hungry_person_walks_to_the_store_and_eats_and_only_that_food_leaves_the_world()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 20), (Good.Grain, 5));
        var person = town.Settler(10, 10, needs: Hungry);
        town.Until(() => town.NeedsOf(person).Food > 600, 1_500);
        // Nobody lives here, so all other loaves stay in the store or in the hands.
        var eaten = 20 - town.Total(Good.Bread);
        Assert.InRange(eaten, 5, 6);
        Assert.Equal(5, town.Total(Good.Grain));
        Assert.Equal(Good.Bread, town.NeedsOf(person).LastMeal);
        Assert.True(town.Stored(store, Good.Bread) >= 14);
    }

    [Fact]
    public void Without_bread_a_person_eats_grain()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Grain, 5));
        var person = town.Settler(28, 36, needs: Hungry);
        town.Until(() => town.NeedsOf(person).Food > 500, 600);
        Assert.Equal(4, town.Total(Good.Grain));
        Assert.Equal(Good.Grain, town.NeedsOf(person).LastMeal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_thirsty_person_drinks_at_the_well_or_at_the_river(bool hasWell)
    {
        var town = new SmallTown(ground: (c, _) => c < 4 ? Ground.River : Ground.Grass);
        if (hasWell)
        {
            town.Building(BuildingType.Well, 34, 30);
        }
        var person = town.Settler(30, 30, needs: Needs.Fresh with { Water = 300 });
        town.Until(() => town.NeedsOf(person).Water > 900, 1_000);
        Assert.Equal(hasWell, Cell.Of(town.World.Get<Position>(person)).C > 20);
    }

    // The sea is salt water.
    [Fact]
    public void Nobody_drinks_from_the_sea_and_without_water_people_die_of_thirst()
    {
        var town = new SmallTown(ground: (c, _) => c < 4 ? Ground.Sea : Ground.Grass);
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 60));
        town.Settler(8, 30);
        town.Until(() => town.People() == 0, 2 * Day);
        Assert.Equal(1, CityLog.Of(town.World).DiedOfThirst);
    }

    [Fact]
    public void The_way_decides_which_well_is_near_and_not_the_straight_line()
    {
        // A wall of steep rock with one gap in the far south.
        var town = new SmallTown(height: (c, r) => c == 30 && r < 60 ? 60_000 : 5_000);
        town.Building(BuildingType.Well, 34, 10);
        var good = town.Building(BuildingType.Well, 14, 10);
        var person = town.Settler(26, 10, needs: Needs.Fresh with { Water = 300 });
        town.Until(() => town.World.Has<Errand>(person), 10);
        Assert.Equal(good.Id, town.World.Get<Errand>(person).To);
    }

    [Fact]
    public void A_person_sleeps_in_the_own_home_at_night_and_works_again_in_the_morning()
    {
        var (town, _) = Hamlet(2, 2, (Good.Bread, 60));
        var well = town.World.All<Building>().Single(item => item.Component.Type == BuildingType.Well).Entity;
        var worker = town.World.All<Needs>()[0].Entity;
        town.Order(new AssignJob(worker.Id, well.Id));

        // A new family can arrive in the night.
        Entity[] first = [.. town.World.All<Needs>().Select(item => item.Entity)];
        town.Run(Day * 11 / 12);
        foreach (var person in first)
        {
            Assert.Equal(Deed.Sleep, town.World.Get<Doing>(person).Act.Deed);
            Assert.True(town.IsIn(person, town.HomeOf(person)));
        }
        // A full well needs nobody.
        town.World.Set(well, new Stock(Amounts.Empty));
        town.Until(() => town.Stored(well, Good.Water) > 0, Day / 4);
    }

    [Fact]
    public void A_long_piece_of_work_stops_for_the_night()
    {
        var town = new SmallTown();
        var builder = town.Settler(28, 36);
        town.WaitUntil(Clock.NightStart - 600);
        town.World.Set(builder, town.NeedsOf(builder) with { Food = 1000, Water = 1000 });
        var site = town.Site(BuildingType.Temple, 30, 30);
        town.World.Set(site, new Stock(town.World.Get<Building>(site).Kind.Cost));
        town.Until(() => town.World.TryGet<Doing>(builder, out var doing) && doing.Act.Deed == Deed.Build, 590);
        town.Until(() => town.World.TryGet<Doing>(builder, out var doing) && doing.Act.Deed == Deed.Sleep, 900);
        Assert.True(town.World.Has<Site>(site));
    }

    [Fact]
    public void Nobody_takes_the_tool_to_bed()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 30, 30);
        town.Building(BuildingType.Hut, 40, 30);
        town.WaitUntil(Clock.NightStart + 300);
        var person = town.Settler(28, 38);
        town.World.Set(person, new Hands(Good.None, 0, Good.StoneAxe, camp.Id));
        town.World.Set(person, new Job(camp.Id, true));
        town.Until(() => town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep, 900);
        Assert.Equal(Hands.Empty, town.World.Get<Hands>(person));
        Assert.Equal(1, town.Stored(camp, Good.StoneAxe));
    }

    [Fact]
    public void Direct_control_does_not_stop_hunger_but_the_player_must_find_the_food()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 9));
        var me = town.Settler(30, 34, needs: Needs.Fresh with { Food = 160 });
        town.World.Set(me, new Controlled());
        town.Run(10 * NeedSystem.Interval);
        Assert.InRange(town.NeedsOf(me).Food, 100, 120);
        Assert.False(town.World.Has<Errand>(me));
        Assert.Equal(Refusal.HandsEmpty, ActionRules.Check(town.World, me, new Act(Deed.Eat, 0, Good.Bread, 3)));
        town.Do(me, Act.WalkTo(store));
        town.Do(me, Act.Take(store, Good.Bread, 3));
        town.Do(me, new Act(Deed.Eat, 0, Good.Bread, 3));
        Assert.True(town.NeedsOf(me).Food > 500);
        Assert.Equal(6, town.Total(Good.Bread));
    }

    [Theory]
    [InlineData(Deed.Eat, 0, Good.Stone, 1, Refusal.HandsEmpty)]
    [InlineData(Deed.Drink, 0, Good.None, 0, Refusal.NothingThere)]
    [InlineData(Deed.Drink, 999, Good.None, 0, Refusal.Gone)]
    [InlineData(Deed.Sleep, 999, Good.None, 0, Refusal.Gone)]
    [InlineData(Deed.Drink, 3, Good.None, 0, Refusal.WrongPlace)]
    [InlineData(Deed.Sleep, 3, Good.None, 0, Refusal.WrongPlace)]
    [InlineData(Deed.Sleep, 4, Good.None, 0, Refusal.WrongPlace)]
    [InlineData(Deed.Kindle, 0, Good.None, 0, Refusal.Gone)]
    [InlineData(Deed.Kindle, 4, Good.None, 0, Refusal.WrongPlace)]
    public void A_bad_order_for_the_body_is_refused_and_never_stops_the_game(Deed deed, int target, Good good, int amount, Refusal reason)
    {
        var town = new SmallTown();
        var me = town.Settler(30, 34, needs: Hungry);
        // 3 is a store beside the person, and 4 is a home far away.
        Assert.Equal((3, 4), (town.Building(BuildingType.Store, 30, 31).Id, town.Building(BuildingType.Hut, 50, 50).Id));
        var before = town.NeedsOf(me);
        town.World.Set(me, new Controlled());
        town.Order(new Perform(me.Id, new Act(deed, target, good, amount)));
        town.Run(1);
        Assert.Equal(reason, town.World.All<RefusedOrder>().Single().Component.Reason);
        Assert.Equal(before, town.NeedsOf(me));
    }

    [Fact]
    public void In_winter_people_burn_the_wood_of_the_home_and_stay_warm()
    {
        var (town, _) = Hamlet(1, 1, (Good.Bread, 80), (Good.Wood, 20));
        town.WaitUntil((3 * Calendar.TicksPerSeason) - 10);
        Assert.Equal(20, town.Total(Good.Wood));
        // Autumn is the time to fill the wood store of the home.
        var home = town.World.All<Household>().Single().Entity;
        Assert.Equal(Pantry.WinterLogs, town.Stored(home, Good.Wood));
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Day - 10);
        Assert.InRange(town.Total(Good.Wood), 12, 18);
        Assert.All(town.World.All<Needs>(), item => Assert.True(item.Component.Warmth > 600, $"{item}"));
        Assert.True(Hearth.IsLit(town.World, home));
    }

    [Fact]
    public void A_family_that_comes_home_together_burns_one_log_and_not_one_for_each_person()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 20, 0, (Good.Wood, 6));
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Clock.NightStart + 300);
        for (var i = 0; i < 4; i++)
        {
            town.World.Set(town.Settler(20 + i, 23), new Resident(home.Id));
        }
        town.Run(600);
        Assert.Equal(5, town.World.Get<Stock>(home).Held[Good.Wood]);
    }

    [Fact]
    public void Without_wood_the_winter_kills_the_weak_and_not_before_the_night()
    {
        var (town, _) = Hamlet(1, 2, (Good.Bread, 200));
        var (woman, man) = (town.World.All<Needs>()[0].Entity, town.World.All<Needs>()[1].Entity);
        town.World.Set(woman, town.World.Get<Citizen>(woman) with { Fitness = 15 });
        town.World.Set(man, town.World.Get<Citizen>(man) with { Fitness = 80 });
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Clock.NightStart);
        Assert.Equal(0, CityLog.Of(town.World).DiedOfCold);
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Day);
        Assert.False(town.World.Has<Needs>(woman));
        Assert.True(town.World.Has<Needs>(man));
        Assert.True(CityLog.Of(town.World).DiedOfCold > 0);
    }

    [Fact]
    public void Nothing_grows_in_winter_and_nobody_sows()
    {
        var town = new SmallTown();
        var farm = town.Farm(30, 30, 6);
        var plot = town.World.Get<Farming.Field>(farm).Plot(0);
        town.WaitUntil((3 * Calendar.TicksPerSeason) - 100);
        town.World.Set(plot, town.World.Get<Farming.Plot>(plot) with { SownAt = town.World.Now });
        town.WaitUntil(Calendar.TicksPerYear - 100);
        var farmer = town.Person(30, 34);
        town.World.Set(farmer, new Job(farm.Id, true));
        town.World.Set(farmer, town.World.Get<Position>(new(plot.Id + 1)));
        Assert.Equal(Refusal.NotReady, ActionRules.Check(town.World, farmer, Act.Work(Deed.Sow, new(plot.Id + 1))));
        for (var i = 0; i < 90; i++)
        {
            town.Run(1);
            Assert.False(town.World.Has<Errand>(farmer));
        }
        Assert.InRange(town.World.Get<Farming.Plot>(plot).Growth(town.World), 10, 40);
        Assert.Equal(5, town.World.All<Farming.Plot>().Count(item => item.Component.IsBare));
        town.Run(400);
        Assert.True(town.World.All<Farming.Plot>().Count(item => item.Component.IsBare) < 5);
    }

    [Fact]
    public void A_led_person_sleeps_until_the_body_is_fresh_or_the_player_walks()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 20);
        var person = town.Settler(20, 26, needs: Needs.Fresh with { Sleep = 300 });
        town.World.Set(person, new Controlled());
        town.World.Set(person, new Resident(home.Id));
        town.World.Set(person, Reach.Spot(town.World.Get<Building>(home), person));
        town.Order(new Perform(person.Id, new(Deed.Sleep, home.Id)));
        town.Run(700);
        Assert.Equal(Deed.Sleep, town.World.Get<Doing>(person).Act.Deed);
        Assert.True(town.NeedsOf(person).Sleep > 450);
        town.Order(new Perform(person.Id, Act.StrideTo(town.World.Get<Position>(person))));
        town.Run(2);
        Assert.False(town.World.Has<Doing>(person));
        town.World.Set(person, Needs.Fresh with { Sleep = 990 });
        town.Order(new Perform(person.Id, new(Deed.Sleep, home.Id)));
        town.Run(250);
        Assert.False(town.World.Has<Doing>(person));
    }

    [Fact]
    public void The_check_uses_the_place_where_the_person_will_be()
    {
        var town = new SmallTown();
        var well = town.Building(BuildingType.Well, 40, 40);
        var person = town.Settler(10, 10);
        var drink = new Act(Deed.Drink, well.Id);
        Assert.Equal(Refusal.TooFar, ActionRules.Check(town.World, person, drink));
        Assert.Equal(Refusal.None, ActionRules.Check(town.World, person, drink, town.World.Get<Building>(well).Entrance.Center));
    }
}
