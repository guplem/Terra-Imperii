using Terra.Play.Water;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Play.Tests;

public sealed class CanalCityTests
{
    private readonly SmallTown _town = new(96, (c, _) => c < 4 ? Ground.River : Ground.Grass);

    [Fact]
    public void A_city_without_a_canal_is_seen_once_so_that_its_first_canal_is_new()
    {
        var city = new CanalCity(_town.World);
        Assert.True(city.Follow());
        Assert.Empty(city.Ready);
        _town.Building(BuildingType.Hut, 40, 40);
        Assert.False(city.Follow());
        _town.World.Set(_town.Building(BuildingType.Canal, 10, 10), new Channel(4_800, true));
        Assert.True(city.Follow());
        Assert.Equal([new Cell(10, 10)], city.Ready.Keys);
    }

    [Fact]
    public void A_cell_stays_a_site_until_the_rules_look_at_its_water()
    {
        // The work ends some ticks before that. Without this, the ditch beside it would get an end and lose it again.
        var city = new CanalCity(_town.World);
        var canal = _town.Building(BuildingType.Canal, 10, 10);
        Assert.True(city.Follow());
        Assert.Equal([new Cell(10, 10)], city.Sites);
        _town.World.Set(canal, new Channel(4_800, false));
        Assert.True(city.Follow());
        Assert.Empty(city.Sites);
    }

    [Fact]
    public void Only_a_change_near_a_canal_counts()
    {
        var city = new CanalCity(_town.World);
        var canal = _town.Building(BuildingType.Canal, 10, 10);
        _town.World.Set(canal, new Channel(4_800, false));
        Assert.True(city.Follow());
        Assert.False(city.Follow());

        _town.Building(BuildingType.Hut, 60, 60);
        _town.Building(BuildingType.Road, 70, 10);
        Assert.False(city.Follow());
        Assert.Empty(city.Firm);

        _town.Building(BuildingType.Hut, 12, 10);
        Assert.True(city.Follow());
        Assert.Contains(new Cell(12, 10), city.Firm);
        _town.Building(BuildingType.Road, 11, 10);
        Assert.True(city.Follow());
        Assert.Contains(new Cell(11, 10), city.Roads);

        _town.World.Set(canal, new Channel(4_800, true));
        Assert.True(city.Follow());
        _town.Site(BuildingType.Canal, 50, 50);
        Assert.True(city.Follow());
        Assert.Equal([new Cell(50, 50)], city.Sites);
    }
}
