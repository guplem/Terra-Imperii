using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Cities.Planning;

// The buildings of mud and straw do the work of the later ones, in a small way.
public sealed class FirstBuildingTests
{
    private static Replace[] Decide(SmallTown town) => [.. Decide(town, new Plans { Wishes = [] }).OfType<Replace>()];

    private static Order[] Decide(SmallTown town, Plans plans)
    {
        var ways = new Ways();
        var before = town.World.All<PendingOrder>().Count;
        new CityPlanner(town.World, Ownership.FirstCity, new Mayor("test"), plans, ways, new Woods(ways), new Territory()).Decide();
        return [.. town.World.All<PendingOrder>().Skip(before).Select(item => item.Component.Order)];
    }

    // The bench keeps its stones. A well that counted on them waited for more than three years.
    [Fact]
    public void A_city_does_not_count_on_the_goods_inside_its_workshops()
    {
        Order[] With(int stones)
        {
            var town = Neighbors.Two([(Good.Wood, 60), (Good.Stone, stones)], []).Town;
            town.Building(BuildingType.ToolBench, 60, 20, 0, (Good.Stone, 10));
            return Decide(town, new Plans { Wishes = [new Wish(Role.Temple, 90)] });
        }
        Assert.Empty(With(3));
        Assert.Equal(BuildingType.Shrine, Assert.IsType<PlaceBuilding>(Assert.Single(With(4))).Type);
    }

    // A city wants one holy place, so a small shrine would keep its people from the temple for ever.
    [Fact]
    public void A_shrine_becomes_a_temple_when_the_city_knows_it_and_can_pay_it()
    {
        // The young city still learns, so only its changes count.
        Assert.Empty(Improve(8));
        Assert.Equal(BuildingType.Temple, Assert.Single(Improve(60)).Type);
        Assert.Empty(Improve(60, isYoung: true));

        // Without a large quarry, another site could take the blocks while people take the shrine down.
        Assert.Empty(Improve(60, hasQuarry: false));

        static Replace[] Improve(int blocks, bool isYoung = false, bool hasQuarry = true)
        {
            var town = Neighbors.Two([(Good.Wood, 60), (Good.Block, blocks), (Good.Bricks, 12)], []).Town;
            town.Building(BuildingType.Shrine, 40, 40);
            town.Building(BuildingType.ClayPit, 50, 50);
            town.Building(BuildingType.Kiln, 50, 40);
            if (hasQuarry)
            {
                town.Building(BuildingType.BlockQuarry, 40, 50);
            }
            if (isYoung)
            {
                KnowledgeSystem.Begin(town.World);
            }
            return Decide(town);
        }
    }

    [Fact]
    public void A_shelter_keeps_much_for_the_builders_and_little_of_the_rest()
    {
        var town = new SmallTown();
        var shelter = town.Building(BuildingType.Shelter, 20, 20);
        Assert.Equal((80, 80, 80), (Most(Good.Wood), Most(Good.Stone), Most(Good.Straw)));
        Assert.Equal((30, 30), (Most(Good.Bread), Most(Good.Grain)));

        int Most(Good good) => Storage.Limit(town.World, shelter, good);
    }

    [Fact]
    public void Two_people_plough_a_field_of_forty_plots_and_no_more()
    {
        var town = new SmallTown();
        var small = Culture.Plan(town.World, BuildingType.FieldChest, 20, 20, 0);
        Assert.Equal(40, Farms.Suggest(town.World, small, 100).Count);
        var large = Farms.Suggest(town.World, small with { Type = BuildingType.Farm }, 60);
        Assert.Equal(Refusal.TooLarge, Farms.Check(town.World, small, large, Ownership.FirstCity));
    }

    [Fact]
    public void Three_small_fields_count_as_two_farms()
    {
        var rome = PeopleKinds.Of(Civilization.Rome);
        var small = new Building(BuildingType.FieldChest, 0, 0, 0);
        Assert.Equal([0, 1, 2, 2, 3], Enumerable.Range(0, 5).Select(count => Soil.Farms(rome, Enumerable.Repeat(small, count))));
    }

    // The shelter has no room for all the bread, so each family has its own first loaves.
    [Fact]
    public void Each_first_home_of_Rome_begins_with_bread()
    {
        var world = NewGame.Create(GameChoices.Land(7), []);
        var homes = Ownership.All<Building>(world, Ownership.FirstCity).Where(item => item.Component.Role == Role.Home).ToArray();
        Assert.Equal(3, homes.Length);
        Assert.All(homes, home => Assert.Equal(10, world.Get<Stock>(home.Entity).Held[Good.Bread]));
        Assert.All(world.All<Building>(), item => Assert.Equal(1, item.Component.Kind.Stage));
    }
}
