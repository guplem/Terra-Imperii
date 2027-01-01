using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Cities.Planning;

// When a computer city takes an old home down for a better one.
public sealed class BetterHomeTests
{
    private static readonly Wish LateTemple = new(Role.Temple, 90) { From = 50 };

    private static SmallTown Town(params (Good, int)[] goods) => Neighbors.Two(goods, []).Town;

    private static Plans Better(int sites, params Wish[] wishes) => CityPlannerTests.With(wishes, houses: 1, sites: sites);

    [Fact]
    public void A_hut_becomes_a_house_only_when_enough_stone_stays_for_the_later_wishes()
    {
        // The first holy place is a shrine. It needs 4 stones, and each house 4 too. The one of brick also needs 16 bricks.
        Assert.Equal([], Improve(6, 16, LateTemple));
        Assert.Equal([BuildingType.TimberHouse], Improve(14, 15, LateTemple));
        Assert.Equal([BuildingType.BrickHouse], Improve(14, 16, LateTemple));
        Assert.Equal([BuildingType.TimberHouse], Improve(6, 0));

        static BuildingType[] Improve(int stone, int bricks, params Wish[] wishes)
        {
            var town = Town((Good.Wood, 60), (Good.Stone, stone), (Good.Bricks, bricks));
            town.Building(BuildingType.Hut, 40, 40);
            town.Building(BuildingType.Hut, 40, 48);
            return [.. CityPlannerTests.Decide(town, Better(1, wishes)).Cast<Replace>().Select(order => order.Type)];
        }
    }

    // A grown city has no free bed. In the cold months it would order a change that only waits.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 0)]
    public void A_city_with_full_homes_changes_them_in_the_warm_months(int season, int changes)
    {
        var town = Town((Good.Wood, 60), (Good.Stone, 14), (Good.Bricks, 16));
        town.WaitUntil(season * Calendar.TicksPerSeason);
        var hut = town.Building(BuildingType.Hut, 40, 40);
        for (var i = 0; Ownership.All<Needs>(town.World, Ownership.FirstCity).Count < town.World.Get<Building>(hut).Kind.Home!.Beds; i++)
        {
            town.Settler(30 + i, 60);
        }
        Assert.Equal(changes, CityPlannerTests.Decide(town, Better(1)).OfType<Replace>().Count());
    }

    [Fact]
    public void A_city_changes_one_home_at_a_time()
    {
        var town = Town((Good.Wood, 200), (Good.Stone, 200));
        KnowledgeSystem.Begin(town.World);
        KnowledgeRules.Teach(town.World, [Piece.Bricks]);
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Hut, 40, 40 + (8 * i));
        }
        Assert.Single(CityPlannerTests.Decide(town, Better(3)).OfType<Replace>());
        town.Run(1);
        Assert.Empty(CityPlannerTests.Decide(town, Better(3)).OfType<Replace>());
    }
}
