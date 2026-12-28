using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Living;

// The first village of a real place, with what a good player builds in the first days. Then nobody helps it.
// It tests the rules, but it is here because the count of the covered lines makes each long life four times slower. Only
// `test/unit/Sim` counts the lines of the rules, and its other tests cover them.
public sealed class RealPlaceTests
{
    // Rome in each place, and each other people at home and in a strange land.
    public static TheoryData<string, Civilization> Cities =>
    [
        .. NewGame.Maps.Select(name => (name, Civilization.Rome)),
        ("alexandria", Civilization.Egypt),
        ("latium", Civilization.Egypt),
    ];

    [Theory, Trait("Time", "Long")]
    [MemberData(nameof(Cities))]
    public void A_village_of_a_real_place_lives_for_two_years(string name, Civilization civilization)
    {
        // Around Athens there is little wood, and nobody plays here. In few games the store has no wood left at the end of a
        // winter, and a hut freezes, with and without carts (#151). So one of eight games there can have bad luck.
        var games = Enumerable.Range(0, name == "athens" ? 8 : 1).AsParallel().Select(game => Play(name, civilization, game)).ToArray();
        Assert.All(games, world =>
        {
            var log = CityLog.Of(world);
            Assert.True(world.All<Needs>().Count >= 14, $"{world.All<Needs>().Count} people, {log}");
            Assert.Equal((0, 0, 0), (log.DiedOfHunger, log.DiedOfThirst, log.Left));
            // At one moment, all the bread can be eaten while the next one is still grain.
            Assert.True(SmallTown.TotalOf(world, Good.Bread) + SmallTown.TotalOf(world, Good.Flour) + SmallTown.TotalOf(world, Good.Grain) > 0);
        });
        Assert.InRange(games.Count(world => CityLog.Of(world).DiedOfCold > 0), 0, games.Length / 8);
    }

    // The land has a place for each of them, on the coast and behind the mountains, and a player can choose any of these.
    [Fact, Trait("Time", "Long")]
    public void Around_barcelona_each_neighbor_lives_for_two_years()
    {
        var world = Play("barcelona", Civilization.Rome, 0, neighbors: GameChoices.MostNeighbors);
        var cities = Ownership.Cities(world);
        Assert.Equal(1 + GameChoices.MostNeighbors, cities.Count);
        Assert.All(cities, city => Assert.True(Ownership.All<Needs>(world, city).Count >= 14, $"{CityLog.Of(world, city)}"));

        // A messenger of a city far away has a long way, and nobody answers here. In twelve games, one of them died, and people
        // left a city in two games. So a little bad luck is possible, but only for one of the six.
        var logs = cities.Select(city => CityLog.Of(world, city)).ToList();
        Assert.InRange(logs.Sum(log => log.DiedOfHunger + log.DiedOfThirst + log.DiedOfCold), 0, 1);
        Assert.InRange(logs.Sum(log => log.Left), 0, 2);
    }

    private static World Play(string name, Civilization civilization, int game, int neighbors = 0)
    {
        var world = NewGame.Create(
            GameChoices.At(name) with { People = civilization, Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)] }, GameRules.Systems());
        for (var i = 0; i < game; i++)
        {
            // Another number, so all chances of this game are different.
            world.Random.Next(2);
        }
        var start = Cell.Of(Placement.TheLand(world).Start);
        Entity Put(BuildingType type, int east, int south) => Village.Put(world, type, new(start.C + east, start.R + south), 0);
        Put(BuildingType.Well, 4, 2);
        Put(BuildingType.Mill, 12, -14);
        Put(BuildingType.Bakery, 3, -18);
        Put(BuildingType.WoodCamp, -20, 14);
        Put(BuildingType.Hut, -14, 6);
        Put(BuildingType.Hut, 9, 9);
        var farm = Put(BuildingType.Farm, -4, 20);
        Farms.AddField(world, farm, Farms.Suggest(world, world.Get<Building>(farm), 60));
        // A good player also has some more logs by then than the first ones of Rome.
        var store = world.All<Building>().First(item => item.Component.Role == Role.Store).Entity;
        var stock = world.Get<Stock>(store);
        world.Set(store, new Stock(stock.Held.With(Good.Wood, Math.Max(24, stock.Held[Good.Wood]))));
        for (var i = 0; i < 8 * Calendar.TicksPerDay; i++)
        {
            world.Tick();
        }
        return world;
    }
}
