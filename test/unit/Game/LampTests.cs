using Godot;
using Terra.Game.Lamps;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Each light comes from a thing of the model.</summary>
public sealed class LampTests
{
    [Fact]
    public void A_building_with_no_lamp_has_no_light() => Assert.Empty(Of(0, "Door", "Work1", "Smoke"));

    [Fact]
    public void Each_lamp_gives_one_light_a_little_over_its_marker()
    {
        var lamp = Assert.Single(Of(0, "Door", "Lamp1"));
        Assert.Equal(LampKind.Oil, lamp.Kind);
        Assert.InRange(lamp.Place.Origin.Y, 2.01f, 2.2f);
    }

    [Fact]
    public void A_fire_gives_light_only_while_it_burns()
    {
        Assert.Empty(Of(0, "Fire1", "YardFire1"));
        Assert.Equal([LampKind.Hearth, LampKind.Fire], Of(1, "Fire1", "YardFire1").Select(lamp => lamp.Kind));
    }

    [Fact]
    public void The_windows_of_a_home_with_a_fire_are_warmer_and_move_more()
    {
        var (cold, warm) = (Assert.Single(Of(0, "Bed1", "Window1")), Assert.Single(Of(1, "Bed1", "Window1")));
        Assert.True(warm.Color.G < cold.Color.G);
        Assert.True(warm.Flicker > cold.Flicker);

        // The first small flame changes it only a little, so the window never jumps.
        var first = Assert.Single(Of(0.1f, "Bed1", "Window1"));
        Assert.InRange(first.Strength - cold.Strength, 0.001f, 0.02f);
    }

    [Fact]
    public void The_windows_of_a_workshop_do_not_follow_its_fire() => Assert.Equal(Of(0, "Work1", "Window1"), Of(1, "Work1", "Window1"));

    private static Lamp[] Of(float burning, params string[] markers) =>
        [.. Lamp.OfBuilding(markers.Select(name => KeyValuePair.Create(name, new Transform3D(Basis.Identity, new(1, 2, 3)))), Transform3D.Identity, burning)];
}
