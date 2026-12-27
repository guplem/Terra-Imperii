using System.Numerics;
using Terra.Play.Life;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>A bird flies and lands softly, and on the ground it hops around the others.</summary>
public sealed class BirdTests
{
    private const float Step = 1f / 60;

    public static TheoryData<Vector3, Vector3, float> Ways => new()
    {
        { new(0, 6, 0), new(70, 9, 20), 12 },
        { new(0, 0, 0), new(-60, 7, 90), -14 },
        { new(5, 8, 5), new(5, 0, 60), 9 },
        { new(0, 0, 0), new(9, 0, 0), 3 },
    };

    [Theory]
    [MemberData(nameof(Ways))]
    public void A_flight_goes_from_seat_to_seat_with_no_jump(Vector3 from, Vector3 to, float side)
    {
        var flight = new BirdFlight(from, to, side, 6, 10, 1);
        Assert.True(Vector3.Distance(from, flight.Pose(0).Place) < 0.01f);
        Assert.True(Vector3.Distance(to, flight.Pose(flight.Seconds).Place) < 0.01f);
        var before = flight.Pose(0);
        Assert.Equal(0, before.Pitch, 0.01f);
        for (var time = Step; time < flight.Seconds + BirdFlight.FoldSeconds; time += Step)
        {
            var now = flight.Pose(time);
            Assert.True(Vector3.Distance(before.Place, now.Place) < 11.5f * Step, $"It jumps at {time}.");
            Assert.True(Vector3.Dot(before.Way, now.Way) > 0.97f, $"It turns at once at {time}.");
            Assert.True(MathF.Abs(before.Pitch - now.Pitch) < 0.12f, $"It tips at {time}.");
            Assert.True(now.Place.Y > MathF.Min(from.Y, to.Y) - 0.01f, $"It is too low at {time}.");
            before = now;
        }
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void It_brakes_with_open_wings_and_closes_them_when_it_stands(Vector3 from, Vector3 to, float side)
    {
        var flight = new BirdFlight(from, to, side, 6, 10, 1);
        var brake = flight.Pose(flight.Seconds - 0.1f);
        Assert.True(brake is { Flare: > 0.99f, Fold: < 0.01f, Beat: > 0.99f, Pitch: > 0.5f }, $"{brake}");
        var last = Vector3.Distance(flight.Pose(flight.Seconds - 0.1f).Place, to) / 0.1f;
        Assert.True(last < 1.2f, $"It lands with {last} m/s.");
        var stands = flight.Pose(flight.Seconds + BirdFlight.FoldSeconds);
        Assert.True(stands is { Fold: > 0.99f, Flare: > 0.99f, Pitch: < 0.01f, Roll: 0 }, $"{stands}");
        Assert.Equal(1, flight.Pose(0).Fold);
    }

    [Fact]
    public void It_beats_its_wings_and_glides_and_leans_into_the_turn()
    {
        var flight = new BirdFlight(new(0, 6, 0), new(120, 6, 0), 20, 6, 10, 0);
        var poses = Enumerable.Range(0, (int)(flight.Seconds / Step)).Select(i => flight.Pose(i * Step)).ToList();
        Assert.Contains(poses, pose => pose.Beat < 0.05f);
        Assert.True(poses.Count(pose => pose.Beat > 0.9f) > poses.Count / 3);

        // It starts to the right of the way and comes back, so all the time it turns to the left.
        Assert.True(poses.Max(pose => pose.Roll) < 0.01f);
        Assert.True(poses.Min(pose => pose.Roll) < -0.05f);
    }

    [Fact]
    public void Birds_on_the_ground_hop_and_pick_and_never_stand_in_each_other()
    {
        const float room = 0.2f;
        const float wide = 2;
        var random = new Random(3);
        var stone = new Round(new(0.6f, 0), 0.4f);
        var birds = Enumerable.Range(0, 7).Select(_ => new Hopper(random.NextSingle)).ToArray();
        for (var i = 0; i < birds.Length; i++)
        {
            birds[i].Land(new Vector2(MathF.Cos(i), MathF.Sin(i)) * 1.6f, i);
        }
        var starts = birds.Select(bird => bird.At).ToArray();
        var (pecks, hops) = (0, 0);
        for (var time = 0f; time < 90; time += Step)
        {
            foreach (var bird in birds)
            {
                var before = bird.At;
                bird.Live(Step, Vector2.Zero, wide, room, [stone, .. birds.Where(other => other != bird).Select(other => new Round(other.At, room))]);
                Assert.True(Vector2.Distance(before, bird.At) < Hopper.Hop / 5, "It jumps.");
                Assert.True(bird.At.Length() < wide + 1, "It goes away.");
                Assert.True(Vector2.Distance(bird.At, stone.Middle) > stone.Radius, "It is in the stone.");
                pecks += bird.Peck > 0.9f ? 1 : 0;
                hops += bird.Lift > 0.9f ? 1 : 0;
            }
            var nearest = birds.SelectMany((bird, i) => birds.Skip(i + 1).Select(other => Vector2.Distance(bird.At, other.At))).Min();
            Assert.True(nearest > room, $"Two birds are {nearest} m apart.");
        }
        Assert.True(pecks > 0 && hops > 0);
        Assert.All(birds.Zip(starts), pair => Assert.True(Vector2.Distance(pair.First.At, pair.Second) > 0.1f));
    }

    [Fact]
    public void A_bird_that_hears_something_ends_its_hop_and_begins_no_other()
    {
        var random = new Random(9);
        for (var i = 0; i < 60; i++)
        {
            var bird = new Hopper(random.NextSingle);
            bird.Land(Vector2.Zero, 0);
            for (var time = 0f; time < 1.5f + (i * 0.05f); time += Step)
            {
                bird.Live(Step, Vector2.Zero, 2, 0.2f, []);
            }
            for (var time = 0f; time < Hopper.StopSeconds; time += Step)
            {
                bird.Stop(Step);
            }
            var at = bird.At;
            Assert.Equal((0, 0), (bird.Lift, bird.Peck));
            bird.Stop(1);
            Assert.Equal((0, 0, at), (bird.Lift, bird.Peck, bird.At));
        }
    }

    [Fact]
    public void A_bird_on_a_tree_only_turns()
    {
        var random = new Random(5);
        var bird = new Hopper(random.NextSingle);
        bird.Land(Vector2.One, 0);
        for (var time = 0f; time < 40; time += Step)
        {
            bird.Live(Step, Vector2.Zero, 0, 0.2f, []);
            Assert.Equal(Vector2.One, bird.At);
            Assert.Equal(0, bird.Peck);
        }
        Assert.NotEqual(0, bird.Heading);
    }
}
