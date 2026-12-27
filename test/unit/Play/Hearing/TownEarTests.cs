using Terra.Play.Hearing;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Homes;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class TownEarTests
{
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private float Strength(TownSound sound) =>
        TownEar.Listen(World).Where(place => place.Sound == sound).Select(place => place.Strength).DefaultIfEmpty().Max();

    private Entity AtHome(Entity home, int age = 25)
    {
        var door = World.Get<Building>(home).Door;
        var person = _town.Person(door.C, door.R, age);
        World.Set(person, new Resident(home.Id));
        return person;
    }

    [Fact]
    public void A_mill_an_oven_and_a_school_sound_only_while_somebody_works()
    {
        foreach (var (type, deed, sound, column) in new[]
        {
            (BuildingType.Mill, Deed.Grind, TownSound.Mill, 10), (BuildingType.Bakery, Deed.Bake, TownSound.Oven, 30), (BuildingType.School, Deed.Teach, TownSound.School, 45),
        })
        {
            var shop = _town.Building(type, column, 10);
            var worker = _town.Person(5, 5);
            Assert.Equal(0, Strength(sound));
            World.Set(worker, new Doing(Act.Work(deed, shop), 0, 0));
            Assert.Equal(1, Strength(sound));
        }
    }

    [Fact]
    public void A_fire_sounds_until_its_log_is_gone()
    {
        World.Set(_town.Building(BuildingType.Hut, 10, 10), new Hearth(2));
        Assert.Equal(1, Strength(TownSound.Hearth));
        _town.Run(3);
        Assert.Equal(0, Strength(TownSound.Hearth));
    }

    [Fact]
    public void A_family_talks_when_two_people_are_awake_at_home()
    {
        var home = _town.Building(BuildingType.Hut, 10, 10);
        AtHome(home);
        World.Set(_town.Person(40, 40), new Resident(home.Id));
        Assert.Equal(0, Strength(TownSound.Murmur));
        var second = AtHome(home);
        var two = Strength(TownSound.Murmur);
        Assert.True(two > 0);
        AtHome(home, 8);
        Assert.True(Strength(TownSound.Murmur) > two);
        Assert.Equal(0, Strength(TownSound.Baby));
        AtHome(home, 0);
        Assert.Equal(1, Strength(TownSound.Baby));
        foreach (var (person, _) in World.All<Resident>().ToList())
        {
            World.Set(person, new Doing(Act.Work(Deed.Sleep, home), 0, 100));
        }
        Assert.Equal(0, Strength(TownSound.Murmur));
        Assert.True(World.Has<Doing>(second));
    }

    [Fact]
    public void The_crowd_of_a_market_grows_with_the_people_there()
    {
        _town.Building(BuildingType.Market, 20, 20);
        _town.Person(50, 50);
        Assert.Equal(0, Strength(TownSound.Market));
        var last = 0f;
        for (var i = 0; i < 4; i++)
        {
            for (var person = 0; person < 6; person++)
            {
                _town.Person(19 + person, 19);
            }
            var now = Strength(TownSound.Market);
            Assert.InRange(now, last + 0.05f, 1);
            last = now;
        }
    }

    [Fact]
    public void People_in_their_beds_and_houses_are_no_crowd_and_a_town_asleep_is_silent()
    {
        _town.Building(BuildingType.Market, 20, 20);
        var home = _town.Building(BuildingType.Hut, 26, 20);
        AtHome(home);
        AtHome(home);
        Assert.Equal(0, Strength(TownSound.Market));
        Assert.True(Strength(TownSound.Town) > 0);
        _town.Person(19, 19);
        _town.Person(20, 19);
        Assert.True(Strength(TownSound.Market) > 0);
        foreach (var (person, _) in World.All<Terra.Sim.Citizens.Citizen>().ToList())
        {
            World.Set(person, new Doing(Act.Work(Deed.Sleep, home), 0, 100));
        }
        Assert.Equal(0, Strength(TownSound.Market));
        Assert.Equal(0, Strength(TownSound.Town));
    }

    [Fact]
    public void A_town_sounds_from_the_house_in_the_middle_of_its_people()
    {
        _town.Building(BuildingType.Hut, 50, 50);
        var middle = World.Get<Building>(_town.Building(BuildingType.Hut, 10, 10)).Middle;
        Assert.Empty(TownEar.Listen(World));
        _town.Person(9, 9);
        var small = Assert.Single(TownEar.Listen(World));
        Assert.Equal((TownSound.Town, middle), (small.Sound, small.Place));
        for (var i = 0; i < 30; i++)
        {
            _town.Person(12, 12);
        }
        Assert.InRange(Strength(TownSound.Town), small.Strength + 0.2f, 1);
    }

    // The middle of two cities is an empty place between them.
    [Fact]
    public void Each_city_sounds_from_its_own_middle()
    {
        var ours = World.Get<Building>(_town.Building(BuildingType.Hut, 6, 6)).Middle;
        var city = _town.City(56, 56);
        var theirs = World.Get<Building>(_town.Building(BuildingType.Hut, 54, 54).For(_town, city)).Middle;
        _town.Building(BuildingType.Hut, 30, 30);
        _town.Person(5, 5);
        _town.Person(57, 57).For(_town, city);
        Assert.Equal([ours, theirs], TownEar.Listen(World).Where(place => place.Sound == TownSound.Town).Select(place => place.Place));
    }

    [Fact]
    public void Only_ripe_grain_sounds()
    {
        var farm = _town.Farm(10, 10, 4);
        Assert.Equal(0, Strength(TownSound.Grain));
        var plot = World.Get<Field>(farm).Plot(1);
        World.Set(plot, World.Get<Plot>(plot) with { Fertility = 1_000_000, SownAt = 0 });
        _town.Run(2);
        Assert.Equal(World.Get<Position>(plot), Assert.Single(TownEar.Listen(World), place => place.Sound == TownSound.Grain).Place);
        Assert.Equal(1, Strength(TownSound.Grain));
    }

    [Fact]
    public void A_foot_finds_boards_stones_earth_snow_and_water()
    {
        var store = _town.Building(BuildingType.Store, 10, 10);
        _town.Building(BuildingType.Hut, 20, 10);
        _town.Building(BuildingType.Temple, 30, 10);
        _town.Building(BuildingType.Road, 40, 10);
        _town.Site(BuildingType.Road, 41, 10);
        Footing On(int c, int r, float snow = 0, float water = 0) => Footings.Of(World, SmallTown.At(c, r), snow, water);
        Assert.Equal(Footing.Wood, On(12, 12));
        Assert.Equal(Footing.Earth, On(21, 11));
        Assert.Equal(Footing.Paved, On(32, 12));
        Assert.Equal(Footing.Paved, On(40, 10, snow: 1));
        Assert.Equal(Footing.Earth, On(41, 10));
        Assert.Equal(Footing.Earth, On(50, 50, snow: 0.2f));
        Assert.Equal(Footing.Snow, On(50, 50, snow: 1));
        Assert.Equal(Footing.Water, On(50, 50, snow: 1, water: 0.3f));
        Assert.Equal(Footing.Wood, On(12, 12, snow: 1));

        // In a full canal, the foot is in the water. A road over it is a bridge.
        World.Set(_town.Building(BuildingType.Canal, 44, 10), new Channel(4_800, true));
        World.Set(_town.Building(BuildingType.Canal, 45, 10), new Channel(4_800, false));
        Assert.Equal(Footing.Water, On(44, 10, water: 0.3f));
        // The rules fill it at once. The foot is dry until the water comes in the picture.
        Assert.Equal(Footing.Earth, On(44, 10));
        Assert.Equal(Footing.Earth, On(45, 10));
        _town.Building(BuildingType.Road, 44, 10);
        Assert.Equal(Footing.Paved, On(44, 10));

        World.Set(World.Create(), new Building(BuildingType.Footbridge, 50, 20, 1) { Length = 6 });
        World.Set(World.Create(), new Building(BuildingType.StoneBridge, 50, 30, 1) { Length = 6 });
        Assert.Equal((Footing.Wood, Footing.Paved), (On(52, 20), On(52, 30)));

        // An Egyptian granary is an open court.
        World.Set(store, World.Get<Building>(store) with { Builders = Civilization.Egypt });
        Assert.Equal(Footing.Earth, On(12, 12));
    }
}
