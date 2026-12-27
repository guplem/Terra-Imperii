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

public sealed class NeighborTests
{
    [Fact]
    public void A_neighbor_starts_far_away_with_the_same_village_and_a_way_between()
    {
        for (ulong seed = 1; seed <= 6; seed++)
        {
            HasAFairNeighbor(NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome] }, []));
        }
    }

    [Fact]
    public void A_map_of_a_real_place_has_a_neighbor_too() =>
        Assert.All(NewGame.Maps, name => HasAFairNeighbor(NewGame.Create(GameChoices.At(name) with { Neighbors = [Civilization.Rome] }, [])));

    // On each of these lands, all six cities lived for three years: see the pull request of #167.
    [Fact]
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

    // In the time of Rome, Baetulo was on the coast, and Egara behind the mountains.
    [Fact]
    public void Around_barcelona_neighbors_live_on_the_coast_and_behind_the_mountains()
    {
        var world = Create(GameChoices.At("barcelona"), GameChoices.MostNeighbors);
        var land = world.All<Land>()[0].Component;
        var places = world.All<City>().Select(item => item.Component.Middle).ToList();
        Assert.Equal(GameChoices.MostNeighbors, places.Count);

        bool IsByTheSea(Position at) => Enumerable.Range(0, 32).Any(i => land.GroundAt(at.X + (int)(100_000 * Math.Cos(i * Math.PI / 16)), at.Z + (int)(100_000 * Math.Sin(i * Math.PI / 16))) == Ground.Sea);
        int HighestOnTheWay(Position at) => Enumerable.Range(0, 100).Max(i => land.HeightAt(at.X + ((land.Start.X - at.X) / 100 * i), at.Z + ((land.Start.Z - at.Z) / 100 * i)));
        // The usual game has one neighbor, and it lives by the sea.
        Assert.True(IsByTheSea(places[0]));
        Assert.True(places.Any(at => !IsByTheSea(at) && HighestOnTheWay(at) > 14_000), string.Join(' ', places.Select(at => (at, HighestOnTheWay(at)))));
    }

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
        Assert.Equal(starts, NeighborSite.Find(town.World, GameChoices.MostNeighbors).Count > 0);
    }

    // The save is from the moment when the first messenger is on the way.
    [Fact]
    public void A_loaded_game_with_a_neighbor_goes_on_in_the_same_way()
    {
        var world = NewGame.Create(GameChoices.Land(1) with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        while (world.All<Journey>().Count == 0)
        {
            world.Tick();
        }
        var loaded = world.Copy(GameRules.Systems());
        for (var i = 0; i < 2_500; i++)
        {
            world.Tick();
            loaded.Tick();
        }
        Assert.Equal(world.StateHash(), loaded.StateHash());
    }

    [Fact]
    public void The_mayor_builds_what_the_city_lacks_and_pays_with_its_own_goods()
    {
        var (town, city, ours, _) = Neighbors.Two([(Good.Wood, 40), (Good.Stone, 40)], [(Good.Wood, 60), (Good.Stone, 40), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)]);
        town.Tree(70, 80);
        town.Until(() => Has(town, city, BuildingType.WoodCamp), Mayors.Now.Interval);
        var most = 0;
        town.Until(() =>
        {
            most = Math.Max(most, Ownership.All<Site>(town.World, city).Count);
            return Has(town, city, BuildingType.Farm);
        }, 9 * Mayors.Now.Interval);
        Assert.Equal(1, most);
        Assert.Equal(3, Ownership.All<Building>(town.World, Ownership.FirstCity).Count + 1);
        Assert.Equal((40, 40), (town.Stored(ours, Good.Wood), town.Stored(ours, Good.Stone)));
    }

    // A temple that waits for stone stopped all other work once, and the city froze.
    [Fact]
    public void The_mayor_starts_nothing_that_the_city_cannot_pay_but_always_a_wood_camp()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)]);
        town.Tree(70, 80);
        var blocked = town.Site(BuildingType.Temple, 80, 66).For(town, city);
        town.Until(() => Has(town, city, BuildingType.WoodCamp), Mayors.Now.Interval);
        town.World.Destroy(blocked);
        town.Run(5_000);
        Assert.All(Ownership.All<Building>(town.World, city), item => Assert.NotEqual(BuildingType.Mill, item.Component.Type));
    }

    // The carriers of a real city needed a third of a day for one way, and the logs lay in the forest for five days.
    [Fact]
    public void The_mayor_takes_the_farther_forest_when_the_near_one_is_a_long_walk_around_the_river()
    {
        var (town, city) = ByTheRiver();
        Grove(town, 102, 50);
        Grove(town, 68, 72);
        Assert.InRange(CampOf(town, city).Column, 0, River - 1);
    }

    [Fact]
    public void The_camp_stands_on_the_bank_of_its_trees_and_its_stores()
    {
        // The bank is too steep to build beside the trees. The nearest flat place is over the river.
        var (town, city) = ByTheRiver((c, r) => 5_000 + (420 * (Math.Clamp(c - 89, 0, 9) + (c > River ? 0 : Math.Max(0, r - 58)))));
        for (var row = 72; row < 87; row++)
        {
            town.Tree(River - 2, row);
        }
        Assert.InRange(CampOf(town, city).Column, 0, River - 1);
    }

    // A city without wood dies, so a forest far away is better than none.
    [Fact]
    public void The_mayor_walks_around_the_river_when_no_other_forest_is_there()
    {
        var (town, city) = ByTheRiver();
        Grove(town, 102, 50);
        Assert.InRange(CampOf(town, city).Column, River + 1, 110);
    }

    // The logs from the ground of such a farm lay there for two days, because each carrier got thirsty on the way.
    [Fact]
    public void The_mayor_puts_a_farm_on_the_bank_of_its_stores()
    {
        const int river = 86;
        var (town, city) = ByTheRiver(river: river);
        town.Until(() => Has(town, city, BuildingType.Farm), 2_000);
        var farm = Ownership.All<Building>(town.World, city).Select(item => item.Component).Single(building => building.Type == BuildingType.Farm);
        Assert.InRange(farm.Column, river + 1, 110);
    }

    [Fact]
    public void The_mayor_opens_the_quarry_with_the_shortest_walk()
    {
        // The stone over the river is 15 cells away, and the stone on this bank 25.
        var (town, city) = ByTheRiver(soil: (c, r) => (c > River && r is > 45 and < 65) || (c is > 60 and < 72 && r is > 75 and < 90) ? Ground.Stone : Ground.Grass);
        town.Until(() => Has(town, city, BuildingType.Quarry), 6_000);
        var quarry = Ownership.All<Building>(town.World, city).Select(item => item.Component).Single(building => building.Type == BuildingType.Quarry);
        Assert.InRange(quarry.Column, 0, River - 1);
    }

    // The mayor looked only at the own bank, because the farm fits there. But nothing grows on its sand, and the city got no farm.
    [Theory]
    [InlineData(86, Ground.Sand, 0)]
    [InlineData(82, Ground.Stone, 4)]
    public void The_mayor_crosses_the_river_when_no_field_fits_on_the_own_bank(int river, Ground ground, int strip)
    {
        var (town, city) = ByTheRiver(river: river, soil: (c, _) => c > river + strip ? ground : Ground.Grass);
        town.Until(() => Has(town, city, BuildingType.Farm), 3_000);
        var farm = Ownership.All<Building>(town.World, city).Select(item => item.Component).Single(building => building.Type == BuildingType.Farm);
        Assert.InRange(farm.Column, 0, river - 1);
    }

    // The stone in the north is nearer to the middle of the city, and the stone in the south to its second store.
    [Fact]
    public void The_quarry_stands_by_the_nearest_store_and_not_by_the_middle_of_the_city()
    {
        var (town, city) = ByTheRiver(soil: (c, r) => (c is > 60 and < 72 && r is > 45 and < 58) || (c is > 84 and < 96 && r is > 80 and < 92) ? Ground.Stone : Ground.Grass);
        town.Building(BuildingType.Store, 88, 74).For(town, city);
        town.Until(() => Has(town, city, BuildingType.Quarry), 6_000);
        var quarry = Ownership.All<Building>(town.World, city).Select(item => item.Component).Single(building => building.Type == BuildingType.Quarry);
        Assert.InRange(quarry.Row, 78, 92);
    }

    // People cut a tree on a steep place from the open cell beside it.
    [Fact]
    public void The_mayor_sees_a_forest_on_steep_ground()
    {
        var (town, city) = ByTheRiver((c, r) => c is > 60 and < 85 && r > 75 ? 6_500 : 5_000);
        for (var column = 64; column < 80; column++)
        {
            town.Tree(column, 75);
        }
        Assert.InRange(CampOf(town, city).Row, 60, 90);
    }

    // The quarry too looks for its way from a store, and there is none.
    [Fact]
    public void A_city_that_lost_all_its_buildings_begins_again_with_a_camp()
    {
        var town = new SmallTown(64, (c, _) => c > 50 ? Ground.Stone : Ground.Grass);
        var city = town.City(30, 30);
        town.Settler(30, 30).For(town, city);
        town.Run(500);
        Hurry(town, city);
        town.Tree(40, 40);
        Assert.Equal(BuildingType.ChoppingPlace, CampOf(town, city).Type);
    }

    // The trees stand on this bank, and all the ground around them is too steep for a camp. The way around the river is short
    // only for the trees in the north, and the way home is short for the others.
    [Theory]
    [InlineData(8, false)]
    [InlineData(12, false)]
    [InlineData(12, true)]
    public void A_camp_over_the_river_is_better_than_none(int trees, bool hasMore)
    {
        var (town, city) = ByTheRiver((c, r) => 5_000 + (c > River ? 0 : 800 * Math.Clamp(Math.Min(c - 74, Math.Min(r - 4, 56 - r)), 0, 24)));
        for (var i = 0; i < 12; i++)
        {
            if (i < trees)
            {
                town.Tree(River - 2, 18 + i);
            }
            if (hasMore)
            {
                town.Tree(103 + (i % 4), 20 + (i / 4));
            }
        }
        var camp = CampOf(town, city);
        Assert.InRange(camp.Column, River + 1, 110);
        var ways = new Ways();
        Assert.Contains(town.World.All<Tree>(), tree => ways.Distance(town.World, Reach.Goal(town.World, tree.Entity), camp.Entrance) <= Woods.Farthest);
    }

    // The mayor looked at the same three trees again and again, and the city never got wood.
    [Fact]
    public void The_mayor_goes_on_to_the_next_trees_when_the_best_ones_have_no_place()
    {
        var (town, city) = ByTheRiver((c, r) => 5_000 + (420 * (Math.Clamp(c - 70, 0, 28) + (c > River ? 0 : Math.Max(0, r - 58)))));
        for (var row = 76; row < 84; row++)
        {
            town.Tree(River - 2, row);
        }
        town.Tree(62, 14);
        town.Until(() => Has(town, city, BuildingType.WoodCamp), 3_000);
        Assert.InRange(CampOf(town, city).Column, 50, 74);
    }

    // The way around the river is too long for a woodcutter, and the mayor built one such camp after the other.
    [Fact]
    public void No_camp_stands_where_nobody_can_walk_to_its_trees()
    {
        var (town, city) = ByTheRiver((c, r) => 5_000 + (420 * (Math.Clamp(c - 70, 0, 28) + (c > River ? 0 : Math.Max(0, r - 58)))));
        for (var row = 76; row < 84; row++)
        {
            town.Tree(River - 2, row);
        }
        town.Run(500);
        Assert.False(Has(town, city, BuildingType.WoodCamp));
    }

    // The whole own bank is too steep for each building.
    [Fact]
    public void The_mayor_builds_over_the_river_when_nothing_fits_on_the_own_bank()
    {
        const int river = 84;
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 40), (Good.Bread, 60)],
            ground: (c, r) => c == river && r > 4 ? Ground.River : Ground.Grass,
            height: (c, r) => 5_000 + (c > river ? 800 * Math.Max(0, r - 5) : 0));
        Hurry(town, city);
        town.World.Destroy(Ownership.All<Building>(town.World, city).Single(item => item.Component.Type == BuildingType.Well).Entity);
        town.Until(() => Has(town, city, BuildingType.Well), 3_000);
        var well = Ownership.All<Building>(town.World, city).Select(item => item.Component).Single(building => building.Type == BuildingType.Well);
        Assert.InRange(well.Column, 0, river - 1);
    }

    private const int River = 98;

    // It thinks often and forgets nothing, so the tests are short.
    private static void Hurry(SmallTown town, int city) => town.World.Set(new Entity(city), new Leadership(RivalSkill.VeryHard));

    // The only way over the river is far in the north.
    private static (SmallTown Town, int City) ByTheRiver(Func<int, int, int>? height = null, int river = River, Func<int, int, Ground>? soil = null)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)],
            ground: (c, r) => c == river && r > 4 ? Ground.River : soil?.Invoke(c, r) ?? Ground.Grass, height: height);
        Hurry(town, city);
        return (town, city);
    }

    private static void Grove(SmallTown town, int column, int row)
    {
        for (var i = 0; i < 25; i++)
        {
            town.Tree(column + (i % 5), row + (i / 5));
        }
    }

    private static Building CampOf(SmallTown town, int city)
    {
        town.Until(() => Ownership.All<Building>(town.World, city).Any(item => item.Component.Role == Role.Wood), 500);
        return Ownership.All<Building>(town.World, city).Select(item => item.Component).First(building => building.Role == Role.Wood);
    }

    // With the fog, the neighbor must first find us. In land 8 that takes longer than in most lands. The year stays as calm
    // and as clear as without the fog. One land is enough here, because a year of a whole city is slow.
    [Fact]
    public void A_year_with_a_neighbor_in_the_fog_brings_two_or_three_messengers_and_no_closed_doors()
    {
        var world = NewGame.Create(GameChoices.Land(8) with { Neighbors = [Civilization.Rome], Vision = new(IsMapKnown: true, HasFog: true) }, GameRules.Systems());
        var city = world.All<City>().Single().Entity.Id;
        var people = Ownership.All<Citizen>(world, city).Count;
        List<int> messengers = [];
        Dictionary<int, int> asked = [];
        for (var i = 0; i < Calendar.TicksPerYear; i++)
        {
            world.Tick();
            foreach (var (person, journey) in world.All<Journey>())
            {
                if (journey is { Host: Ownership.FirstCity, Stage: Stage.Wait, Answer: Choice.None } && i % 50 == 0)
                {
                    // A small city cannot pay each first answer. Then it gives the next one.
                    messengers.AddRange(asked.TryAdd(person.Id, 0) ? [i] : []);
                    OrderSystem.Give(world, new AnswerMessenger(person.Id, journey.Choices[asked[person.Id]++ % journey.Choices.Count]));
                }
            }
        }
        Assert.InRange(messengers.Count, 2, 3);
        Assert.InRange(messengers[0], 3_000, 9_000);
        Assert.Equal(Stance.Open, Relations.Of(world, city, Ownership.FirstCity).Stance);
        Assert.True(Ownership.All<Citizen>(world, city).Count >= people);
    }

    private static bool Has(SmallTown town, int city, BuildingType type) =>
        Ownership.All<Building>(town.World, city).Any(item => item.Component.Type == type);

    // Only a village far from the river of a dry land needs a canal.
    private static IEnumerable<BuildingType> Kinds(World world, int city) =>
        Ownership.All<Building>(world, city).Select(item => item.Component.Type).Where(type => type != BuildingType.Canal);

    private static Cell Door(World world, int city) => Ownership.All<Building>(world, city)[0].Component.Entrance;

    [Fact]
    public void The_neighbor_lives_on_open_ground_where_the_player_can_see_it()
    {
        foreach (var seed in (ulong[])[2, 7, 12])
        {
            var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [Civilization.Rome] }, []);
            var middle = Ownership.Middle(world, world.All<City>().Single().Entity.Id);
            var near = world.All<Terra.Sim.Terrain.Tree>().Select(item => world.Get<Position>(item.Entity))
                .Count(at => Math.Abs(at.X - middle.X) < 36_000 && Math.Abs(at.Z - middle.Z) < 36_000);
            Assert.InRange(near, 0, 30);
        }
    }
}
