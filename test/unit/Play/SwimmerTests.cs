using Terra.Play.Work;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Xunit;

namespace Terra.Play.Tests;

// The picture never makes somebody swim who stands on a floor.
public sealed class SwimmerTests
{
    private static readonly Position OverWater = SmallTown.At(31, 40);

    private readonly SmallTown _town = new(ground: (c, _) => c is >= 30 and <= 33 ? Ground.River : Ground.Grass);

    [Fact]
    public void A_person_in_deep_water_swims() => Assert.True(Swimmer.Is(_town.World, _town.Person(31, 40), null, false));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_builder_on_an_unfinished_bridge_does_not_swim(bool isLed)
    {
        Construction.Found(_town.World, Crossings.Plan(_town.World, BuildingType.Footbridge, new(28, 40), 1), false);

        // The body of the picture is over the water, and the rules have the builder on the bank.
        var builder = _town.Person(28, 40);
        Assert.False(Swimmer.Is(_town.World, builder, isLed ? OverWater : null, true));
        Assert.False(Swimmer.Is(_town.World, builder, null, false));
    }

    [Fact]
    public void A_person_on_a_finished_bridge_does_not_swim()
    {
        Construction.Found(_town.World, Crossings.Plan(_town.World, BuildingType.Footbridge, new(28, 40), 1), true);
        Assert.False(Swimmer.Is(_town.World, _town.Person(31, 40), null, false));
    }

    [Fact]
    public void A_led_body_swims_where_the_player_sees_it() =>
        Assert.True(Swimmer.Is(_town.World, _town.Person(28, 40), OverWater, false));
}
