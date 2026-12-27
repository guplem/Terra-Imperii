using System.Numerics;
using Terra.Play.Life;
using Terra.Play.Pets;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The walls and roofs of the real houses that a cat of Egypt reaches.</summary>
public class ClimbTests
{
    [Theory]
    [InlineData("egypt/house")]
    [InlineData("egypt/villa")]
    [InlineData("egypt/bakery")]
    [InlineData("egypt/granary")]
    [InlineData("egypt/well")]
    public void A_cat_finds_high_places_on_a_building_of_Egypt(string name)
    {
        var map = Of(name);
        Assert.True(map.Perches.Count(perch => perch.Top.At.Y > 1.3f) >= 2);
        foreach (var perch in map.Perches)
        {
            Assert.Equal(0, perch.Start.At.Y);

            // The whole body lies on the thing. It does not hang in the air, and no jar is in it.
            for (var share = -0.24f; share <= 0.25f; share += 0.08f)
            {
                Assert.InRange(map.FineTopAt(perch.Top.Flat + (perch.Side * share)) - perch.Top.At.Y, -0.04f, 0.04f);
            }
            var at = perch.Start;
            foreach (var spot in perch.Up)
            {
                // It walks on the thing below it, and it jumps only on what a cat can reach.
                Assert.InRange(spot.At.Y - at.At.Y, -2.2f, spot.Jump ? 2.15f : 3);
                for (var share = 0f; share < 1 && !spot.Jump; share += 0.1f)
                {
                    var place = Vector3.Lerp(at.At, spot.At, share);
                    Assert.InRange(place.Y - map.TopAt(new(place.X, place.Z)), -0.3f, 0.3f);
                }
                at = spot;
            }
        }
    }

    // The nose, the back and the end of the tail pass over the edge of a wall and not through it, on the way up and down.
    [Theory]
    [InlineData("egypt/house")]
    [InlineData("egypt/villa")]
    [InlineData("egypt/bakery")]
    [InlineData("egypt/granary")]
    [InlineData("egypt/well")]
    public void No_wall_is_in_the_body_of_a_cat_that_jumps(string name)
    {
        var map = Of(name);
        foreach (var perch in map.Perches)
        {
            Jump(perch.Start, perch.Up);
            Jump(perch.Top, Spot.Back(perch.Up, perch.Start));
        }

        void Jump(Spot start, IReadOnlyList<Spot> way)
        {
            var body = new PetBody(PetKinds.Of(PetKind.Cat), act => new(act == Act.Jump ? 0.9f : 1, act == Act.Walk ? 0.4f : 0));
            var first = way[0].Flat - start.Flat;
            body.Place(start, MathF.Atan2(first.X, first.Y), PetWish.Stand);
            body.Way.AddRange(way);
            for (var i = 0; i < 3000 && body.Goes; i++)
            {
                body.Live(PetWish.Stand, 0.8f, 0.02f);
                foreach (var along in (ReadOnlySpan<float>)(body.Habit.Act == Act.Jump ? [-0.30f, -0.2f, -0.1f, 0, 0.1f, 0.22f] : []))
                {
                    var place = body.Flat + (new Vector2(MathF.Sin(body.Heading), MathF.Cos(body.Heading)) * along);

                    // The model lifts its tail in the air, and it stands on the land with the tail lower.
                    var high = along < -0.25f && body.At.Y > 0.05f ? 0.3f : 0.12f;
                    Assert.True(map.FineTopAt(place) < body.At.Y + high, $"{name}: {along} of the body at {body.At} is in a wall of {map.FineTopAt(place)}, {body.Habit.Moment}, from {start.At} by {string.Join(" ", way.Select(spot => spot.At))}");
                }
            }
            Assert.False(body.Goes);
        }
    }

    private static ClimbMap Of(string name)
    {
        var file = new Glb(name);
        return new([.. file.Triangles("Body").SelectMany(t => t).Select(Plain)], [.. file.Triangles("Roof").SelectMany(t => t).Select(Plain)]);
    }

    private static Vector3 Plain(Godot.Vector3 v) => new(v.X, v.Y, v.Z);
}
