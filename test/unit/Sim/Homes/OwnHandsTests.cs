using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Homes;

public sealed class OwnHandsTests
{
    private const int Autumn = 2 * Day;

    // One home at the edge of a wood, and a store with food and wood so many cells away.
    private static (SmallTown Town, Entity Store, Entity Home) Edge(int storeAt)
    {
        var town = new SmallTown(128);
        var store = town.Building(BuildingType.Store, 20 + storeAt, 40, 0, (Good.Bread, 80), (Good.Wood, 40));
        town.Building(BuildingType.Well, 26, 46);
        var home = town.Building(BuildingType.Hut, 20, 40);
        for (var i = 0; i < 12; i++)
        {
            town.Tree(6 + (i % 4 * 2), 38 + (i / 4 * 3));
        }
        town.WaitUntil(Autumn);
        town.Couple(22, 46);
        return (town, store, home);
    }

    [Theory]
    [InlineData(14, false)]
    [InlineData(80, true)]
    public void A_home_far_from_the_store_gets_its_wood_from_the_forest(int storeAt, bool isCut)
    {
        var (town, store, home) = Edge(storeAt);
        town.Until(() => town.Stored(home, Good.Wood) >= Pantry.WinterLogs, Day);
        Assert.Equal(isCut, town.World.All<Tree>().Count < 12);
        // A walk for bread still brings some logs along.
        Assert.Equal(isCut, town.Stored(store, Good.Wood) > 40 - Pantry.WinterLogs);
    }

    [Fact]
    public void A_home_with_no_wood_in_any_store_cuts_its_own()
    {
        var (town, store, home) = Edge(14);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80))));
        town.Until(() => town.Stored(home, Good.Wood) >= Pantry.WinterLogs, Day);
    }

    [Fact]
    public void Nobody_begins_to_cut_a_tree_in_the_evening()
    {
        var late = new SmallTown(128);
        late.Building(BuildingType.Hut, 20, 40);
        late.Tree(10, 40);
        late.WaitUntil(Autumn + Clock.NightStart - 200);
        late.Couple(22, 46);
        for (var i = 0; i < 1_500; i++)
        {
            late.Run(1);
            Assert.DoesNotContain(late.World.All<Doing>(), item => item.Component.Act.Deed == Deed.Chop);
        }
    }

    [Fact]
    public void A_hungry_home_with_no_food_in_the_city_picks_berries_for_its_own_table()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 40);
        town.Building(BuildingType.Store, 40, 40, 0, (Good.Wood, 40));
        town.Building(BuildingType.Well, 26, 46);
        town.Wild(WildType.BerryBush, 14, 44);
        town.Wild(WildType.BerryBush, 14, 46);
        town.WaitUntil(Day);
        town.Couple(22, 46);
        town.Until(() => town.World.All<Errand>().Any(item => item.Component is { Kind: ErrandKind.Gather, Why: OwnReason.NothingInStores } && item.Component.ForHome == home.Id), 400);
        town.Until(() => town.Stored(home, Good.Berries) == 2, 1_500);
    }

    [Fact]
    public void Nobody_cuts_the_trees_in_the_yards()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 40);
        town.Building(BuildingType.Well, 26, 46);
        town.Tree(18, 41);
        var wood = town.Tree(6, 40);
        town.WaitUntil(Autumn);
        town.Couple(22, 46);
        town.Until(() => town.Stored(home, Good.Wood) >= 2, 3_000);
        Assert.False(town.World.Has<Tree>(wood));
        Assert.Single(town.World.All<Tree>());
    }

    [Fact]
    public void The_rest_of_the_tree_waits_for_the_family_and_then_it_is_for_everybody()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 20, 40);
        var pile = Piles.Drop(town.World, SmallTown.At(30, 40), Good.Wood, 2);
        town.World.Set(pile, new OwnLogs(home.Id, OwnReason.StoreIsFar, town.World.Now));
        town.World.Set(home, new Household(2, false, 10, false, false));
        Assert.Equal((0, 2), (new Ledger(town.World).Available(pile, Good.Wood), new Ledger(town.World).Left(pile, Good.Wood)));
        Assert.NotEqual(pile, Piles.Drop(town.World, SmallTown.At(30, 40), Good.Wood, 1));
        town.World.Set(pile, new OwnLogs(home.Id, OwnReason.StoreIsFar, town.World.Now - OwnLogs.Lasts));
        Assert.Equal(2, new Ledger(town.World).Available(pile, Good.Wood));
    }

    [Fact]
    public void Nobody_cuts_a_tree_of_a_neighbor()
    {
        var town = new SmallTown();
        var home = town.Building(BuildingType.Hut, 10, 40);
        town.Building(BuildingType.Well, 14, 46);
        var city = town.City(40, 36);
        town.Building(BuildingType.Hut, 34, 40).For(town, city);
        var theirs = town.Tree(31, 40);
        town.WaitUntil(Autumn);
        town.Couple(12, 46);
        for (var i = 0; i < 40; i++)
        {
            town.Run(20);
            Assert.DoesNotContain(town.World.All<Errand>(), item => item.Component.Kind == ErrandKind.Chop);
        }
        town.Tree(4, 41);
        town.Until(() => town.Stored(home, Good.Wood) >= 2, 3_000);
        Assert.True(town.World.Has<Tree>(theirs));
    }

    [Fact]
    public void A_hungry_family_with_no_other_food_hunts_rabbits_with_stones()
    {
        var town = new SmallTown(128);
        var home = town.Building(BuildingType.Hut, 40, 60);
        town.Building(BuildingType.Well, 46, 66);
        Terra.Sim.Herding.WildHerds.Add(town.World, Terra.Sim.Herding.HerdType.Rabbits, SmallTown.At(70, 60), 8, 0);
        town.Couple(42, 66);
        town.Until(() => town.World.All<Errand>().Any(item => item.Component.Kind == ErrandKind.Hunt && item.Component.ForHome == home.Id), 600);
        town.Until(() => town.Stored(home, Good.Meat) > 0, Day / 2);
    }
}
