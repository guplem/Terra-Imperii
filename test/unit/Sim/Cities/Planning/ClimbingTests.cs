using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Cities.Planning;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Xunit;

namespace Terra.Sim.Tests.Cities.Planning;

// Our city has a store with two people, and a well. It climbs from mud to timber and brick. See Neighbors.Two.
public sealed class ClimbingTests
{
    private static readonly Wish Beds = new(Want.Beds, 35);
    private static readonly Wish BetterHome = new(Want.BetterHome, 34);

    // Nobody needs it yet, but a city that keeps goods for all later buildings has too few for a better home.
    private static readonly Wish Later = new(Role.Stable, 20) { From = 60 };

    private static Plans Climbs(params Wish[] wishes) => new() { Wishes = wishes, WoodReserve = 0, BetterHomesFrom = 3, Climbs = true, MoreBeds = 10 };

    private static SmallTown Town(int stone = 40, int huts = 0, params Piece[] known)
    {
        var town = Neighbors.Two([(Good.Wood, 60), (Good.Stone, stone), (Good.Straw, 12), (Good.Bricks, 80), (Good.Bread, 80)], []).Town;
        town.Wild(WildType.Reeds, 5, 90);
        KnowledgeSystem.Begin(town.World);
        KnowledgeRules.Teach(town.World, known.Length == 0 ? [Piece.Carpentry] : known);
        for (var i = 0; i < huts; i++)
        {
            town.Building(BuildingType.Hut, 40 + (8 * (i / 4)), 20 + (8 * (i % 4)));
        }
        return town;
    }

    private static Order[] Builds(SmallTown town, Plans plans, int mostBeds = 66) =>
        [.. CityPlannerTests.Decide(town, plans, mostBeds: mostBeds).Where(order => order is not Study)];

    [Fact]
    public void With_a_quarry_a_city_builds_in_timber_and_keeps_no_stone_for_far_wishes()
    {
        var town = Town(stone: 13);
        Assert.Equal(BuildingType.Hut, Assert.IsType<PlaceBuilding>(Assert.Single(Builds(town, Climbs(Beds, Later)))).Type);
        town.Building(BuildingType.Quarry, 60, 20);
        Assert.Equal(BuildingType.Hut, Assert.IsType<PlaceBuilding>(Assert.Single(Builds(town, new() { Wishes = [Beds, Later], WoodReserve = 0, BetterHomesFrom = 3 }))).Type);
        Assert.Equal(BuildingType.TimberHouse, Assert.IsType<PlaceBuilding>(Assert.Single(Builds(town, Climbs(Beds, Later)))).Type);
    }

    [Fact]
    public void A_better_home_takes_the_place_of_the_simplest_one_before_the_town_has_everything()
    {
        var town = Town(huts: 1, known: [Piece.Carpentry, Piece.Bricks]);
        town.Building(BuildingType.Quarry, 60, 20);
        var timber = town.Building(BuildingType.TimberHouse, 40, 40);
        var hut = town.World.All<Building>().Single(item => item.Component.Type == BuildingType.Hut).Entity;
        Assert.Equal(new Replace(hut.Id, BuildingType.BrickHouse), Assert.Single(Builds(town, Climbs(BetterHome, Later))));
        town.World.Destroy(hut);
        town.Building(BuildingType.BrickHouse, 48, 40);
        Assert.Equal(new Replace(timber.Id, BuildingType.BrickHouse), Assert.Single(Builds(town, Climbs(BetterHome, Later))));
    }

    // A new family in some of the beds changes nothing. A home that is ready late would be cold in its first winter.
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    public void A_home_changes_in_the_warm_half_of_the_year(int day, bool changes)
    {
        var town = Town(huts: 6);
        town.Run(day * Calendar.TicksPerDay);
        Assert.Equal(changes, Builds(town, Climbs(BetterHome)).OfType<Replace>().Any());
    }

    // Each bed has its person, so one family waits outside for its house. A town that still grows gets new beds first.
    [Theory]
    [InlineData(10, true)]
    [InlineData(66, false)]
    public void Only_a_grown_town_changes_a_home_with_no_free_bed(int mostBeds, bool changes)
    {
        var town = Town(huts: 2);
        for (var i = 0; i < 8; i++)
        {
            town.Settler(14 + i, 60);
        }
        Assert.Equal(changes, Builds(town, Climbs(BetterHome), mostBeds).OfType<Replace>().Any());
    }

    // Else the town would fill its beds with huts, and the last ones could never change.
    [Fact]
    public void A_town_with_all_its_homes_grows_by_better_homes_and_not_by_more_of_them()
    {
        var town = Town(huts: 2);
        for (var i = 0; i < 8; i++)
        {
            town.Settler(14 + i, 60);
        }
        Plans Homes(int most) => new() { Wishes = [Beds, BetterHome], WoodReserve = 0, BetterHomesFrom = 1, Climbs = true, MostHomes = most };
        Assert.IsType<Replace>(Assert.Single(Builds(town, Homes(2), mostBeds: 18)));
        Assert.IsType<PlaceBuilding>(Assert.Single(Builds(town, Homes(3), mostBeds: 18)));

        // With no stone, no better home will ever come.
        var bare = Town(stone: 0, huts: 2);
        for (var i = 0; i < 9; i++)
        {
            bare.Settler(14 + i, 60);
        }
        Assert.Equal(BuildingType.Hut, Assert.IsType<PlaceBuilding>(Assert.Single(Builds(bare, Homes(2), mostBeds: 18))).Type);
    }

    // Ten beds. A house of brick has eight, and one of timber has six. The other hut also needs one more bed on its day.
    [Theory]
    [InlineData(14, BuildingType.BrickHouse)]
    [InlineData(13, BuildingType.TimberHouse)]
    [InlineData(12, BuildingType.TimberHouse)]
    public void The_first_houses_leave_enough_beds_so_that_the_last_hut_can_change_too(int mostBeds, BuildingType better)
    {
        var town = Town(huts: 2, known: [Piece.Carpentry, Piece.Bricks]);
        for (var i = 0; i < 8; i++)
        {
            town.Settler(14 + i, 60);
        }
        Plans plans = new() { Wishes = [BetterHome], WoodReserve = 0, BetterHomesFrom = 1, Climbs = true, MostHomes = 2 };
        Assert.Equal(better, Assert.IsType<Replace>(Assert.Single(Builds(town, plans, mostBeds))).Type);
        Assert.Empty(Builds(town, plans, mostBeds: 11));
    }

    // Newcomers took the beds of a family that waited for its house. Two children froze in one of the measured winters.
    [Fact]
    public void Somebody_with_no_bed_gets_a_home_before_any_home_changes()
    {
        var town = Town(huts: 2);
        for (var i = 0; i < 9; i++)
        {
            town.Settler(14 + i, 60);
        }
        Plans plans = new() { Wishes = [Beds, BetterHome], WoodReserve = 0, BetterHomesFrom = 1, Climbs = true, MoreBeds = 2 };
        Assert.IsType<PlaceBuilding>(Assert.Single(Builds(town, plans, mostBeds: 10)));
        Assert.Empty(Builds(town, Climbs(BetterHome), mostBeds: 10));
    }

    // A store stands so near that the wider house has no room.
    [Fact]
    public void A_hut_in_a_narrow_street_moves_to_another_place()
    {
        var town = Town();
        var hut = town.Building(BuildingType.Hut, 40, 40);
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Mill, 36 + (6 * (i % 2)), 34 + (9 * (i / 2)));
        }
        Assert.NotEqual(Refusal.None, Demolishing.CheckReplace(town.World, hut, new(BuildingType.TimberHouse)));
        var orders = Builds(town, Climbs(BetterHome), mostBeds: 5);
        Assert.Equal(BuildingType.TimberHouse, Assert.Single(orders.OfType<PlaceBuilding>()).Type);
        Assert.Equal(new Demolish(hut.Id), Assert.Single(orders.OfType<Demolish>()));
    }

    [Fact]
    public void A_town_with_nothing_else_to_do_builds_the_better_place_when_another_one_works_meanwhile()
    {
        var town = Town(known: [Piece.WellPulley]);
        town.World.Destroy(town.World.All<Building>().First(item => item.Component.Type == BuildingType.Well).Entity);
        town.Building(BuildingType.Quarry, 60, 20);
        town.Building(BuildingType.Kiln, 60, 30);
        town.Building(BuildingType.ClayPit, 60, 40);
        town.Building(BuildingType.WoodCamp, 30, 60);
        town.Tree(40, 70);
        var well = town.Building(BuildingType.DugWell, 30, 30);
        Assert.Empty(Builds(town, Climbs()));
        town.Building(BuildingType.Well, 40, 60);
        Assert.Equal(new Replace(well.Id, BuildingType.Well), Assert.Single(Builds(town, Climbs())));
        Assert.Empty(Builds(town, new() { Wishes = [], WoodReserve = 0 }));
    }

    [Fact]
    public void The_large_temple_gets_its_own_place_when_the_shrine_has_too_little_room()
    {
        var town = Town(known: [Piece.Wedges, Piece.Arch]);
        town.World.Set(town.World.All<Building>()[0].Entity, new Stock(Amounts.Of((Good.Wood, 60), (Good.Block, 40), (Good.Bricks, 60))));
        town.Building(BuildingType.BlockQuarry, 60, 10);
        town.Building(BuildingType.Quarry, 70, 10);
        town.Building(BuildingType.Shrine, 40, 40);
        for (var i = 0; i < 4; i++)
        {
            town.Building(BuildingType.Mill, 36 + (6 * (i % 2)), 34 + (10 * (i / 2)));
        }
        Assert.Equal(BuildingType.Temple, Assert.IsType<PlaceBuilding>(Assert.Single(Builds(town, Climbs()))).Type);
        town.Building(BuildingType.Temple, 70, 70);
        Assert.Empty(Builds(town, Climbs()));
    }
}
