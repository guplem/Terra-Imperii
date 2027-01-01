using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Work.SupplyTests;

namespace Terra.Sim.Tests.Work;

// The logs for the winter, for the sites and for the shelf.
public sealed class WoodSupplyTests
{
    private const int Day = Calendar.TicksPerDay;

    [Fact]
    public void An_unimportant_camp_still_brings_the_wood_of_the_homes()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 10, 10);
        town.Order(new ChooseImportance(BuildingType.WoodCamp, Importance.Low));
        town.Run(1);
        void AddHomes(int count, int row)
        {
            for (var i = 0; i < count; i++)
            {
                town.World.Set(town.Building(BuildingType.Hut, 5 + (i * 6), row), new Household(4, false, 0, false, false));
            }
        }
        SupplyLevel With(int logs)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Wood, logs))));
            return Supply.Of(town.World, Ownership.FirstCity, BuildingType.WoodCamp);
        }
        AddHomes(3, 20);
        Assert.Equal(SupplyLevel.Fine, With(55));
        Assert.Equal(Importance.Low, Supply.ImportanceNow(town.World, Ownership.FirstCity, BuildingType.WoodCamp));
        _ = With(44);
        Assert.Equal(Importance.Normal, Supply.ImportanceNow(town.World, Ownership.FirstCity, BuildingType.WoodCamp));
        Assert.Equal(SupplyLevel.Plenty, With(85));

        // A full shelf is no excuse in autumn, while the homes still miss logs.
        while (Clock.SeasonOf(town.World.Now) != Season.Autumn)
        {
            town.World.Tick();
        }
        AddHomes(10, 30);
        AddHomes(10, 40);
        Assert.Equal(SupplyLevel.Low, With(Storage.Limit(town.World, store, Good.Wood)));
    }

    // In spring nobody asks for the logs of the winter yet. So fewer logs lie outside.
    [Fact]
    public void From_summer_on_a_full_shelf_stops_the_camps_only_when_the_homes_and_the_sites_have_their_logs()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 80));
        var homes = Enumerable.Range(0, 6).Select(i => town.Building(BuildingType.Hut, 5 + (i % 10 * 6), 20 + (i / 10 * 10))).ToArray();
        void Live() => Array.ForEach(homes, home => town.World.Set(home, new Household(4, false, 0, false, false)));
        SupplyLevel Now() => Supply.Of(town.World, Ownership.FirstCity, BuildingType.WoodCamp);
        Live();
        Assert.Equal(SupplyLevel.Plenty, Now());
        town.WaitUntil(Calendar.TicksPerSeason);
        Live();
        Assert.Equal(SupplyLevel.Fine, Now());

        // The homes miss two logs, and then a tree with more of them falls.
        Piles.Drop(town.World, SmallTown.At(12, 18), Good.Wood, 8);
        Assert.Equal(SupplyLevel.Fine, Now());
        Fells.Start(town.World, town.Tree(50, 50), SmallTown.At(50, 49), Ownership.FirstCity);
        Assert.Equal(SupplyLevel.Plenty, Now());
        town.Site(BuildingType.Hut, 40, 40);
        Assert.Equal(SupplyLevel.Fine, Now());
        Assert.Equal(80, town.Stored(store, Good.Wood));
    }

    // Nobody can carry the logs away then, so they lie beside the camp. The site is behind a river, so it takes none.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void In_summer_the_cutters_bring_the_logs_that_the_homes_miss_also_when_the_shelf_is_full(bool hasFarSite)
    {
        var (town, _, store) = Forest(80);
        if (hasFarSite)
        {
            town.Site(BuildingType.Hut, 40, 56);
        }
        town.WaitUntil(Calendar.TicksPerSeason);
        town.World.Set(store, new Stock(Amounts.Of((Good.Wood, 80), (Good.Bread, 80))));
        for (var i = 0; i < 6; i++)
        {
            var home = town.Building(BuildingType.Hut, 2 + (i % 10 * 6), 4 + (i / 10 * 8));
            town.World.Set(town.Settler(30 + (i % 10), 24 + (i / 10)), new Resident(home.Id));
        }
        town.Run(Day / 2);
        Assert.Equal(80, town.Stored(store, Good.Wood));
        Assert.InRange(town.Total(Good.Wood), 90, 110);
    }

    // Four logs lie beside the camp, and four homes miss more. In autumn the homes themselves take them.
    [Theory]
    [InlineData("store")]
    [InlineData("site")]
    [InlineData("home")]
    public void A_cutter_carries_the_logs_beside_the_camp_before_the_next_tree_when_somebody_takes_them(string taker)
    {
        var town = new SmallTown();
        town.WaitUntil(taker == "home" ? 2 * Day : Day);
        var camp = town.Building(BuildingType.WoodCamp, 20, 20, 0, (Good.StoneAxe, 3));
        town.Tree(20, 30);
        Piles.Drop(town.World, SmallTown.At(26, 20), Good.Wood, 4);
        for (var i = 0; i < 4; i++)
        {
            // These people do nothing on their own, so the cutter is the only one who can carry.
            var person = town.Puppet(10 + (i * 10), 6);
            town.World.Set(person, new Resident(town.Building(BuildingType.Hut, 8 + (i * 10), 8).Id));
        }
        if (taker == "store")
        {
            town.Building(BuildingType.Store, 40, 40);
        }
        else if (taker == "site")
        {
            town.Site(BuildingType.Hut, 40, 40);
        }
        var cutter = town.Person(24, 24);
        town.World.Set(cutter, new Job(camp.Id, true));
        town.Until(() => town.World.Has<Errand>(cutter), 20);
        Assert.Equal(4, town.World.All<Household>().Count);
        Assert.Equal(ErrandKind.Haul, town.World.Get<Errand>(cutter).Kind);
    }

    // There is no shelf, and no home asks for its logs yet. So the stack of the camp is all that the city has.
    [Fact]
    public void A_city_without_a_store_fills_only_the_stack_of_the_camp_in_spring()
    {
        var (town, _, store) = Forest(0);
        town.World.Destroy(store);
        town.Order(new ChooseImportance(BuildingType.WoodCamp, Importance.High));
        town.Run(Day / 2);
        Assert.InRange(town.Total(Good.Wood), 26, 40);
    }

    [Fact]
    public void The_logs_of_a_tree_that_falls_count_already()
    {
        var (town, _, _) = Forest(37);
        Assert.Equal(SupplyLevel.Fine, Supply.Of(town.World, Ownership.FirstCity, BuildingType.WoodCamp));
        Fells.Start(town.World, town.World.All<Tree>()[0].Entity, SmallTown.At(38, 45), Ownership.FirstCity);
        Assert.Equal(SupplyLevel.Plenty, Supply.Of(town.World, Ownership.FirstCity, BuildingType.WoodCamp));
    }
}
