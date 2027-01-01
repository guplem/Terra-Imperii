using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Living;

// What a person does first when the body and the work both call.
public sealed class PriorityTests
{
    private static readonly Needs Fine = new(1000, 1000, 1000, 1000, 1000, Good.Bread);

    private static ErrandKind? Next(SmallTown town, Entity person)
    {
        town.World.Remove<Doing>(person);
        town.Run(1);
        return town.World.TryGet<Errand>(person, out var errand) ? errand.Kind : null;
    }

    [Fact]
    public void Hunger_waits_for_the_goods_in_the_hands_but_strong_thirst_does_not()
    {
        var town = new SmallTown(120);
        var store = town.Building(BuildingType.Store, 100, 60, 0, (Good.Bread, 10));
        town.Building(BuildingType.Well, 20, 60);
        var hungry = town.Settler(20, 64, needs: Fine with { Food = 200 });
        var thirsty = town.Settler(22, 64, needs: Fine with { Water = 151 });
        foreach (var person in new[] { hungry, thirsty })
        {
            town.World.Set(person, new Hands(Good.Stone, 1, Good.None));
            town.World.Set(person, new Errand(ErrandKind.Haul, store.Id, 0, Good.Stone, 1));
        }
        town.Run(NeedSystem.Interval + 10);
        Assert.Equal(ErrandKind.Haul, town.World.Get<Errand>(hungry).Kind);
        // The walk to the store takes minutes. The thirst stops it on the way.
        Assert.Equal(ErrandKind.Drink, town.World.Get<Errand>(thirsty).Kind);
        town.Until(() => town.Stored(store, Good.Stone) == 2, 3_000);
        Assert.Equal(2, town.Total(Good.Stone));
    }

    [Fact]
    public void Strong_thirst_ends_a_walk_that_the_player_asked_for_and_its_stay()
    {
        var town = new SmallTown(120);
        town.Building(BuildingType.Well, 20, 60);
        var person = town.Settler(20, 64, needs: Fine with { Water = 155 });
        town.Order(new Perform(person.Id, Act.WalkTo(SmallTown.At(110, 64))));
        town.Run(NeedSystem.Interval + 10);
        Assert.Equal(ErrandKind.Drink, town.World.Get<Errand>(person).Kind);
        Assert.False(town.World.Has<Stay>(person));
    }

    [Fact]
    public void A_person_far_from_water_goes_back_for_a_drink_earlier()
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.Well, 4, 100);
        var far = town.Settler(196, 100, needs: Fine with { Water = 440 });
        var near = town.Settler(10, 100, needs: Fine with { Water = 440 });
        town.Run(1);
        Assert.Equal(ErrandKind.Drink, town.World.Get<Errand>(far).Kind);
        Assert.False(town.World.TryGet<Errand>(near, out var errand) && errand.Kind == ErrandKind.Drink);
    }

    // The way to the far wood takes the first half of the night. Before, people started it at sunset and froze.
    [Fact]
    public void A_long_walk_to_work_ends_when_a_winter_night_comes()
    {
        var town = new SmallTown(120);
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        var home = town.Building(BuildingType.Hut, 20, 60, 0, (Good.Wood, 5));
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Clock.NightStart - 60);
        var (worker, sent) = (town.Settler(24, 70, needs: Fine with { Warmth = 600 }), town.Settler(26, 70, needs: Fine));
        foreach (var person in new[] { worker, sent })
        {
            town.World.Set(person, new Resident(home.Id));
        }
        town.World.Set(worker, new Errand(ErrandKind.Haul, home.Id, 0, Good.Stone, 1));
        Assert.Equal(Refusal.None, ActionRules.Start(town.World, worker, Act.WalkTo(SmallTown.At(110, 70))));
        town.Order(new Perform(sent.Id, Act.WalkTo(SmallTown.At(110, 72))));
        town.Run(60 + (Day / 15));
        Assert.Equal(ErrandKind.Sleep, town.World.Get<Errand>(worker).Kind);

        // The player sent the other one, and knows why.
        Assert.Equal(Deed.Walk, town.World.Get<Doing>(sent).Act.Deed);
    }

    [Fact]
    public void A_very_tired_person_sleeps_by_day_until_rested()
    {
        var town = new SmallTown();
        var person = town.Settler(20, 20, needs: Fine with { Sleep = 60 });
        town.Until(() => town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep, 60);
        town.Until(() => !town.World.Has<Errand>(person), Day / 2);
        Assert.InRange(town.NeedsOf(person).Sleep, 500, 560);
        Assert.False(Clock.IsNight(town.World.Now));
    }

    [Fact]
    public void Sleep_makes_less_thirst_and_a_small_child_gets_its_drink_from_the_family()
    {
        var town = new SmallTown();
        var (awake, asleep, infant) = (town.Settler(20, 20, needs: Fine), town.Settler(22, 20, needs: Fine with { Sleep = 500 }), town.Settler(24, 20, 2, Fine));
        foreach (var person in new[] { awake, asleep, infant })
        {
            town.World.Set(person, new Controlled());
        }
        ActionRules.Start(town.World, asleep, new Act(Deed.Sleep));
        town.Run(4 * NeedSystem.Interval);
        Assert.Equal((968, 984, 1000), (town.NeedsOf(awake).Water, town.NeedsOf(asleep).Water, town.NeedsOf(infant).Water));
    }

    [Fact]
    public void Hunger_hurts_children_and_old_people_more()
    {
        var town = new SmallTown();
        var (child, adult, old) = (Hungry(10), Hungry(40), Hungry(70));
        town.Run(10 * NeedSystem.Interval);
        Assert.Equal((900, 920, 900), (town.NeedsOf(child).Health, town.NeedsOf(adult).Health, town.NeedsOf(old).Health));

        Entity Hungry(int age) => town.Settler(20, 20, age, Fine with { Food = 0 });
    }

    [Theory]
    [InlineData(BuildingType.Store)]
    [InlineData(BuildingType.Hut)] // Both live there
    public void Two_hungry_people_do_not_walk_to_the_same_loaf(BuildingType place)
    {
        var town = new SmallTown();
        town.Building(place, 30, 30, 0, (Good.Bread, 1));
        town.Settler(20, 20, needs: Fine with { Food = 100 });
        town.Settler(22, 20, needs: Fine with { Food = 100 });
        town.Run(1);
        Assert.Single(town.World.All<Errand>());
    }

    [Fact]
    public void A_hungry_person_with_an_empty_pantry_brings_a_basket_home_for_the_family()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 40));
        var home = town.Building(BuildingType.Hut, 40, 40);
        // A nearer home would like the bread too.
        var other = town.Building(BuildingType.Hut, 30, 38);
        var person = town.Settler(28, 34, needs: Fine with { Food = 390 });
        var neighbor = town.Settler(30, 44, needs: Fine);
        town.World.Set(person, new Resident(home.Id));
        town.World.Set(neighbor, new Resident(other.Id));
        town.World.Set(neighbor, new Controlled());
        town.Until(() => town.Stored(home, Good.Bread) > 0, 800);
        // Four loaves of the twelve were the meal, and the home keeps four for one person.
        Assert.Equal((4, 0, 36), (town.Stored(home, Good.Bread), town.Stored(other, Good.Bread), town.Total(Good.Bread)));
    }

    [Fact]
    public void In_a_cold_home_somebody_gets_up_and_fetches_wood()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 30, 30);
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Clock.NightStart + (Day / 15));
        var person = town.Settler(31, 31, needs: Fine with { Warmth = 160 });
        town.World.Set(person, new Resident(home.Id));
        town.Until(() => town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Sleep, 200);
        town.Building(BuildingType.Store, 38, 30, 0, (Good.Wood, 9));
        town.Until(() => Hearth.IsLit(town.World, home), Day / 8);
        town.Until(() => town.NeedsOf(person).Warmth > 300, Day / 8);
        Assert.Equal(8, town.Total(Good.Wood));
    }

    [Fact]
    public void Only_one_of_the_family_gets_up_for_the_wood()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 30, 30);
        town.Building(BuildingType.Store, 44, 30, 0, (Good.Wood, 20));
        town.WaitUntil((3 * Calendar.TicksPerSeason) + Clock.NightStart + (Day / 15));
        for (var i = 0; i < 4; i++)
        {
            town.Settler(30 + i, 34, needs: Fine with { Warmth = 160 });
        }
        town.Until(
            () =>
            {
                Assert.InRange(town.World.All<Errand>().Count(item => item.Component.Kind == ErrandKind.Haul), 0, 1);
                return Hearth.IsLit(town.World, home);
            },
            800);
    }

    [Theory]
    [InlineData(10, 30, true)]
    [InlineData(10, 70, false)] // Too far from home
    [InlineData(6, 30, false)] // Too young
    public void A_child_brings_things_for_the_own_home_and_only_from_near_it(int age, int column, bool helps)
    {
        var town = new SmallTown(130);
        var home = town.Building(BuildingType.Hut, 20, 20);
        var store = town.Building(BuildingType.Store, 24, 28);
        town.World.Set(town.Settler(22, 26, age, Fine), new Resident(home.Id));
        Piles.Drop(town.World, SmallTown.At(column, 30), Good.Pot, 1);
        Piles.Drop(town.World, SmallTown.At(30, 34), Good.Stone, 1);
        town.Run(3_500);
        Assert.Equal((helps ? 1 : 0, 0), (town.Stored(home, Good.Pot), town.Stored(store, Good.Stone)));
    }

    [Fact]
    public void A_person_with_no_work_stays_near_the_own_home_and_not_near_the_closest_one()
    {
        var town = new SmallTown();
        var own = town.Building(BuildingType.Hut, 10, 10);
        town.Building(BuildingType.Hut, 50, 50);
        var person = town.Settler(50, 55, needs: Fine);
        town.World.Set(person, new Resident(own.Id));
        town.Run(2_000);
        Assert.True(Reach.Near(town.World.Get<Position>(person), SmallTown.At(11, 13), 20_000));
    }

    [Fact]
    public void An_empty_pantry_gets_its_bread_before_a_new_site_gets_its_wood()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30, 0, (Good.Bread, 20), (Good.Wood, 20));
        var home = town.Building(BuildingType.Hut, 50, 30);
        town.Site(BuildingType.Hut, 30, 40);
        town.World.Set(town.Settler(50, 36, needs: Fine), new Controlled());
        town.Run(1);
        var carrier = town.Carrier(store, 32, 36);
        Assert.Equal(ErrandKind.Haul, Next(town, carrier));
        Assert.Equal(home.Id, town.World.Get<Errand>(carrier).To);
    }

    [Fact]
    public void The_player_never_sends_a_person_to_eat_or_to_sleep()
    {
        var town = new SmallTown();
        var plot = town.World.Get<Farming.Field>(town.Farm(30, 30, 4)).Plot(0);
        var person = town.Settler(20, 20, needs: Fine);
        town.Order(new Send(person.Id, new(ErrandKind.Eat, plot.Id)));
        town.Order(new Send(person.Id, new(ErrandKind.Sleep, plot.Id)));
        town.Run(1);
        Assert.Equal([Refusal.Malformed, Refusal.Malformed], town.World.All<RefusedOrder>().Select(item => item.Component.Reason));
    }
}
