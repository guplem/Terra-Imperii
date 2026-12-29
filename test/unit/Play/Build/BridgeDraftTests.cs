using Terra.Play.Build;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests.Build;

public sealed class BridgeDraftTests
{
    // The river goes from north to south, and all people live to the west of it.
    private readonly SmallTown _town = new(ground: (c, _) => c is >= 40 and < 44 ? Ground.River : Ground.Grass);
    private readonly Ways _ways = new();

    public BridgeDraftTests() => _town.Puppet(20, 20);

    private Draft Drag(Cell from, Cell? to) => Draft.Bridge(_town.World, BuildingType.Footbridge, from, to, _ways);

    [Theory]
    [InlineData(37, 47)]
    [InlineData(47, 37)]
    [InlineData(41, 41)]
    public void The_builders_begin_on_the_bank_of_the_people(int from, int to)
    {
        var draft = Drag(new(from, 20), new(to, 20));
        Assert.True(draft.Fits);
        Assert.Equal((1, 20), (draft.Building.Turn, draft.Building.Row));
        Assert.True(draft.Building.Entrance.C < 40);

        var order = Assert.IsType<PlaceBridge>(draft.Order);
        Assert.Equal(draft.Building, Crossings.Plan(_town.World, new(order.Type, order.Builders), order.From, order.Turn));
        Assert.Equal(draft.Building, Waiting.Drafts(_town.World, [order]).Single().Building);
        _town.Order(order);
        _town.Run(1);
        Assert.Equal(draft.Building, Assert.Single(_town.World.All<Building>()).Component);
    }

    [Fact]
    public void A_pointer_without_a_drag_finds_the_shortest_bridge() =>
        Assert.Equal(Drag(new(37, 20), new(47, 20)).Building, Drag(new(41, 20), null).Building);

    // Else one click builds a bridge that is outside of the picture.
    [Theory]
    [InlineData(36, Refusal.None)]
    [InlineData(30, Refusal.NothingToCross)]
    public void The_pointer_must_be_near_the_water(int column, Refusal reason) =>
        Assert.Equal(reason, Drag(new(column, 20), null).Reason);

    [Fact]
    public void A_plan_with_no_water_stays_below_the_pointer() =>
        Assert.True(Drag(new(20, 20), null).Building.Covers(new(20, 20)));

    [Fact]
    public void A_place_with_no_water_says_why() =>
        Assert.Equal(Refusal.NothingToCross, Drag(new(10, 20), new(14, 20)).Reason);

    [Fact]
    public void The_price_grows_with_the_length_and_two_bridges_cannot_cross()
    {
        var draft = Drag(new(41, 20), null);
        Assert.Equal(2 * draft.Building.Length, draft.Building.Kind.Cost[Good.Wood]);
        Assert.Equal(2 * draft.Building.Length, BuildMenu.Missing(_town.World, draft.Building.Kind.Cost)[Good.Wood]);
        Assert.Equal(Refusal.SomethingInTheWay, draft.Among([draft]).Reason);
        Assert.Null(new ForeignLand().Host(_town.World, draft));
    }

    [Fact]
    public void A_ready_bridge_has_the_commands_of_a_thing_without_a_door()
    {
        var bridge = Construction.Found(_town.World, Drag(new(41, 20), null).Building, true);
        Assert.Equal([Command.BuildAnother, Command.Demolish, Command.Center], Commands.Shared(_town.World, [bridge.Id]));
        Assert.False(Replacing.CanBecome(BuildingType.Hut, BuildingType.Footbridge));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_reason_has_words(string language)
    {
        var texts = Texts.Load(language);
        Assert.All(
            (Refusal[])[Refusal.NothingToCross, Refusal.TooWide, Refusal.BanksTooDifferent, Refusal.OnlyWayOver],
            reason => Assert.NotEqual($"refusal.{reason}", texts[$"refusal.{reason}"]));
    }

    [Fact]
    public void A_click_finds_each_part_of_a_bridge()
    {
        var bridge = Construction.Found(_town.World, Drag(new(37, 20), new(47, 20)).Building, true);
        var flat = FlatPlace.All(_town.World);
        Assert.All(_town.World.Get<Building>(bridge).Cells(), cell => Assert.Equal(new(bridge.Id, 0), flat[cell]));
    }
}
