using Terra.Measure;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Measure;

// The numbers that a change of the work compares before and after.
public sealed class TownFlowTests
{
    [Fact]
    public void It_measures_a_site_and_the_loads_that_go_there()
    {
        var world = StartCheck.Village(1);
        var place = GrownCity.Find(world, Cell.Of(Placement.TheLand(world).Start), BuildingType.Hut)!;
        OrderSystem.Give(world, new PlaceBuilding(BuildingType.Hut, place.Column, place.Row, place.Turn));
        var flow = new TownFlow();
        while (world.Now < 2_000 || world.All<Site>().Count > 0)
        {
            Assert.True(world.Now < 20_000, "Nobody built the hut.");
            world.Tick();
            flow.See(world);
        }
        world.Tick();
        flow.See(world);
        var (type, ticks) = Assert.Single(flow.Sites);
        Assert.Equal(BuildingType.Hut, type);
        Assert.InRange(ticks, 100, world.Now);
        Assert.True(flow.Loads > 1, $"{flow.Loads} loads.");
        Assert.InRange(flow.Metres / flow.Loads, 1, 200);
        Assert.InRange(flow.Changes, 0, 200);
    }

    [Fact]
    public void A_mill_waits_while_the_grain_lies_in_the_store_and_not_when_it_has_some()
    {
        var world = StartCheck.Village(1);
        var place = GrownCity.Find(world, Cell.Of(Placement.TheLand(world).Start), BuildingType.Mill)!;
        var mill = Village.Put(world, place, Ownership.FirstCity);
        var store = world.All<Building>().First(item => item.Component.Role == Role.Store).Entity;
        world.Set(store, new Stock(Amounts.Of((Good.Grain, 6))));
        var flow = new TownFlow();
        flow.See(world);
        Assert.Equal((1, 1, 1), (flow.Looks, flow.Waiting, flow.WaitingForCarry));
        world.Set(mill, new Stock(Amounts.Of((Good.Grain, 6))));
        flow.See(world);
        Assert.Equal((2, 1, 1), (flow.Looks, flow.Waiting, flow.WaitingForCarry));
        foreach (var (entity, _) in world.All<Stock>().ToArray())
        {
            world.Set(entity, Stock.Empty);
        }
        flow.See(world);
        Assert.Equal((3, 2, 1), (flow.Looks, flow.Waiting, flow.WaitingForCarry));
    }
}
