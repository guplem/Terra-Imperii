using System.Numerics;
using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Trails;
using Terra.Sim.Terrain;
using Terra.Sim.Trails;
using Xunit;

namespace Terra.Play.Tests;

public sealed class FordTests
{
    public static TheoryData<string> Maps => [.. NewGame.Maps, "1", "2", "12"];

    private static Land LandOf(string map) =>
        NewGame.Create(ulong.TryParse(map, out var seed) ? GameChoices.Land(seed) : GameChoices.At(map), []).All<Land>()[0].Component;

    /// <summary>The rules give the river two fords, and Barcelona has nine in its two rivers. A person can walk in a straight line over the middle of each one.</summary>
    [Theory]
    [MemberData(nameof(Maps))]
    public void Each_river_has_its_fords_from_bank_to_bank(string map)
    {
        var land = LandOf(map);
        var fords = Fords.Of(land);
        Assert.Equal(map == "barcelona" ? 9 : 2, fords.Count);
        foreach (var ford in fords)
        {
            Assert.InRange(ford.Reach, 3, 9);
            Assert.InRange(ford.Along, 3, 9);
            for (var across = -ford.Reach - 2; across <= ford.Reach + 2; across += 0.5f)
            {
                var at = ford.At(across, 0);
                Assert.True(land.StepCost((int)(at.X / 2), (int)(at.Y / 2)) > 0, $"closed at {across} of {ford}");
                var ground = land.GroundAt((int)(at.X * 1000), (int)(at.Y * 1000));
                Assert.True(MathF.Abs(MathF.Abs(across) - ford.Reach) < 1.5f || ground == Ground.River == MathF.Abs(across) < ford.Reach, $"{ground} at {across} of {ford}");
            }
        }
    }

    [Fact]
    public void A_place_of_the_ford_goes_to_the_map_and_back()
    {
        var ford = new Ford(new(40, 30), new(0.6f, 0.8f), 5, 6);
        var back = ford.From(ford.At(3, -2));
        Assert.Equal(3, back.X, 3);
        Assert.Equal(-2, back.Y, 3);
        Assert.True(ford.Holds(ford.At(4.9f, 5.9f)));
        Assert.False(ford.Holds(ford.At(5.1f, 0)));
        Assert.True(ford.Holds(ford.At(5.1f, 0), 1));
    }

    [Fact]
    public void A_worn_way_goes_to_the_ford_on_both_banks_and_ends_in_the_grass()
    {
        var ford = new Ford(new(60, 60), Vector2.UnitX, 5, 6);
        var picture = new WornPicture(60, [ford]).Paint(new([]));
        int At(float across, float along) => ford.At(across, along) is var at ? picture[((int)(at.Y / 2) * 60) + (int)(at.X / 2)] : 0;
        Assert.InRange(At(7, 0), 120, 220);
        Assert.InRange(At(-7, 0), 120, 220);
        Assert.True(At(13, 0) < At(7, 0));
        Assert.Equal(0, At(30, 0));
        Assert.Equal(0, At(7, 12));
    }

    /// <summary>The drawn map of a new game shows a bright way over the river at each ford.</summary>
    [Fact]
    public void The_drawn_map_has_a_sign_at_each_ford()
    {
        const int side = 320;
        var world = NewGame.Create(GameChoices.Land(2), []);
        var land = world.All<Land>()[0].Component;
        var pixels = new LandDrawing(world).Small(MapStyle.Atlas, side);
        Assert.All(Fords.Of(land), ford =>
        {
            var middle = ford.Middle * 1000 * side / (land.Columns * Land.CellSize);

            // The river of the map is a soft line, so its middle can be a little beside the true one.
            var near = Enumerable.Range(0, 25).Select(i => ((((int)middle.Y + (i / 5) - 2) * side) + (int)middle.X + (i % 5) - 2) * 4);
            Assert.Contains(near, at => pixels[at] > 200 && pixels[at + 1] > 180);
        });
    }
}
