using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Paths;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Sight;

// The neighbor plays by its own view, and never by ours.
public sealed class MayorSightTests
{
    private const int Ours = Ownership.FirstCity;
    // It thinks often and forgets nothing, so the tests are short.
    private static readonly Leadership Busy = new(RivalSkill.VeryHard);
    private static readonly Vision Explore = new(IsMapKnown: false, HasFog: true);

    private static Entity? Find(SmallTown town, int city, BuildingType type) =>
        Ownership.All<Building>(town.World, city).Where(item => item.Component.Type == type).Select(item => (Entity?)item.Entity).FirstOrDefault();

    [Fact]
    public void The_mayor_builds_on_land_that_only_the_own_city_knows()
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.Stone, 40), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)]);
        town.Tree(80, 80);
        town.World.Set(new Entity(city), Busy);
        Sights.Begin(town.World, Explore);
        foreach (var type in (BuildingType[])[BuildingType.WoodCamp, BuildingType.FieldChest])
        {
            town.Until(() => Find(town, city, type) != null, 6_000);
            var middle = town.World.Get<Building>(Find(town, city, type)!.Value).Middle;
            Assert.Equal(View.Unknown, Sights.Of(town.World, Ours, middle));
            Assert.NotEqual(View.Unknown, Sights.Of(town.World, city, middle));
        }
    }

    // The large forest is better, but nobody of the city ever saw it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_mayor_chooses_a_forest_that_the_own_city_knows(bool hasFog)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)]);
        town.Tree(88, 84);
        for (var i = 0; i < 56; i++)
        {
            town.Tree(43 + (i % 8), 101 + (i / 8));
        }
        town.World.Set(new Entity(city), Busy);
        Sights.Begin(town.World, hasFog ? Explore : Vision.Absolute);
        town.Until(() => Find(town, city, BuildingType.WoodCamp) != null, 1_000);
        Assert.Equal(hasFog, town.World.Get<Building>(Find(town, city, BuildingType.WoodCamp)!.Value).Column > 70);
    }

    // The only stone lies where our people live, or near the neighbor and unknown to us.
    [Theory]
    [InlineData(false, 16, true)]
    [InlineData(true, 16, false)]
    [InlineData(true, 62, true)]
    public void The_mayor_opens_a_quarry_only_on_stone_that_the_own_city_knows(bool hasFog, int stone, bool hasQuarry)
    {
        var town = new SmallTown(110, (c, _) => c >= stone && c < stone + 12 ? Ground.Stone : Ground.Grass);
        var city = town.City(90, 55);
        town.Building(BuildingType.Store, 88, 50, 0, (Good.Wood, 60), (Good.Stone, 40), (Good.Bread, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9)).For(town, city);
        town.Building(BuildingType.Well, 94, 50).For(town, city);
        town.Farm(80, 60, 60).For(town, city);
        town.Building(BuildingType.WoodCamp, 98, 66).For(town, city);
        town.Tree(100, 74);
        for (var i = 0; i < 3; i++)
        {
            town.Settler(88 + i, 58).For(town, city);
        }
        town.Puppet(20, 55);
        Sights.Begin(town.World, hasFog ? Explore : Vision.Absolute);
        // This plan wants only a quarry. With a whole plan, it comes after days, and then a scout knows all the land.
        var ways = new Ways();
        new CityPlanner(town.World, city, new Mayor("test"), new Plans { Wishes = [new(Good.Stone, 50)] }, ways, new Woods(ways), new KnownBorders().For(town.World, city)).Decide();
        town.Run(1);
        Assert.Equal(hasQuarry, Find(town, city, BuildingType.Quarry) != null);
    }

    [Fact]
    public void An_order_asks_the_view_of_the_city_that_gives_it()
    {
        var (town, city, _, _) = Neighbors.Two([], []);
        town.World.Set(new Entity(city), Busy);
        Sights.Begin(town.World, Explore);
        var field = Farming.Farms.Suggest(town.World, new(BuildingType.Farm, 88, 64, 0), 40, city: city);
        Assert.Equal(40, field.Count);
        Assert.Empty(Farming.Farms.Suggest(town.World, new(BuildingType.Farm, 88, 64, 0), 40));
        Order[] orders = [new PlaceFarm(88, 64, 0, field), new PlaceRoad(new([new Cell(84, 56)])), new PlaceBuilding(BuildingType.Hut, 80, 50, 0)];
        foreach (var order in orders)
        {
            town.Order(order);
        }
        town.Run(1);
        Assert.Equal([Refusal.NotSeen, Refusal.NotSeen, Refusal.NotSeen], town.World.All<RefusedOrder>().Select(item => item.Component.Reason));
        foreach (var order in orders)
        {
            OrderSystem.Give(town.World, order, city: city);
        }
        town.Run(1);
        Assert.All([BuildingType.Farm, BuildingType.Road, BuildingType.Hut], type => Assert.NotNull(Find(town, city, type)));
    }

    // A neighbor with a forest far in the south, which it saw never.
    private static (SmallTown Town, int City) FarForest(int trees = 56)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)]);
        for (var i = 0; i < trees; i++)
        {
            town.Tree(84 + (i % 8), 101 + (i / 8));
        }
        HasFog(town, city);
        return (town, city);
    }

    private static bool IsLooking(SmallTown town) => town.World.All<Journey>().Any(item => item.Component.Purpose == Purpose.Look);

    [Fact]
    public void The_mayor_sends_somebody_to_look_before_the_work_begins_far_away()
    {
        var (town, city) = FarForest();
        town.Until(() => IsLooking(town), 450);
        Assert.Null(Find(town, city, BuildingType.WoodCamp));
        town.Until(() => Find(town, city, BuildingType.WoodCamp) != null, Calendar.TicksPerDay);
        var camp = town.World.Get<Building>(Find(town, city, BuildingType.WoodCamp)!.Value);
        Assert.True(Outlook.Age(town.World, city, camp.Entrance.Center) < Calendar.TicksPerDay / 2);
    }

    // A river from north to south, with the only way over it in the north. The neighbor lives on its west bank.
    private static (SmallTown Town, int City) ByTheRiver(Func<int, int, int>? height = null)
    {
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)],
            ground: (c, r) => c == 98 && r > 4 ? Ground.River : Ground.Grass, height: height);
        return (town, city);
    }

    private static void HasFog(SmallTown town, int city)
    {
        town.World.Set(new Entity(city), Busy);
        town.Meet(city);
        Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
        town.World.Set(new Entity(city), new SightSystem().Story(town.World, Ours, city));
    }

    private static void WaitsForTheLook(SmallTown town, int city, BuildingType type, int most)
    {
        town.Until(() => IsLooking(town) || Find(town, city, type) != null, most);
        Assert.Null(Find(town, city, type));
        Assert.True(IsLooking(town));
    }

    // Two trees on the own bank, and a forest that everybody sees over the river.
    [Fact]
    public void No_camp_begins_by_another_forest_while_somebody_looks_at_the_own_bank()
    {
        var (town, city) = ByTheRiver();
        town.Tree(84, 101);
        town.Tree(85, 101);
        for (var i = 0; i < 25; i++)
        {
            town.Tree(101 + (i % 5), 50 + (i / 5));
        }
        HasFog(town, city);
        WaitsForTheLook(town, city, BuildingType.WoodCamp, 500);
        town.Until(() => Find(town, city, BuildingType.WoodCamp) != null, Calendar.TicksPerDay);
        Assert.True(town.World.Get<Building>(Find(town, city, BuildingType.WoodCamp)!.Value).Column < 98);
    }

    // Beside the trees, the own bank is steep. Its flat ground is far away, and the flat ground over the river is near.
    [Fact]
    public void No_camp_begins_over_the_river_while_somebody_looks_at_the_own_bank()
    {
        var (town, city) = ByTheRiver((c, r) => 5_000 + (420 * (Math.Clamp(c - 70, 0, 28) + (c > 98 ? 0 : Math.Clamp(r - 58, 0, 40)))));
        for (var row = 84; row < 92; row++)
        {
            town.Tree(96, row);
        }
        HasFog(town, city);
        WaitsForTheLook(town, city, BuildingType.WoodCamp, 500);
    }

    // Only the south-west of the own bank has soil, and people among trees do not see it. The other bank in the north is all soil.
    [Fact]
    public void No_farm_begins_over_the_river_while_somebody_looks_at_the_own_bank()
    {
        const int river = 46;
        var (town, city, _, _) = Neighbors.Two([], [(Good.Wood, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)],
            ground: (c, r) => r == river && c > 4 ? Ground.River : r > river && c > 62 ? Ground.Sand : Ground.Grass);
        town.Building(BuildingType.WoodCamp, 98, 66).For(town, city);
        for (var i = 0; i < 9; i++)
        {
            town.Tree(88 + (i % 3), 60 + (i / 3));
        }
        HasFog(town, city);
        WaitsForTheLook(town, city, BuildingType.FieldChest, 3_000);
        town.Until(() => Find(town, city, BuildingType.FieldChest) != null, Calendar.TicksPerDay);
        Assert.True(town.World.Get<Building>(Find(town, city, BuildingType.FieldChest)!.Value).Row > river);
    }

    // Nobody can look: all people sleep badly. A city without wood cannot wait for them.
    [Fact]
    public void The_mayor_trusts_the_old_picture_when_nobody_can_go()
    {
        var (town, city) = FarForest();
        foreach (var (person, needs) in Ownership.All<Needs>(town.World, city))
        {
            town.World.Set(person, needs with { Health = 600 });
        }
        town.Until(() => Find(town, city, BuildingType.WoodCamp) != null, 450);
        Assert.False(IsLooking(town));
    }

    [Fact]
    public void Nobody_waits_for_a_look_in_winter_or_at_a_second_place()
    {
        var (town, city) = FarForest();
        Position first = SmallTown.At(88, 104), second = SmallTown.At(40, 20);
        Assert.True(Scouts.IsLooking(town.World, city, first));
        Assert.True(Scouts.IsLooking(town.World, city, first));
        Assert.False(Scouts.IsLooking(town.World, city, second));
        Assert.Single(town.World.All<Journey>());
        town.Run(3 * Calendar.TicksPerSeason);
        Assert.True(Clock.IsWinter(town.World.Now));
        Assert.False(Scouts.IsLooking(town.World, city, second));
    }

    // Our goods lie in the first place that the mayor finds, and nobody of that city sees them.
    [Fact]
    public void The_mayor_takes_another_place_when_unseen_goods_are_in_the_way()
    {
        Building Camp(Position? goods)
        {
            var (town, city) = FarForest();
            if (goods is { } at)
            {
                var pile = town.World.Create();
                town.World.Set(pile, at);
                town.World.Set(pile, new Pile(Good.Wood, 3, 0));
            }
            foreach (var (person, needs) in Ownership.All<Needs>(town.World, city))
            {
                town.World.Set(person, needs with { Health = 600 });
            }
            town.Until(() => Find(town, city, BuildingType.WoodCamp) != null, 450);
            return town.World.Get<Building>(Find(town, city, BuildingType.WoodCamp)!.Value);
        }
        var usual = Camp(null);
        Assert.NotEqual((usual.Column, usual.Row), (Camp(usual.Middle).Column, Camp(usual.Middle).Row));
    }

    // The scout goes to the first forest. Nobody ever looked at the second one in this game, so the camp waits.
    [Fact]
    public void The_mayor_builds_at_no_other_unseen_place_while_somebody_goes_to_look()
    {
        var (town, city) = FarForest(2);
        for (var i = 0; i < 2; i++)
        {
            town.Tree(84 + i, 8);
        }
        town.Until(() => Find(town, city, BuildingType.WoodCamp) != null, Calendar.TicksPerDay);
        var camp = town.World.Get<Building>(Find(town, city, BuildingType.WoodCamp)!.Value);
        Assert.True(Outlook.Age(town.World, city, camp.Entrance.Center) < Calendar.TicksPerDay / 2);
    }

    // Our goods lie on the nearest stone, and nobody of that city sees them.
    [Fact]
    public void The_mayor_takes_other_stone_when_unseen_goods_are_in_the_way()
    {
        Building? Quarry(Position? goods)
        {
            var town = new SmallTown(110, (c, r) => r > 94 ? Ground.Stone : Ground.Grass);
            var city = town.City(90, 55);
            town.Building(BuildingType.Store, 14, 50);
            town.Building(BuildingType.Store, 88, 50, 0, (Good.Wood, 60), (Good.StoneAxe, 9), (Good.StonePick, 9), (Good.StoneFieldTools, 9), (Good.Bread, 60)).For(town, city);
            town.Building(BuildingType.Well, 94, 50).For(town, city);
            town.Farm(78, 40, 40).For(town, city);
            for (var i = 0; i < 3; i++)
            {
                var person = town.Settler(88 + i, 58).For(town, city);
                town.World.Set(person, Needs.Fresh with { Health = 600 });
            }
            if (goods is { } at)
            {
                var pile = town.World.Create();
                town.World.Set(pile, at);
                town.World.Set(pile, new Pile(Good.Wood, 3, 0));
            }
            town.World.Set(new Entity(city), Busy);
            town.Meet(city);
            Sights.Begin(town.World, new(IsMapKnown: true, HasFog: true));
            town.Run(900);
            return Find(town, city, BuildingType.Quarry) is { } quarry ? town.World.Get<Building>(quarry) : null;
        }
        var usual = Quarry(null);
        Assert.NotNull(usual);
        var other = Quarry(usual.Middle);
        Assert.NotNull(other);
        Assert.NotEqual((usual.Column, usual.Row), (other.Column, other.Row));
    }
}
