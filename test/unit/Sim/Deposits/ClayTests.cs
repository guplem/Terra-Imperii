using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Deposits;

public sealed class ClayTests
{
    private const int ShortWalk = 110;

    private static IEnumerable<(string Name, World World)> AllLands() =>
        Enumerable.Range(1, 100).Select(seed => ($"land {seed}", Lands.World((ulong)seed)))
            .Concat(NewGame.Maps.Select(name => (name, NewGame.Create(GameChoices.At(name), []))));

    [Fact, Trait("Time", "Long")]
    public void Each_land_has_clay_a_short_walk_away_and_more_of_it_farther_out()
    {
        var bad = AllLands().AsParallel().AsOrdered().Select(item =>
        {
            var land = item.World.All<Land>().Single().Component;
            var steps = Lands.Steps(land);
            var walks = item.World.All<Deposit>().Where(zone => zone.Component.Good == Good.Clay)
                .Select(zone => Lands.Fits(item.World, BuildingType.ClayPit, zone.Component.Zone, steps).Select(place => steps[place.Entrance.C, place.Entrance.R]).DefaultIfEmpty(0).Min())
                .Where(walk => walk > 0).ToArray();
            return walks.Length >= 2 && walks.Min() <= ShortWalk ? "" : $"{item.Name}: {string.Join(", ", walks)}";
        });
        Assert.Empty(bad.Where(text => text.Length > 0));
    }

    [Fact]
    public void Clay_lies_in_red_ground_and_most_of_it_near_a_river()
    {
        var (near, all) = (0, 0);
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var land = Lands.Of(seed);
            foreach (var zone in Lands.World(seed).All<Deposit>().Select(item => item.Component).Where(zone => zone.Good == Good.Clay))
            {
                Assert.Equal(Ground.Clay, land.GroundAt(zone.Heart.X, zone.Heart.Z));
                (near, all) = (near + (land.FreshWaterDistance(zone.Heart.X, zone.Heart.Z) <= 60_000 ? 1 : 0), all + 1);
            }
        }
        Assert.True(near * 10 >= all * 8, $"{near} of {all} zones are near a river");
    }

    [Fact]
    public void Two_people_dig_clay_until_the_city_has_enough_and_then_they_help_to_carry()
    {
        var town = new SmallTown(ground: (_, r) => r > 40 ? Ground.Clay : Ground.Grass, zones: (_, r) => r > 40 ? (1, 50) : (0, 0));
        town.Deposit(1, 1_000, Good.Clay);
        var store = town.Building(BuildingType.Store, 20, 28);
        var pit = town.Building(BuildingType.ClayPit, 20, 46);
        foreach (var i in Enumerable.Range(0, 6))
        {
            town.Person(18 + i, 38);
        }
        Assert.Equal(SupplyLevel.Fine, Supply.Of(town.World, Ownership.FirstCity, BuildingType.ClayPit));
        town.Until(() => town.Stored(store, Good.Clay) > 0, 6_000);
        town.Until(() => Supply.Of(town.World, Ownership.FirstCity, BuildingType.ClayPit) == SupplyLevel.Plenty, 40_000);
        Assert.InRange(town.Total(Good.Clay), 1, 30);
        Assert.True(Storage.IsReady(town.World, pit));
    }
}
