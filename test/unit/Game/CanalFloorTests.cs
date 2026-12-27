using Godot;
using Terra.Game.Transport;
using Terra.Game.Water;
using Terra.Play.Water;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>A bridge is one cell of 2 metres over a ditch, and a cart is nearly as wide.</summary>
public sealed class CanalFloorTests
{
    private const float Ground = 5;

    // A canal along Z in the column 10, and a bridge over it from X = 20 to 22.
    private static readonly CanalFloor Floor = new(
        new ChannelShape(null, Enumerable.Range(0, 20).ToDictionary(row => new Cell(10, row), _ => new Channel(4_600, true))), [new(10, 10)]);

    [Fact]
    public void A_cart_that_turns_beside_or_on_a_bridge_stays_level()
    {
        for (var x = 18.1f; x < 24; x += 0.2f)
        {
            for (var z = 20.1f; z < 22; z += 0.2f)
            {
                for (var turn = 0; turn < 24; turn++)
                {
                    var wheels = new Vector2(x, z);
                    var place = CartPose.On(wheels, wheels + (Vector2.Right * 1.4f).Rotated(turn * Mathf.Tau / 24), Floor.BelowWheels(wheels, (_, _) => Ground));
                    Assert.Equal(1, place.Basis.Y.Y, 0.0001f);
                    Assert.Equal(Ground, place.Origin.Y);
                }
            }
        }
    }

    [Fact]
    public void A_foot_is_dry_until_the_water_comes_in_the_picture()
    {
        // The rules already have the water.
        var now = 50f;
        var shape = new ChannelShape(null, new Dictionary<Cell, Channel> { [new(10, 10)] = new(4_600, true) }, new() { Since = _ => new(50, 60) });
        var floor = new CanalFloor(shape, []) { Now = () => now };
        Assert.Equal((Ground, float.MinValue), (floor.At(21, 21, Ground), floor.WaterAt(21, 21)));
        now = 59;
        Assert.InRange(floor.At(21, 21, Ground), 4, 4.5f);
        Assert.Equal(float.MinValue, floor.WaterAt(21, 21));
        now = 63;
        Assert.Equal(4.6f, floor.WaterAt(21, 21)!.Value, 0.001f);
        Assert.Null(floor.WaterAt(30, 30));
    }

    [Fact]
    public void A_cart_in_a_new_ditch_stands_on_its_bed_and_feet_do_too()
    {
        var wheels = new Vector2(21, 31);
        Assert.InRange(Floor.BelowWheels(wheels, (_, _) => Ground)(21, 31), 4, 4.5f);
        Assert.InRange(Floor.At(21, 31, Ground), 4, 4.5f);
        Assert.Equal(Ground, Floor.At(21, 21, Ground));
    }

    [Fact]
    public void Nobody_sinks_into_the_earth_of_a_cell_that_people_still_dig()
    {
        // The ready part ends at Z = 40, and the earth of the site lies over its last metre.
        HashSet<Cell> sites = [new(10, 20)];
        var shape = new ChannelShape(null, Enumerable.Range(0, 20).ToDictionary(row => new Cell(10, row), _ => new Channel(4_600, true)), new() { Planned = sites });
        Assert.InRange(new CanalFloor(shape, []).At(21, 39.3f, Ground), 4, 4.5f);
        var floor = new CanalFloor(shape, []) { Sites = sites };
        Assert.InRange(floor.At(21, 39.6f, Ground), Ground - 0.12f, Ground);
        var last = floor.At(21, 38, Ground);
        for (var z = 38f; z < 42; z += 0.1f)
        {
            var next = floor.At(21, z, Ground);
            Assert.InRange(next - last, -0.03f, 0.2f);
            Assert.True(z < 40 || next == Ground);
            last = next;
        }
        Assert.InRange(floor.At(21, 38, Ground), 4, 4.5f);
    }
}
