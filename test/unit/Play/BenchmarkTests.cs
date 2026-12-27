using System.Text.Json;
using Terra.Play.Benchmark;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests;

public sealed class BenchmarkTests
{
    [Fact]
    public void A_curve_goes_through_its_points_and_never_beyond_them()
    {
        var curve = new SmoothCurve([0, 2, 3, 7], [1, 5, 5, -2]);
        Assert.Equal([1, 5, 5, -2], ((double[])[0, 2, 3, 7]).Select(curve.At).Select(value => Math.Round(value, 6)));
        Assert.Equal((1, -2), (curve.At(-9), curve.At(99)));
        Assert.All(Enumerable.Range(0, 700), i => Assert.InRange(curve.At(i / 100.0), -2.000001, 5.000001));
    }

    [Fact]
    public void The_camera_never_jumps_and_never_changes_its_speed_at_once()
    {
        const double step = 1 / 60.0;
        double[] Values(double at) => Trip.At(at) is var pose ? [pose.X / 40, pose.Z / 40, Math.Log(pose.Zoom), pose.Turn / 30, pose.Tilt / 30, pose.Hour] : [];
        for (var at = 0.0; at < Trip.Seconds - (2 * step); at += step)
        {
            var (a, b, c) = (Values(at), Values(at + step), Values(at + (2 * step)));
            for (var i = 0; i < a.Length; i++)
            {
                Assert.InRange(Math.Abs(b[i] - a[i]) / step, 0, 2.6);
                Assert.InRange(Math.Abs(c[i] - (2 * b[i]) + a[i]) / step, 0, 0.12);
            }
        }
    }

    [Fact]
    public void The_trip_takes_about_a_minute_and_shows_each_part_and_a_whole_day()
    {
        Assert.InRange(Trip.Seconds, 50, 59);
        Assert.Equal(0, Trip.Parts[0].From);
        Assert.All(Trip.Parts, part => Assert.InRange((part == Trip.Parts[^1] ? Trip.Seconds : Trip.Parts[Trip.Parts.ToList().IndexOf(part) + 1].From) - part.From, 4, 14));
        Assert.Equal(Trip.Parts.Count - 1, Trip.PartAt(Trip.Seconds));
        Assert.Equal(1, Trip.PartAt(Trip.Parts[1].From));
        Assert.True(Trip.At(0).Hour < 6.5 && Trip.At(Trip.Seconds).Hour > 24);
        foreach (var language in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(Trip.Parts, part => Assert.True(language.Has($"trip.{part.Name}")));
            Assert.All(Enum.GetValues<Pace>(), pace => Assert.True(language.Has($"pace.{pace}")));
        }
    }

    [Fact]
    public void The_trip_shows_the_neighbor_as_a_new_game_has_one()
    {
        var world = NewGame.Create(GameChoices.Land(Trip.Map) with { Neighbors = [Civilization.Rome] }, []);
        var start = world.All<Land>()[0].Component.Start;
        var other = Assert.Single(world.All<City>()).Component.Middle;
        var (east, south) = ((other.X - start.X) / 1000.0, (other.Z - start.Z) / 1000.0);
        var part = Trip.Parts.ToList().FindIndex(part => part.Name == "neighbor");
        var nearest = Enumerable.Range(0, (int)(Trip.Seconds * 10)).Select(i => i / 10.0).MinBy(at => Math.Abs(Trip.At(at).X - east) + Math.Abs(Trip.At(at).Z - south));
        Assert.Equal(part, Trip.PartAt(nearest));
        Assert.InRange(Math.Abs(Trip.At(nearest).X - east) + Math.Abs(Trip.At(nearest).Z - south), 0, 20);
    }

    // The name of a part is on the page of the result, so its picture must show the same thing.
    [Fact]
    public void The_winter_begins_with_snow_and_with_the_light_of_the_morning()
    {
        var pose = Trip.At(Trip.Parts.Single(part => part.Name == "winter").From);
        Assert.InRange(pose.Year, 0.82, 0.9);
        Assert.InRange(pose.Hour, 29.5, 40);
    }

    [Theory]
    [InlineData("Escape", false, true)]
    [InlineData("Enter", false, true)]
    [InlineData("KpEnter", false, true)]
    [InlineData("Space", false, true)]
    [InlineData("Enter", true, false)]
    [InlineData("Alt", false, false)]
    [InlineData("Tab", true, false)]
    [InlineData("Shift", false, false)]
    [InlineData("Print", false, false)]
    [InlineData("Meta", false, false)]
    public void Only_a_clear_key_ends_the_trip(string key, bool isWithAnother, bool ends) => Assert.Equal(ends, Trip.IsEndedBy(key, isWithAnother));

    [Fact]
    public void The_log_gives_the_average_and_the_slow_frames_of_each_part()
    {
        var log = new FrameLog();
        for (var i = 0; i < 300; i++)
        {
            // Ten frames are slow, together, in the second part.
            var isSlow = i is >= 250 and < 260;
            log.Add(new(i / 50.0, i < 200 ? 0 : 1, isSlow ? 0.1 : 0.01, 0.002, 0.006, i < 200 ? 1_000 : 3_000, 7));
        }
        var result = log.Finish([0.004, 0.008], [new("other", 1.5)]);
        Assert.Equal(300 / (2.9 + 1), result.Fps, 1);
        Assert.Equal(10, result.Slowest1, 3);
        Assert.Equal(2, result.Parts.Count);
        Assert.Equal((100, 1_000, 7), (Math.Round(result.Parts[0].Fps), result.Parts[0].Triangles, result.Parts[0].DrawCalls));
        Assert.Equal((2, 6), (Math.Round(result.Parts[0].CpuMs, 3), Math.Round(result.Parts[0].GpuMs, 3)));
        Assert.Equal((6, 8), (Math.Round(result.RulesMs, 3), Math.Round(result.SlowestRulesMs, 3)));

        // The slowest moment is a short time and not one frame, because one frame can be bad luck.
        Assert.InRange(result.Moment.At, 4.9, 5.3);
        Assert.Equal(Trip.Parts[1].Name, result.Moment.Part);
        Assert.InRange(result.Moment.Fps, 10, 30);
        var json = JsonDocument.Parse(result.ToJson()).RootElement;
        Assert.Equal("other", json.GetProperty("disturbedBy")[0].GetProperty("name").GetString());
        Assert.Equal(("Good", 76.92), (json.GetProperty("pace").GetString(), json.GetProperty("fps").GetDouble()));
    }

    [Theory]
    [InlineData(70, 45, Pace.Great)]
    [InlineData(70, 20, Pace.Good)]
    [InlineData(35, 22, Pace.Good)]
    [InlineData(51, 9, Pace.Good)]
    [InlineData(30, 8, Pace.Good)]
    [InlineData(29.6, 25, Pace.Good)]
    [InlineData(29.4, 25, Pace.Tight)]
    [InlineData(14.5, 9, Pace.Tight)]
    [InlineData(20, 12, Pace.Tight)]
    [InlineData(12, 9, Pace.Slow)]
    public void A_plain_word_says_how_well_it_goes(double fps, double slowest, Pace pace) => Assert.Equal(pace, FrameLog.PaceOf(fps, slowest));

    [Fact]
    public void Another_program_disturbs_only_when_it_works_hard()
    {
        Dictionary<int, (string, TimeSpan)> before = new() { [1] = ("a", TimeSpan.FromSeconds(5)), [2] = ("b", TimeSpan.Zero), [3] = ("me", TimeSpan.Zero) };
        Dictionary<int, (string, TimeSpan)> after = new()
        {
            [1] = ("a", TimeSpan.FromSeconds(6)),
            [2] = ("b", TimeSpan.FromSeconds(12)),
            [3] = ("me", TimeSpan.FromSeconds(50)),
            [4] = ("new", TimeSpan.FromSeconds(30)),
        };
        Assert.Equal([new("new", 3), new("b", 1.2)], OtherPrograms.Between(before, after, 10, 3));
    }

    [Fact]
    public void The_clock_tells_how_long_the_rules_took()
    {
        using var clock = new GameClock(new World(1, []), [], false);
        clock.Update(0.55);
        Assert.Equal(5, clock.TakeTimes().Count);
        Assert.Empty(clock.TakeTimes());
    }
}
