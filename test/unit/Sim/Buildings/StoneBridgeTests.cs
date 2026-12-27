using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Xunit;

namespace Terra.Sim.Tests.Buildings;

public sealed class StoneBridgeTests
{
    private const int West = 29;

    // The wet cells begin at the column 29, and there is one more than the width.
    private static SmallTown WithRiver(int width) =>
        new(ground: (c, _) => c >= 30 && c < 30 + width ? Ground.River : Ground.Grass);

    private static Building Planned(SmallTown town, int turn = 1) =>
        Crossings.Plan(town.World, BuildingType.StoneBridge, new(turn == 1 ? 26 : 37, 20), turn);

    private static Refusal Check(SmallTown town, Building plan) => Placement.Check(town.World, plan, Ownership.FirstCity);

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void It_is_two_cells_wide_and_has_a_ramp_of_two_cells_on_each_bank(int turn)
    {
        var town = WithRiver(4);
        var plan = Planned(town, turn);
        Assert.Equal((West - 2, 9, 2), (plan.Column, plan.Columns, plan.Rows));
        Assert.Equal(turn == 1 ? West - 2 : West + 6, plan.Entrance.C);
        Assert.Equal(Refusal.None, Check(town, plan));
    }

    [Fact]
    public void It_crosses_24_metres_of_water_and_no_more()
    {
        var (widest, wider) = (WithRiver(11), WithRiver(12));
        Assert.Equal((16, Refusal.None), (Planned(widest).Length, Check(widest, Planned(widest))));
        Assert.Equal(Refusal.TooWide, Check(wider, Planned(wider)));
    }

    [Fact]
    public void It_waits_for_the_knowledge_of_the_arch()
    {
        var town = WithRiver(4);
        town.Run(1);
        Assert.Equal(Refusal.NotKnown, Check(town, Planned(town)));
        KnowledgeRules.Teach(town.World, [Piece.Arch]);
        Assert.Equal(Refusal.None, Check(town, Planned(town)));
    }

    [Fact]
    public void The_wood_below_the_arches_comes_back_when_the_bridge_is_ready()
    {
        var town = WithRiver(4);
        var site = Construction.Found(town.World, Planned(town), false);
        var kind = town.World.Get<Building>(site).Kind;
        town.World.Set(site, new Stock(kind.Cost));
        Construction.Build(town.World, site, kind.Work - 1);
        Assert.Empty(town.World.All<Pile>());
        Construction.Build(town.World, site, 1);
        Assert.False(town.World.Has<Site>(site));
        Assert.True(kind.Cost[Good.Wood] > 0);
        Assert.Equal((kind.Cost[Good.Wood], 0), (town.Total(Good.Wood), town.Total(Good.Stone)));

        // It lies on the bank and not in the way over the bridge.
        Assert.All(town.World.All<Pile>(), pile => Assert.False(town.World.Get<Building>(site).Holds(town.World.Get<Position>(pile.Entity))));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void The_wood_lies_where_the_builders_put_it(int turn)
    {
        var town = WithRiver(4);
        var bridge = Planned(town, turn);
        var site = Construction.Found(town.World, bridge, false);
        town.World.Set(site, new Stock(bridge.Kind.Cost));
        Construction.Build(town.World, site, bridge.Kind.Work);
        var at = town.World.Get<Position>(town.World.All<Pile>().Single().Entity);

        // On the side of the crew, and before the first stone.
        Assert.InRange(Math.Abs(at.Z - bridge.Middle.Z), Crossings.StackAside - 1_000, Crossings.StackAside + 1_000);
        Assert.Equal(turn == 1, at.Z > bridge.Middle.Z);
        Assert.InRange(Math.Abs(at.X - bridge.Middle.X) - (bridge.Kind.Depth * 1_000), 1_000, 4_000);
    }

    [Fact]
    public void Nobody_gets_the_wood_a_second_time()
    {
        var town = WithRiver(4);
        var bridge = Construction.Found(town.World, Planned(town), true);
        var kind = town.World.Get<Building>(bridge).Kind;
        town.Person(24, 22);
        town.Order(new Terra.Sim.Orders.Demolish(bridge.Id));
        town.Until(() => !town.World.Has<Building>(bridge), 100_000);
        Assert.Equal((0, kind.Cost[Good.Stone] / 2), (town.Total(Good.Wood), town.Total(Good.Stone)));
    }

    [Fact]
    public void A_cart_brings_goods_over_it()
    {
        var town = WithRiver(4);
        var store = town.Building(BuildingType.Store, 20, 28, 1);
        Construction.Found(town.World, Crossings.Plan(town.World, BuildingType.StoneBridge, new(26, 34), 1), true);
        town.Run(1);
        var cart = town.World.All<Carrier>().Single().Entity;
        Piles.Drop(town.World, SmallTown.At(44, 34), Good.Stone, 8);
        town.Person(24, 34);
        var isOver = false;
        town.Until(
            () =>
            {
                isOver |= Cell.Of(town.World.Get<Position>(cart)).C is >= 30 and < 34;
                return town.Stored(store, Good.Stone) == 8;
            },
            6_000);
        Assert.True(isOver);
    }

    [Fact]
    public void A_walker_uses_both_lanes_but_never_the_side()
    {
        var town = WithRiver(4);
        Construction.Found(town.World, Planned(town), true);
        var ways = new Ways();
        Assert.True(ways.IsOpen(town.World, new(31, 19), new(31, 20)));
        Assert.False(ways.IsOpen(town.World, new(27, 20), new(27, 21)));
        Assert.False(ways.IsOpen(town.World, new(27, 19), new(27, 18)));
        Assert.True(ways.IsOpen(town.World, new(26, 19), new(27, 19)));
    }
}
