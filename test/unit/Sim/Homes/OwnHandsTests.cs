using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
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
        Assert.Equal(isCut, town.Stored(store, Good.Wood) == 40);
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
        var (town, _, _) = Edge(80);
        foreach (var (person, _) in town.World.All<Terra.Sim.Living.Needs>().ToArray())
        {
            town.World.Set(person, Terra.Sim.Living.Needs.Fresh);
        }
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
}
