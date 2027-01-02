using System.Numerics;
using Terra.Play.Build;
using Terra.Play.Roads;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Roads;

public sealed class RoadCityTests
{
    private readonly SmallTown _town = new();
    private readonly RoadCity _city;

    public RoadCityTests() => _city = new(_town.World);

    private static Vector2 Middle(Cell cell) => new((cell.C * 2) + 1, (cell.R * 2) + 1);

    private Draft Place(Cell from, Cell to)
    {
        var draft = Draft.Road(_town.World, from, to);
        foreach (var cell in draft.Cells.Except(draft.Bad))
        {
            _town.Site(BuildingType.Road, cell.C, cell.R);
        }
        return draft;
    }

    // The player sees the curve before the click.
    [Fact]
    public void The_preview_has_the_shape_of_the_road_that_comes()
    {
        Place(new(10, 10), new(25, 10));
        _city.Follow();
        var draft = Draft.Road(_town.World, new(26, 10), new(40, 24));
        var preview = _city.With(draft.Cells);
        Place(new(26, 10), new(40, 24));
        _city.Follow();
        Assert.All(draft.Cells, cell => Assert.Equal(_city.Shape.At(cell), preview.At(cell)));
    }

    [Fact]
    public void A_road_keeps_its_shape_while_its_cells_become_ready()
    {
        Place(new(10, 10), new(25, 25));
        Assert.True(_city.Follow());
        var before = _city.Shape;
        var site = _town.World.All<Site>()[5].Entity;
        _town.World.Remove<Site>(site);
        Assert.True(_city.Follow());
        Assert.Same(before, _city.Shape);
        Assert.Single(_city.Ready);
        Assert.False(_city.Follow());
    }

    [Fact]
    public void A_house_far_away_changes_no_road()
    {
        Place(new(10, 10), new(25, 25));
        _city.Follow();
        _town.Building(BuildingType.Hut, 45, 45);
        Assert.False(_city.Follow());
    }

    [Fact]
    public void A_road_goes_straight_to_a_door_and_over_a_canal()
    {
        Place(new(10, 10), new(25, 25));
        var roads = _town.World.All<Building>().Select(item => item.Component.Entrance).ToList();
        var (canal, door) = (roads[8], roads[20]);
        _town.Building(BuildingType.Canal, canal.C, canal.R);
        var hut = new Building(BuildingType.Hut, 0, 0, 0);
        _town.Building(BuildingType.Hut, door.C - hut.Entrance.C, door.R - hut.Entrance.R);
        _city.Follow();
        Assert.Equal(Middle(canal), _city.Shape.At(canal));
        Assert.Equal(Middle(door), _city.Shape.At(door));
        Assert.NotEqual(Middle(roads[14]), _city.Shape.At(roads[14]));
    }
}
