using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class PlacementTests
{
    private static SmallTown Mixed() => new(
        ground: (c, r) => c < 6 ? Ground.River : r > 50 ? Ground.Stone : r < 8 ? Ground.Sand : Ground.Grass,
        height: (c, r) => c > 50 ? 5_000 + ((c - 50) * 900) : 5_000);

    [Theory]
    [InlineData(BuildingType.Hut, 20, 20, Refusal.None)]
    [InlineData(BuildingType.Hut, 62, 20, Refusal.OutsideTheMap)]
    [InlineData(BuildingType.Hut, 4, 20, Refusal.Water)]
    [InlineData(BuildingType.Hut, 54, 20, Refusal.TooSteep)]
    [InlineData(BuildingType.Quarry, 20, 20, Refusal.NeedsStone)]
    [InlineData(BuildingType.Quarry, 20, 54, Refusal.None)]
    [InlineData(BuildingType.Hut, 29, 29, Refusal.SomethingInTheWay)]
    [InlineData(BuildingType.Hut, 30, 36, Refusal.BlocksAnEntrance)]
    [InlineData(BuildingType.Hut, 30, 27, Refusal.NoWayIn)]
    [InlineData(BuildingType.Hut, 39, 39, Refusal.None)]
    [InlineData(BuildingType.Hut, 44, 39, Refusal.GoodsInTheWay)]
    public void A_place_that_does_not_fit_gets_a_clear_reason(BuildingType type, int c, int r, Refusal reason)
    {
        var town = Mixed();
        town.Building(BuildingType.Store, 30, 30);
        town.Tree(40, 40);
        Piles.Drop(town.World, SmallTown.At(45, 40), Good.Wood, 1);
        Assert.Equal(reason, Placement.Check(town.World, new(type, c, r, 0), Ownership.FirstCity));
    }

    [Fact]
    public void A_refused_order_stays_for_a_moment_with_its_reason_and_changes_nothing()
    {
        var town = Mixed();
        var order = new PlaceBuilding(BuildingType.Hut, 4, 20, 0);
        town.Order(order);
        town.Run(1);
        Assert.Equal(new RefusedOrder(0, order, Refusal.Water), town.World.All<RefusedOrder>().Single().Component);
        Assert.Empty(town.World.All<Building>());
        town.Run(60);
        Assert.Empty(town.World.All<RefusedOrder>());
    }

    [Fact]
    public void A_field_follows_the_land_and_has_the_cells_that_were_asked()
    {
        var town = Mixed();
        var farm = new Building(BuildingType.Farm, 10, 12, 0);
        var field = Farms.Suggest(town.World, farm, 60);
        Assert.Equal(60, field.Count);
        Assert.Equal(Refusal.None, Farms.Check(town.World, farm, field, Ownership.FirstCity));
        Assert.All(field, cell => Assert.True(cell.C >= 6 && cell.R >= 7));
        town.Know(BuildingType.Farm);
        town.Order(new PlaceFarm(10, 12, 0, field));
        town.Run(1);
        Assert.Equal(60, town.World.All<Plot>().Count);
        Assert.Equal(Refusal.SomethingInTheWay, Placement.Check(town.World, new(BuildingType.Hut, field[30].C, field[30].R, 0), Ownership.FirstCity));
    }

    // The rules refuse a field in two parts, so a city that asked for this one asked again for ever.
    [Fact]
    public void A_field_is_in_one_part_also_when_trees_stand_before_the_door()
    {
        var town = Mixed();
        var farm = new Building(BuildingType.Farm, 20, 16, 0);
        for (var i = 1; i < 14; i++)
        {
            town.Tree(farm.Entrance.C, farm.Entrance.R + i);
        }
        var field = Farms.Suggest(town.World, farm, 40);
        Assert.Equal((40, Refusal.None), (field.Count, Farms.Check(town.World, farm, field, Ownership.FirstCity)));
    }

    [Fact]
    public void A_field_grows_along_the_line_that_the_player_draws()
    {
        var town = Mixed();
        var farm = new Building(BuildingType.Farm, 20, 16, 0);
        var field = Farms.Suggest(town.World, farm, 40, new Cell(35, 21));
        Assert.Equal(Refusal.None, Farms.Check(town.World, farm, field, Ownership.FirstCity));
        Assert.Contains(new Cell(35, 21), field);
        Assert.All(field, cell => Assert.InRange(cell.R, 18, 24));
    }

    [Fact]
    public void A_field_that_does_not_fit_gets_a_clear_reason()
    {
        var town = Mixed();
        var farm = new Building(BuildingType.Farm, 20, 16, 0);
        Refusal Check(params Cell[] cells) => Farms.Check(town.World, farm, new(cells), Ownership.FirstCity);
        Assert.Equal(Refusal.TooLarge, Check());
        Assert.Equal(Refusal.FieldInParts, Check(new Cell(28, 20), new Cell(31, 20)));
        Assert.Equal(Refusal.TooFarFromTheFarm, Check(new Cell(45, 20)));
        Assert.Equal(Refusal.NotFertile, Check(new Cell(20, 6)));
        Assert.Equal(Refusal.SomethingInTheWay, Check(new Cell(20, 20)));
    }

    [Fact]
    public void Crops_grow_faster_on_fertile_ground()
    {
        var (good, poor) = (new Plot(1, 90, 0), new Plot(1, 30, 0));
        const int almostADay = Calendar.TicksPerDay * 17 / 20;
        Assert.Equal(PlotStage.Ripe, good.Stage(almostADay, Climate.Wet));
        Assert.True(poor.Growth(almostADay, Climate.Wet) < 400);
        Assert.Equal(PlotStage.Bare, new Plot(1, 90, -1).Stage(almostADay, Climate.Wet));
    }

    [Fact]
    public void A_cancelled_site_leaves_its_goods_on_the_ground()
    {
        var town = new SmallTown();
        var site = town.Site(BuildingType.Mill, 20, 20);
        town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 3), (Good.Stone, 2))));
        town.Order(new CancelSite(site.Id));
        town.Run(1);
        Assert.Empty(town.World.All<Building>());
        Assert.Equal((3, 2), (town.Total(Good.Wood), town.Total(Good.Stone)));
    }

    [Theory]
    [InlineData(BuildingType.Well, Refusal.BlocksAnEntrance)]
    [InlineData(BuildingType.Road, Refusal.None)]
    public void A_building_cannot_take_the_last_way_to_an_entrance(BuildingType type, Refusal expected)
    {
        // The hut looks north into a passage of one cell. The entrance is 31,29 and its last way out is 31,28.
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 30, 30, 2);
        town.Building(BuildingType.Hut, 28, 27, 1);
        town.Building(BuildingType.Hut, 32, 27, 3);
        Assert.Equal(expected, Placement.Check(town.World, new(type, 31, 28, 2), Ownership.FirstCity));
    }

    [Fact]
    public void A_building_cannot_open_into_a_closed_yard()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Hut, 28, 27, 1);
        town.Building(BuildingType.Hut, 32, 27, 3);
        town.Building(BuildingType.Well, 31, 28, 2);
        Assert.Equal(Refusal.NoWayIn, Placement.Check(town.World, new(BuildingType.Hut, 30, 30, 2), Ownership.FirstCity));
    }
}
