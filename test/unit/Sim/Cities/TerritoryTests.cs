using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Cities;

public sealed class TerritoryTests
{
    private readonly SmallTown _town = new();
    private readonly Territory _territory = new();

    [Fact]
    public void A_building_holds_the_land_around_it_and_a_road_holds_none()
    {
        _town.Building(BuildingType.Hut, 20, 20);
        _town.Building(BuildingType.Road, 50, 50);
        Assert.Equal(0, _territory.At(_town.World, new(30, 20)));
        Assert.Null(_territory.At(_town.World, new(45, 20)));
        Assert.Null(_territory.At(_town.World, new(50, 50)));
        Assert.Null(_territory.At(_town.World, new(-1, 900)));
    }

    [Fact]
    public void The_first_building_keeps_the_land_until_it_is_gone()
    {
        var city = _town.City(20, 20);
        var first = _town.Building(BuildingType.Hut, 20, 20).For(_town, city);
        var guest = _town.Building(BuildingType.Quarry, 28, 20);
        var road = _town.Building(BuildingType.Road, 24, 28);
        Assert.Equal(city, _territory.At(_town.World, new(28, 20)));
        Assert.Equal(city, _territory.Host(_town.World, guest));
        Assert.Null(_territory.Host(_town.World, first));
        Assert.Null(_territory.Host(_town.World, road));
        _town.World.Destroy(first);
        Assert.Null(_territory.Host(_town.World, guest));
        Assert.Equal(0, _territory.At(_town.World, new(28, 20)));
    }

    [Fact]
    public void A_house_that_replaces_a_hut_keeps_the_old_claim_to_the_land()
    {
        var city = _town.City(40, 30);
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        _town.Building(BuildingType.Hut, 32, 20).For(_town, city);
        _town.Building(BuildingType.Store, 14, 34, 0, (Good.Wood, 20), (Good.Stone, 20), (Good.Bricks, 20));
        _town.Person(20, 30);
        _town.Know(BuildingType.BrickHouse);
        _town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        _town.Until(() => !_town.World.Has<Building>(hut), 6_000);
        Assert.Equal(0, _territory.At(_town.World, new(27, 20)));
        Assert.Null(_territory.Host(_town.World, _town.World.All<Site>()[0].Entity));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_woodcutter_leaves_the_trees_of_a_neighbor_unless_the_camp_is_on_that_land(bool isGuest)
    {
        var city = _town.City(40, 30);
        _town.Building(BuildingType.Hut, 40, 30).For(_town, city);
        var (c, r) = isGuest ? (32, 38) : (10, 30);
        _town.Building(BuildingType.WoodCamp, c, r);
        _town.Building(BuildingType.Store, 4, 40, 0, (Good.StoneAxe, 3), (Good.StonePick, 3), (Good.StoneFieldTools, 3));
        var tree = _town.Tree(36, 34);
        for (var i = 0; i < 3; i++)
        {
            _town.Person(18 + i, 42);
        }
        _town.Run(3_000);
        Assert.Equal(!isGuest, _town.World.Has<Tree>(tree));
        Assert.Equal(isGuest, Grievances.Of(_town.World, city, Ownership.FirstCity).Any(item => item.Grievance.Cause == GrievanceCause.Trees));
    }

    [Theory]
    [InlineData(40, 30, Zone.Center)]
    [InlineData(60, 30, Zone.East)]
    [InlineData(20, 30, Zone.West)]
    [InlineData(40, 5, Zone.North)]
    [InlineData(40, 60, Zone.South)]
    [InlineData(60, 50, Zone.SouthEast)]
    [InlineData(20, 10, Zone.NorthWest)]
    [InlineData(60, 10, Zone.NorthEast)]
    [InlineData(20, 50, Zone.SouthWest)]
    public void Each_place_is_in_one_zone_of_the_city(int c, int r, Zone zone) =>
        Assert.Equal(zone, Grievances.ZoneOf(_town.World, _town.City(40, 30), SmallTown.At(c, r)));
}
