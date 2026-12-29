using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class ForestSiteTests
{
    private static (SmallTown Town, Entity[] Trees) InTheForest(int people)
    {
        var town = new SmallTown();
        Entity[] trees = [town.Tree(30, 30), town.Tree(31, 31), town.Tree(40, 40)];
        for (var i = 0; i < people; i++)
        {
            town.Person(26 + i, 36);
        }
        return (town, trees);
    }

    [Fact]
    public void Free_people_cut_the_trees_of_a_site_and_build_with_their_logs()
    {
        var (town, trees) = InTheForest(3);
        town.Order(new PlaceBuilding(BuildingType.WoodCamp, 30, 30, 0));
        town.Run(1);
        var site = town.World.All<Site>().Single().Entity;
        town.Until(() => !town.World.Has<Site>(site), 4_000);
        Assert.Equal([false, false, true], trees.Select(tree => town.World.Has<Tree>(tree)));
        Assert.Equal(8, town.Total(Good.Wood) + BuildingKinds.Of(BuildingType.WoodCamp, Civilization.Rome).Cost[Good.Wood]);
    }

    [Fact]
    public void Nobody_builds_before_the_last_tree_of_the_site_is_down()
    {
        var (town, trees) = InTheForest(0);
        var site = town.Site(BuildingType.WoodCamp, 30, 30);
        town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 4))));
        Assert.Equal(2, town.World.All<Felling>().Count);
        town.World.Destroy(trees[0]);
        Assert.False(Construction.CanBuild(town.World, site));
        town.World.Destroy(trees[1]);
        Assert.True(Construction.CanBuild(town.World, site));
    }

    [Fact]
    public void The_trees_of_a_cancelled_site_stay()
    {
        var (town, trees) = InTheForest(3);
        var site = town.Site(BuildingType.WoodCamp, 30, 30);
        town.Order(new CancelSite(site.Id));
        town.Run(1_500);
        Assert.All(trees, tree => Assert.True(town.World.Has<Tree>(tree)));
        Assert.Empty(town.World.All<Felling>());
    }

    [Fact]
    public void The_trees_of_a_new_field_are_cut_too()
    {
        var (town, _) = InTheForest(3);
        town.Building(BuildingType.Store, 20, 30, 0, (Good.Wood, 10), (Good.Clay, 6));
        town.Run(1);
        town.Order(new PlaceFarm(34, 30, 0, new([new Cell(33, 31), new Cell(32, 31), new Cell(31, 31)])));
        town.Until(() => town.World.All<Building>().Count == 2 && town.World.All<Site>().Count == 0, 5_000);
        Assert.Equal(2, town.World.All<Tree>().Count);
    }
}
