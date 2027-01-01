using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

public sealed class LackWatchTests
{
    private readonly SmallTown _town = new();

    private Lack[] Look(LackWatch watch, params (Entity, Good)[] sites) =>
        [.. watch.Look(_town.World, Ownership.FirstCity, sites)];

    [Fact]
    public void AMillWithNoGrainWaitsSinceTheFirstLook()
    {
        var mill = _town.Building(BuildingType.Mill, 10, 10);
        var watch = new LackWatch();
        var first = Assert.Single(Look(watch));
        Assert.Equal((mill.Id, Good.Grain), (first.Place, first.Good));
        _town.Run(100);
        Assert.Equal(first.Since, Assert.Single(Look(watch)).Since);
    }

    [Fact]
    public void ALookLeavesTheWorldAsItIs()
    {
        _town.Building(BuildingType.Mill, 10, 10);
        var before = _town.World.StateHash();
        Look(new());
        Assert.Equal(before, _town.World.StateHash());
    }

    [Fact]
    public void NoLackWhileTheGoodIsOnItsWayOrThere()
    {
        var mill = _town.Building(BuildingType.Mill, 10, 10);
        var carrier = _town.Person(2, 2);
        _town.World.Set(carrier, new Errand(ErrandKind.Haul, mill.Id, 0, Good.Grain, 1));
        Assert.Empty(Look(new()));
        _town.World.Remove<Errand>(carrier);
        _town.World.Set(mill, new Stock(Amounts.Of((Good.Grain, 3))));
        Assert.Empty(Look(new()));
    }

    [Fact]
    public void AChainHasOnlyItsFirstCause()
    {
        var mill = _town.Building(BuildingType.Mill, 10, 10);
        _town.Building(BuildingType.Bakery, 20, 20, goods: (Good.Wood, 3));
        Assert.Equal(mill.Id, Assert.Single(Look(new())).Place);
    }

    [Fact]
    public void ASiteWaitsSinceItWasFounded()
    {
        var site = _town.Site(BuildingType.Hut, 10, 10);
        var lack = Assert.Single(Look(new(), (site, Good.Wood)));
        Assert.True(lack.IsSite);
        Assert.Equal(_town.World.Get<Site>(site).Since, lack.Since);
    }
}
