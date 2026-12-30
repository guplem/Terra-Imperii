using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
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
}
