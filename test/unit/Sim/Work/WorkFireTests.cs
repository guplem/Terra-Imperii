using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.History;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Work;

public sealed class WorkFireTests
{
    private static readonly (Good, int)[] Dough = [(Good.Flour, 4), (Good.Water, 4)];

    [Fact]
    public void An_oven_bakes_only_with_a_log_on_the_fire()
    {
        var town = new SmallTown();
        var oven = town.Building(BuildingType.Oven, 20, 20, 0, Dough);
        Assert.False(Storage.CanCraft(town.World, oven));
        Assert.True(WorkFire.LacksWood(town.World, oven));

        town.World.Set(oven, new Stock(Amounts.Of([.. Dough, (Good.Wood, 1)])));
        var baker = town.Puppet(20, 20);
        town.Do(baker, new Act(Deed.Enter, oven.Id));
        town.Do(baker, Act.Work(Deed.Bake, oven));
        Assert.Equal((0, 8), (town.Stored(oven, Good.Wood), town.Stored(oven, Good.Bread)));
        Assert.True(Hearth.IsLit(town.World, oven));
        Assert.Equal(1, GoodsLog.Of(town.World).Used[Good.Wood]);

        // The same log still burns, so the next loaves need no other one.
        town.Do(baker, Act.Work(Deed.Bake, oven));
        Assert.Equal(16, town.Stored(oven, Good.Bread));
        town.Run(town.World.Get<Building>(oven).Kind.LogTicks);
        Assert.Equal(Refusal.NotReady, ActionRules.Check(town.World, baker, Act.Work(Deed.Bake, oven)));
    }

    [Fact]
    public void Carriers_bring_logs_to_a_fire_but_not_while_the_homes_lack_wood_for_the_winter()
    {
        var town = new SmallTown();
        var oven = town.Building(BuildingType.Oven, 20, 20);
        Assert.True(Storage.Wants(town.World, oven, Good.Wood));
        Assert.Equal(WorkFire.Logs, Storage.Room(town.World, oven, Good.Wood));

        var home = town.Building(BuildingType.Hut, 30, 30);
        town.World.Set(home, new Household(4, false, 10, false, false));
        town.World.Set(oven, new Stock(Amounts.Of((Good.Wood, 2))));
        Assert.True(Storage.Wants(town.World, oven, Good.Wood));
        Assert.False(Storage.Offers(town.World, oven, Good.Wood));

        // In autumn, the homes get the next logs. In winter, they also get the ones of the oven.
        var autumn = new SmallTown();
        autumn.Run(2 * Calendar.TicksPerSeason);
        var cold = autumn.Building(BuildingType.Oven, 20, 20, 0, [.. Dough, (Good.Wood, 2)]);
        var hut = autumn.Building(BuildingType.Hut, 30, 30);
        autumn.World.Set(hut, new Household(4, false, 10, false, false));
        Assert.False(Storage.Wants(autumn.World, cold, Good.Wood));
        Assert.True(Storage.CanCraft(autumn.World, cold));
        autumn.Run(Calendar.TicksPerSeason);
        autumn.World.Set(hut, new Household(4, false, 10, false, false));
        autumn.World.Set(cold, new Stock(Amounts.Of([.. Dough, (Good.Wood, 2)])));
        Assert.True(Storage.Offers(autumn.World, cold, Good.Wood));
        Assert.False(Storage.CanCraft(autumn.World, cold));
    }

    [Fact]
    public void The_city_keeps_wood_for_all_its_fires()
    {
        var town = new SmallTown();
        var before = Supply.Usual(town.World, Ownership.FirstCity, Good.Wood);
        town.Building(BuildingType.Oven, 20, 20);
        Assert.Equal(before + WorkFire.LogsPerDay, Supply.Usual(town.World, Ownership.FirstCity, Good.Wood));
    }

    // Many logs in the next home keep nobody warm here. The sum of the whole city said that nothing is missing.
    [Theory]
    [InlineData(BuildingType.Oven, Good.Flour)]
    [InlineData(BuildingType.Potter, Good.Clay)]
    [InlineData(BuildingType.Bakery, Good.Flour)]
    public void In_winter_a_cold_home_gets_the_logs_of_a_fire_also_when_other_homes_have_plenty(BuildingType type, Good good)
    {
        var town = new SmallTown();
        town.Run(3 * Calendar.TicksPerSeason);
        var fire = town.Building(type, 20, 20, 0, (good, 4), (Good.Water, 4), (Good.Wood, 3));
        var homes = Enumerable.Range(0, 3).Select(i => (Logs: i < 2 ? Pantry.WinterLogs : 0, i)).Select(home => town.Building(BuildingType.Hut, 30 + (10 * home.i), 30, 0, (Good.Wood, home.Logs), (Good.Bread, 6))).ToArray();
        for (var i = 0; i < 9; i++)
        {
            var person = town.Settler(30 + (10 * (i / 3)), 38);
            town.World.Set(person, new Resident(homes[i / 3].Id));
        }
        town.Run(5);
        Assert.True(WorkFire.LacksWood(town.World, fire));
        Assert.True(Storage.Offers(town.World, fire, Good.Wood));
        town.Until(() => town.Stored(homes[2], Good.Wood) > 0 || Hearth.IsLit(town.World, homes[2]), 1_500);
    }

    // Small villages froze: a clay pit that nobody waited for had its person, and the wood had only one cutter.
    [Fact]
    public void While_the_homes_lack_wood_for_the_winter_the_second_cutter_comes_before_the_clay_and_the_cold_oven()
    {
        var town = new SmallTown(ground: (_, r) => r > 50 ? Ground.Clay : Ground.Grass, zones: (_, r) => r > 50 ? (1, 50) : (0, 0));
        town.Deposit(1, 1_000, Good.Clay);
        for (var i = 0; i < 30; i++)
        {
            town.Tree(44 + (i % 6 * 2), 4 + (i / 6 * 2));
        }
        var camp = town.Building(BuildingType.ChoppingPlace, 40, 14);
        var pit = town.Building(BuildingType.ClayPit, 20, 54);
        var oven = town.Building(BuildingType.Oven, 6, 20, 0, Dough);
        var store = town.Building(BuildingType.Store, 6, 40, 0, (Good.Bread, 60));
        town.Run(2 * Calendar.TicksPerSeason);
        var home = town.Building(BuildingType.Hut, 20, 30);
        for (var i = 0; i < 3; i++)
        {
            town.World.Set(town.Settler(18 + i, 38), new Resident(home.Id));
        }
        town.Run(20);
        Assert.Equal((2, 0, 0), (Workers(camp), Workers(pit), Workers(oven)));

        // The cold comes before each importance. Only a person whom the player sends goes there now.
        town.Order(new ChooseImportance(BuildingType.ClayPit, Importance.High));
        town.Run(200);
        Assert.Equal((2, 0), (Workers(camp), Workers(pit)));
        town.Order(new ChooseImportance(BuildingType.ClayPit, Importance.Normal));

        // With enough wood, each place gets its first person again.
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 60), (Good.Wood, 60))));
        town.Until(() => Workers(pit) == 1, 200);

        int Workers(Entity place) => HireSystem.Workers(town.World, place).Count;
    }
}
