using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Xunit;

namespace Terra.Sim.Tests.Achievements;

public sealed class WinterWoodTests
{
    private static Progress Now(World world) => AchievementKinds.Of(Achievement.WinterWood).Look(world);

    private static bool IsEarned(World world) => Earned.Has(world, Achievement.WinterWood);

    private static Entity Building(World world, BuildingType type)
    {
        var building = world.Create();
        world.Set(building, new Building(type, 0, 0, 0));
        world.Set(building, Stock.Empty);
        return building;
    }

    // Some homes, a store with this wood and one person, and nobody who burns it.
    private static (World World, Entity Store) Homes(int logs, int homes = 2)
    {
        var world = new World(1, [new AchievementSystem()]);
        world.Set(world.Create(), new Citizen(Sex.Female, 0, 50, 50, 50));
        for (var i = 0; i < homes; i++)
        {
            world.Set(Building(world, BuildingType.Hut), new Household(3, false, 1000, false, false));
        }
        var store = Building(world, BuildingType.Store);
        world.Set(store, new Stock(Amounts.Of((Good.Wood, logs))));
        return (world, store);
    }

    private static void WaitUntil(World world, long tick)
    {
        while (world.Now < tick)
        {
            world.Tick();
        }
    }

    // The third autumn counts as well as the first one, so a hard year never closes the branch.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void The_wood_for_the_winter_counts_in_each_autumn_and_never_the_logs_that_a_site_still_takes(int year)
    {
        var (world, store) = Homes(0);
        var autumn = ((year - 1) * Calendar.TicksPerYear) + ((long)Season.Autumn * Calendar.TicksPerYear / 4);
        WaitUntil(world, autumn - 1);
        world.Set(store, new Stock(Amounts.Of((Good.Wood, 30))));
        var need = Pantry.MissingWinterLogs(world) + Pantry.SafeLogs(world);

        // All of it is there, but only the autumn prepares the winter.
        Assert.Equal(new Progress(30, need, false), Now(world));
        Assert.False(IsEarned(world));
        var site = Building(world, BuildingType.WoodCamp);
        world.Set(site, new Site(0));
        world.Set(store, new Stock(Amounts.Of((Good.Wood, need))));
        WaitUntil(world, autumn);
        WaitUntil(world, world.Now + AchievementSystem.Interval);
        Assert.False(IsEarned(world));

        // The number is the one of the notice.
        var (has, needs, isTime) = Now(world);
        Assert.Equal((Pantry.MissingWinterLogs(world), true), (needs - has, isTime));
        world.Destroy(site);
        WaitUntil(world, world.Now + AchievementSystem.Interval);
        Assert.True(IsEarned(world));
        world.Set(store, Stock.Empty);
        WaitUntil(world, world.Now + AchievementSystem.Interval);
        Assert.True(IsEarned(world));
    }

    // In winter the homes need less each hour, so on its last evening each city would have enough.
    [Fact]
    public void The_wood_that_is_left_in_winter_brings_nothing()
    {
        var (world, _) = Homes(5);
        WaitUntil(world, Calendar.TicksPerYear - 1);
        Assert.True(Pantry.MissingWinterLogs(world) <= 0);
        Assert.Equal(new Progress(5, Pantry.WholeWinter(2), false), Now(world));
        Assert.False(IsEarned(world));
    }

    [Fact]
    public void A_city_with_no_home_has_no_winter_to_prepare_for()
    {
        var (world, _) = Homes(40, homes: 0);
        WaitUntil(world, ((long)Season.Autumn * Calendar.TicksPerYear / 4) + AchievementSystem.Interval);
        Assert.False(IsEarned(world));
        Assert.True(Now(world).Needs > 0);
    }
}
