using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Sim.Tests.Cities.Planning;

// A building destroys the grass below it for ever, and nobody makes straw.
public sealed class StrawTests
{
    private static Plans Huts(bool climbs = true) => new() { Wishes = [new Wish(Want.Beds, 10)], WoodReserve = 0, Climbs = climbs };

    private static Building? Hut(SmallTown town, Plans plans) => CityPlannerTests.Decide(town, plans).OfType<PlaceBuilding>().SingleOrDefault() is { } order
        ? new(order.Type, order.Column, order.Row, order.Turn) { Slant = order.Slant } : null;

    private static SmallTown Town(int straw) => Neighbors.Two([(Good.Wood, 60), (Good.Straw, straw)], []).Town;

    private static void Sow(SmallTown town, IEnumerable<Cell> cells)
    {
        foreach (var cell in cells)
        {
            town.Wild(WildType.HighGrass, cell.C, cell.R);
        }
    }

    [Fact]
    public void A_city_builds_beside_the_grass_on_its_best_place()
    {
        var town = Town(6);
        var best = Hut(town, Huts())!;
        town.World.All<PendingOrder>().ToList().ForEach(item => town.World.Destroy(item.Entity));
        Sow(town, best.Cells());

        // An old version does not look at the grass.
        Assert.Equal(best, Hut(town, Huts(climbs: false)));
        town.World.All<PendingOrder>().ToList().ForEach(item => town.World.Destroy(item.Entity));
        Assert.DoesNotContain(Hut(town, Huts())!.Cells(), best.Cells().Contains);
    }

    [Fact]
    public void The_last_grass_is_no_place_for_a_building()
    {
        var town = Town(6);

        // Tufts in a wide net: each place near the city lies on one.
        var net = Enumerable.Range(0, 40).SelectMany(c => Enumerable.Range(0, 55).Select(r => new Cell(1 + (c * 2), r * 2))).ToArray();
        Sow(town, net);
        Assert.NotNull(Hut(town, Huts()));
        foreach (var (tuft, _) in town.World.All<Wild>().ToArray()[6..])
        {
            town.World.Destroy(tuft);
        }
        town.World.All<PendingOrder>().ToList().ForEach(item => town.World.Destroy(item.Entity));
        var left = town.World.All<Wild>().Select(item => Cell.Of(town.World.Get<Position>(item.Entity))).ToArray();
        Assert.DoesNotContain(Hut(town, Huts())!.Cells(), left.Contains);
    }

    // A site with no straw would stop the other work, perhaps for years.
    [Theory]
    [InlineData(0, false, false)]
    [InlineData(6, false, true)]
    [InlineData(0, true, true)]
    public void With_no_grass_on_the_land_a_hut_begins_only_with_straw_in_the_store(int straw, bool hasGrass, bool begins)
    {
        var town = Town(straw);
        if (hasGrass)
        {
            town.Wild(WildType.Reeds, 60, 90);
        }
        Assert.Equal(begins, Hut(town, Huts()) is not null);
    }

    // The new building is wider than the old one, and the rest of its ground can be the last grass.
    [Theory]
    [InlineData(BuildingType.Hut, BuildingType.TimberHouse)]
    [InlineData(BuildingType.Shrine, BuildingType.TimberTemple)]
    [InlineData(BuildingType.Oven, BuildingType.Bakery)]
    public void A_better_building_in_the_same_place_also_leaves_the_last_grass(BuildingType old, BuildingType better)
    {
        var town = Neighbors.Two([(Good.Wood, 90), (Good.Stone, 60), (Good.Bricks, 90), (Good.Clay, 60), (Good.Straw, 40), (Good.Bread, 80)], []).Town;
        town.KnowsAll(Ownership.FirstCity);
        town.Building(BuildingType.Quarry, 60, 20);
        town.Building(BuildingType.Kiln, 60, 30);
        town.Building(BuildingType.ClayPit, 60, 40);
        town.Building(BuildingType.WoodCamp, 30, 60);
        town.Tree(40, 70);
        var place = town.Building(old, 40, 40);
        if (old == BuildingType.Oven)
        {
            town.Building(BuildingType.Oven, 40, 56);
        }
        Plans plans = new() { Wishes = old == BuildingType.Hut ? [new Wish(Want.BetterHome, 10)] : [], WoodReserve = 0, BetterHomesFrom = 1, Climbs = true, MoreBeds = 10 };
        bool Replaces() => CityPlannerTests.Decide(town, plans, mostBeds: 5).OfType<Replace>().Any(order => order.Building == place.Id);
        Assert.True(Replaces());
        var next = Demolishing.Successor(town.World, town.World.Get<Building>(place), new(better));
        var ground = next.Cells().Except(town.World.Get<Building>(place).Cells()).Take(6).ToArray();
        Sow(town, ground);
        Assert.False(Replaces());
        Sow(town, Enumerable.Range(0, 6).Select(i => new Cell(50 + i, 70)));
        Assert.True(Replaces());
    }

    [Fact]
    public void A_larger_farm_also_leaves_the_last_grass_that_its_field_would_cover()
    {
        var town = Neighbors.Two([(Good.Wood, 90), (Good.Stone, 60), (Good.Bricks, 90), (Good.Clay, 60), (Good.Straw, 40), (Good.Bread, 80)], []).Town;
        town.KnowsAll(Ownership.FirstCity);
        town.Building(BuildingType.Quarry, 60, 20);
        town.Building(BuildingType.Kiln, 60, 30);
        town.Building(BuildingType.ClayPit, 60, 40);
        town.Building(BuildingType.WoodCamp, 30, 60);
        town.Tree(40, 70);
        var old = town.Farm(40, 40, 20);
        town.Farm(20, 84, 20);
        Replace? Change() => CityPlannerTests.Decide(town, new() { Wishes = [], WoodReserve = 0, Climbs = true }).OfType<Replace>().SingleOrDefault(order => order.Building == old.Id);
        var better = Change();
        Assert.NotNull(better);
        var next = Demolishing.Successor(town.World, town.World.Get<Building>(old), new(better.Type));
        Sow(town, FarmChange.NewPlots(town.World, old, next, Ownership.FirstCity).Take(6));
        Assert.Null(Change());
        Sow(town, Enumerable.Range(0, 6).Select(i => new Cell(50 + i, 70)));
        Assert.NotNull(Change());
    }

    [Fact]
    public void A_canal_goes_around_the_last_grass()
    {
        var town = new SmallTown(80, (c, _) => c < 4 ? Ground.River : Ground.Grass, climate: new(20, 10, 20, 20, 0, 1));
        town.Building(BuildingType.Store, 62, 60, 0);
        town.Settler(60, 45);
        town.Farm(50, 30, 40);
        CellList Dug() => Assert.Single(CityPlannerTests.Decide(town, new() { Wishes = [], WoodReserve = 0, Climbs = true }).OfType<PlaceCanal>()).Cells;
        var straight = Dug();
        var grass = straight.Skip(straight.Count / 2).Take(3).ToArray();
        Sow(town, grass);
        Assert.Empty(Dug().Intersect(grass));
        Sow(town, Enumerable.Range(0, 7).Select(i => new Cell(50 + i, 70)));
        Assert.Equal(straight, Dug());
    }
}
