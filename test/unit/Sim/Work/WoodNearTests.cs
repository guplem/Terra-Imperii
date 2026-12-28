using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Notices;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

public sealed class WoodNearTests
{
    private static readonly Building Camp = new(BuildingType.WoodCamp, 30, 30, 0);

    private static WoodSupply Near(SmallTown town, Building? camp = null) => new WoodNear(new Ways()).Of(town.World, camp ?? Camp, Ownership.FirstCity);

    // Four logs each.
    private static void Wood(SmallTown town, int trees, int column = 40)
    {
        for (var i = 0; i < trees; i++)
        {
            town.Tree(column + (i % 10 * 2), 10 + (i / 10 * 2));
        }
    }

    [Fact]
    public void A_field_a_few_trees_and_a_wood_give_three_answers()
    {
        var town = new SmallTown(100);
        Assert.Equal(0, Near(town).Tenths);
        Wood(town, 10);
        var few = Near(town);
        Assert.Equal(40, few.Logs);
        Assert.InRange(few.Tenths, 1, 9);
        Wood(town, 140);
        Assert.True(Near(town).IsLasting);
    }

    [Fact]
    public void Nobody_counts_trees_over_a_river_or_too_far_away()
    {
        var town = new SmallTown(200, ground: (c, _) => c is >= 60 and < 70 ? Ground.River : Ground.Grass);
        Wood(town, 20, 72);
        town.Tree(30, 150);
        Assert.Equal(0, Near(town).Logs);
    }

    [Fact]
    public void Two_camps_share_the_trees_and_a_camp_does_not_share_with_itself()
    {
        var town = new SmallTown(100);
        Wood(town, 20);
        var own = town.Building(BuildingType.WoodCamp, 30, 30);
        Assert.Equal(80, new WoodNear(new Ways()).Of(town.World, Camp, Ownership.FirstCity, own).Logs);
        Assert.Equal(40, Near(town, Camp with { Column = 40, Row = 40 }).Logs);
    }

    [Fact]
    public void A_young_tree_counts_in_its_last_year()
    {
        var town = new SmallTown(100);
        var young = town.World.Create();
        town.World.Set(young, SmallTown.At(40, 30));
        town.World.Set(young, new Sapling(TreeKind.Broadleaf, 1000, 0, town.World.Now));
        Assert.Equal(0, Near(town).Soon);
        town.World.Set(young, new Sapling(TreeKind.Broadleaf, 1000, 0, town.World.Now - (5 * Calendar.TicksPerYear / 2)));
        Assert.Equal((0, 4), (Near(town).Logs, Near(town).Soon));
    }

    [Fact]
    public void A_camp_tells_before_its_last_tree_falls_and_is_quiet_beside_a_large_wood()
    {
        var town = new SmallTown(100);
        town.Settler(20, 20);
        var camp = town.Building(BuildingType.WoodCamp, 30, 30);
        Wood(town, 100);
        Notice? Few(Entity at) => town.World.All<Notice>().Select(item => item.Component).SingleOrDefault(notice => notice.Kind == NoticeKind.FewTrees && notice.Place == at.Id);
        town.Run(60);
        Assert.Null(Few(camp));
        foreach (var (tree, _) in town.World.All<Tree>().Skip(6).ToArray())
        {
            town.World.Destroy(tree);
        }
        town.Run(100);
        Assert.Equal((Severity.Info, camp.Id, 24), (Few(camp)!.Severity, Few(camp)!.Place, Few(camp)!.Count));

        // The other camp has its own notice, and the first one goes on.
        var (since, other) = (Few(camp)!.Since, town.Building(BuildingType.WoodCamp, 80, 80));
        town.Tree(85, 85);
        town.Run(200);
        Assert.True(Few(other)!.Since > since);
        Assert.Equal(since, Few(camp)!.Since);
        foreach (var (tree, _) in town.World.All<Tree>().ToArray())
        {
            town.World.Destroy(tree);
        }
        town.Run(100);
        Assert.Null(Few(camp));
        Assert.Contains(town.World.All<Notice>(), item => item.Component.Kind == NoticeKind.NoTrees);

        // One tree grew again. The player heard of this camp long ago.
        town.Tree(35, 35);
        town.Run(200);
        Assert.Equal(since, Few(camp)!.Since);
    }
}
