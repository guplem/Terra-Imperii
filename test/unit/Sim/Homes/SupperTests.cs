using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Homes;

/// <summary>The keeper cooks at the fire, and the family sits together and eats it warm.</summary>
public sealed class SupperTests
{
    private const int Evening = Clock.NightStart - 1_500;
    private const int Winter = 3 * Calendar.TicksPerSeason;

    // A couple with a child of eight years, and food in their home. It begins some time before the sunset.
    private static (SmallTown Town, Entity Home, Entity[] Family) Family(long from = Evening, params (Good, int)[] goods)
    {
        var (town, store) = Hamlet(1, 0, goods);
        town.WaitUntil(from);
        var parents = town.Couple(28, 35);
        Entity[] family = [parents.Woman, parents.Man, town.Child(30, 35, 8, parents)];
        foreach (var person in family)
        {
            town.World.Set(person, Needs.Fresh with { Food = 480 });
        }
        town.Run(101 - (int)(town.World.Now % 100));
        var home = Home(town);
        town.World.Set(home, new Stock(Amounts.Of((Good.Bread, 12), (Good.Berries, 3), (Good.Wood, 6))));
        Assert.NotEqual(default, store);
        return (town, home, family);
    }

    private static Entity Home(SmallTown town) => town.World.All<Household>()[0].Entity;

    private static long Food(SmallTown town) => GoodKinds.Foods.Sum(food => (long)town.Total(food) * Needs.FoodIn(food));

    [Fact]
    public void The_keeper_fetches_water_and_cooks_and_the_family_eats_together()
    {
        var (town, home, family) = Family();
        var world = town.World;
        var keeper = world.Get<Keeper>(home).Person;
        var (hadJar, together) = (false, 0);
        var before = Food(town);
        town.Until(() =>
        {
            hadJar |= world.Get<Hands>(new(keeper)).Load == Good.Water;
            return town.Stored(home, Good.Stew) > 0;
        }, 2_500);
        Assert.True(hadJar);
        Assert.Equal(0, town.Stored(home, Good.Water));

        // The same food is in the pot, and not more.
        Assert.Equal(before, Food(town));
        town.Until(() =>
        {
            var eating = family.Count(one => world.TryGet<Doing>(one, out var doing) && doing.Act is { Deed: Deed.Eat, Good: Good.Stew } && town.IsIn(one, home.Id));
            together = Math.Max(together, eating);
            return family.All(one => world.Has<WarmMeal>(one));
        }, 2_500);
        Assert.Equal(3, together);
        Assert.All(family, one => Assert.InRange(town.NeedsOf(one).Food, 800, Needs.Full));
        town.Run(MoodSystem.Interval);
        Assert.All(family, one => Assert.Contains(new MoodReason(MoodCause.WarmMeal, Supper.Mood), Mood.Of(world, one).Reasons.Items));
        Assert.Equal(2, Table.Foods(world, home));
    }

    [Fact]
    public void The_meal_is_hot_once_in_an_evening_and_the_rest_is_cold_food_later()
    {
        var (town, home, family) = Family();
        var world = town.World;
        town.Until(() => town.Stored(home, Good.Stew) > 0, 2_500);
        var cooked = world.Get<Supper>(home).Cooked;
        town.WaitUntil(Day - 1);
        Assert.Equal(cooked, world.Get<Supper>(home).Cooked);
        world.Set(home, new Stock(Amounts.Of((Good.Stew, 6))));
        world.Set(family[0], town.NeedsOf(family[0]) with { Food = 300 });
        world.Remove<WarmMeal>(family[0]);
        town.Until(() => town.NeedsOf(family[0]).Food > 600, 1_500);
        Assert.False(world.Has<WarmMeal>(family[0]));
        Assert.Equal(world.Get<Supper>(home).Main, town.NeedsOf(family[0]).LastMeal);
    }

    [Theory]
    [InlineData(Good.Water)]
    [InlineData(Good.Wood)]
    [InlineData(Good.Bread)]
    public void A_home_that_lacks_something_eats_as_before(Good lacks)
    {
        var (town, home, family) = Family(Winter + Evening, (Good.Bread, 40));
        var world = town.World;
        world.Set(home, new Stock(Amounts.Of((Good.Bread, lacks == Good.Bread ? 0 : 12), (Good.Wood, lacks == Good.Wood ? 0 : 6))));
        if (lacks == Good.Water)
        {
            world.Destroy(world.All<Building>().Single(item => item.Component.Role == Role.Water).Entity);
            town.World.Set(home, world.Get<Household>(home) with { WaterMetres = int.MaxValue });
        }
        town.WaitUntil(Winter + Clock.NightStart + 1_500);

        // The keeper can fetch the bread in time. What nobody brings is missing in the evening.
        Assert.True(lacks == Good.Bread || town.Total(Good.Stew) == 0);
        Assert.All(family, one => Assert.InRange(town.NeedsOf(one).Food, 600, Needs.Full));
    }

    [Fact]
    public void Nobody_dies_in_winter_when_the_player_takes_the_keeper_away()
    {
        var (town, home, family) = Family(Winter + Evening, (Good.Bread, 200), (Good.Wood, 60));
        var world = town.World;
        world.Set(home, new Stock(world.Get<Stock>(home).Held.With(Good.Water, 1)));
        var keeper = new Entity(world.Get<Keeper>(home).Person);
        town.Until(() => world.TryGet<Errand>(keeper, out var errand) && errand.Kind == ErrandKind.Cook, 2_000);
        world.Set(keeper, new Controlled());
        town.WaitUntil(Winter + Clock.NightStart + 1_500);
        Assert.All(family.Where(one => one != keeper), one => Assert.InRange(town.NeedsOf(one).Food, 500, Needs.Full));
        town.WaitUntil(Winter + (2 * Day));
        Assert.All(family.Where(one => one != keeper), one => Assert.InRange(town.NeedsOf(one).Health, 900, Needs.Full));
    }

    [Fact]
    public void In_winter_a_keeper_with_a_job_brings_the_jar_after_a_drink_of_the_afternoon()
    {
        var (town, home, family) = Family(Winter + 3_300, (Good.Bread, 60), (Good.Wood, 30));
        var world = town.World;
        var place = town.Building(BuildingType.Mill, 42, 40, 0, (Good.Grain, 3));
        foreach (var one in family.Take(2))
        {
            world.Set(one, new Job(place.Id, true));
            world.Set(one, town.NeedsOf(one) with { Food = 600, Water = 450 });
        }
        town.Until(() => town.Stored(home, Good.Water) == 1, 2_500);
        Assert.InRange(Clock.TimeOfDay(world.Now), 3_300, Clock.NightStart);
        town.Until(() => family.All(one => world.Has<WarmMeal>(one)), 5_000);
        Assert.InRange(Clock.TimeOfDay(world.Now), Clock.NightStart, Clock.NightStart + 1_500);
        Assert.True(Hearth.IsLit(world, home));
    }

    [Fact]
    public void Nothing_is_lost_when_the_home_goes_away_with_the_meal_in_it()
    {
        var (town, home, _) = Family(Evening, (Good.Bread, 20));
        var world = town.World;
        town.Until(() => town.Stored(home, Good.Stew) > 0, 2_500);
        var (bowls, bread) = (town.Total(Good.Stew), town.Total(Good.Bread));
        foreach (var (person, _) in world.All<Needs>())
        {
            world.Destroy(person);
        }
        town.Order(new Demolish(home.Id));
        var builder = town.Person(30, 36);
        town.Until(() => !world.Has<Building>(home), 6_000);
        Assert.NotEqual(default, builder);
        Assert.Equal((bowls, bread), (town.Total(Good.Stew), town.Total(Good.Bread)));

        // A hungry person finds it at the door.
        var guest = town.Settler(24, 36, needs: Needs.Fresh with { Food = 200 });
        world.All<Stock>().ToList().ForEach(item => world.Set(item.Entity, Stock.Empty));
        foreach (var (pile, lies) in world.All<Pile>())
        {
            if (lies.Good != Good.Stew)
            {
                world.Destroy(pile);
            }
        }
        town.Until(() => town.NeedsOf(guest).Food > 500, 2_000);
    }

    [Fact]
    public void A_game_that_is_saved_in_the_middle_of_a_meal_goes_on_in_the_same_way()
    {
        var (town, home, _) = Family();
        town.Until(() => town.Stored(home, Good.Stew) > 0 && town.World.All<Doing>().Any(item => item.Component.Act is { Deed: Deed.Eat, Good: Good.Stew }), 3_000);
        var copy = SaveFile.Read(Saves.SaveTests.Written(town.World), GameRules.Systems());
        town.Run(600);
        for (var i = 0; i < 600; i++)
        {
            copy.Tick();
        }
        Assert.Equal(town.World.StateHash(), copy.StateHash());
    }

    [Fact]
    public void Somebody_with_a_job_keeps_working_until_the_evening_and_then_cooks()
    {
        var (town, home, family) = Family();
        var world = town.World;
        var place = town.Building(BuildingType.Mill, 42, 40, 0, (Good.Grain, 3));
        foreach (var one in family.Take(2))
        {
            world.Set(one, new Job(place.Id, true));
        }
        town.Until(() => world.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Cook), 3_000);
        Assert.InRange(Clock.TimeOfDay(world.Now), Clock.NightStart, Clock.NightStart + 400);
        town.Until(() => family.All(one => world.Has<WarmMeal>(one)), 2_500);
        Assert.True(town.Stored(home, Good.Bread) < 12);
    }
}
