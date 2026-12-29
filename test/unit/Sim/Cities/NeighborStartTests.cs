using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Water;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Cities;

// Where the other cities begin, and that each one is a fair neighbor.
public sealed class NeighborStartTests
{
    [Fact, Trait("Time", "Long")]
    public void A_neighbor_starts_far_away_with_the_same_village_and_a_way_between()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            HasAFairNeighbor(NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome] }, []));
        }
    }

    [Fact, Trait("Time", "Long")]
    public void A_map_of_a_real_place_has_a_neighbor_too() =>
        Assert.All(NewGame.Maps, name => HasAFairNeighbor(NewGame.Create(GameChoices.At(name) with { Neighbors = [Civilization.Rome] }, [])));

    // On each of these lands, all six cities lived for three years: see the pull request of #167.
    [Fact, Trait("Time", "Long")]
    public void Five_neighbors_have_a_good_place_each_and_no_two_share_one()
    {
        for (ulong seed = 1; seed <= 4; seed++)
        {
            var world = Create(GameChoices.Land(seed), 5);
            Assert.Equal(5, world.All<City>().Count);
            var territory = new Territory();
            var land = world.All<Land>()[0].Component;
            var cities = Ownership.Cities(world);
            Assert.Equal(cities.Count, cities.Select(city => world.TryGet<City>(new(city), out var known) ? known.Name : "").Distinct().Count());
            foreach (var city in cities.Skip(1))
            {
                Assert.All(Ownership.All<Building>(world, city), item => Assert.Equal(city, territory.At(world, Cell.Of(item.Component.Middle))));
                Assert.True(new Ways().CanReach(world, Door(world, Ownership.FirstCity), Door(world, city)));
                var middle = Cell.Of(Ownership.Middle(world, city));
                Assert.All(cities.Where(other => other != city), other => Assert.True(Apart(middle, Cell.Of(Ownership.Middle(world, other))) >= 56));
                Assert.InRange(land.FreshWaterDistance(middle.Center.X, middle.Center.Z), 0, 220_000);
            }
            Assert.True(world.All<City>().Select(item => Character.Of(world, item.Entity.Id)).Distinct().Count() == 5);
        }
    }

    // So the flags on the page of a new game stay where they are when the player adds one more city.
    [Fact]
    public void One_more_neighbor_never_moves_the_others()
    {
        Position[] Places(int count) => [.. Create(GameChoices.Land(5), count).All<City>().Select(item => item.Component.Middle)];
        var all = Places(5);
        Assert.Equal(all[..1], Places(1));
        Assert.Equal(all[..3], Places(3));
        Assert.Empty(Places(0));
    }

    [Fact]
    public void A_small_map_has_as_many_neighbors_as_it_has_room_for() =>
        Assert.Equal(2, Create(GameChoices.At("naples"), 5).All<City>().Count);

    private static World Create(GameChoices choices, int neighbors) =>
        NewGame.Create(choices with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)] }, []);

    private static int Apart(Cell a, Cell b) => Math.Max(Math.Abs(a.C - b.C), Math.Abs(a.R - b.R));

    private static void HasAFairNeighbor(World world)
    {
        var (city, _) = Assert.Single(world.All<City>());
        Assert.Equal(Kinds(world, Ownership.FirstCity), Kinds(world, city.Id));
        Assert.Equal(Ownership.All<Citizen>(world, Ownership.FirstCity).Count, Ownership.All<Citizen>(world, city.Id).Count);
        var (ours, theirs) = (Door(world, Ownership.FirstCity), Door(world, city.Id));
        Assert.True(Math.Max(Math.Abs(ours.C - theirs.C), Math.Abs(ours.R - theirs.R)) > 50);
        Assert.True(new Ways().CanReach(world, ours, theirs));
        var buildings = Ownership.All<Building>(world, city.Id).Select(item => item.Component).ToArray();
        Assert.DoesNotContain(world.All<Tree>(), tree => buildings.Any(building => building.Covers(Cell.Of(world.Get<Position>(tree.Entity)))));
    }

    // The village itself fits on the small meadow, but the sand around it feeds nobody.
    [Theory]
    [InlineData(12, false)]
    [InlineData(40, true)]
    public void A_neighbor_never_starts_where_the_soil_cannot_feed_a_town(int meadow, bool starts)
    {
        var town = new SmallTown(200, (c, r) => c < 4 ? Ground.River : Math.Max(Math.Abs(c - 32), Math.Abs(r - 32)) <= meadow ? Ground.Grass : Ground.Sand,
            climate: Climate.Wet);
        Assert.Equal(starts, NeighborSite.Find(town.World).Count > 0);
    }

    private static IEnumerable<BuildingType> Kinds(World world, int city) =>
        Ownership.All<Building>(world, city).Select(item => item.Component.Type).Where(type => type != BuildingType.Canal);

    private static Cell Door(World world, int city) => Ownership.All<Building>(world, city)[0].Component.Entrance;
}
