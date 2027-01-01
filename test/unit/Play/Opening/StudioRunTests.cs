using Terra.Play.Opening;
using Xunit;

namespace Terra.Play.Tests.Opening;

/// <summary>The picture follows the sound, also when the computer is busy with the loading. The player can end it.</summary>
public sealed class StudioRunTests
{
    private const double Long = 5.75;
    private const double Picture = 1 / 60.0;

    [Fact]
    public void With_no_sound_it_goes_with_the_clock_and_ends()
    {
        var run = new StudioRun(Long);
        var seconds = Pass(run, 100, () => null);
        Assert.True(run.IsOver);
        Assert.Equal(0, run.Strength);
        Assert.InRange(seconds, Long - 0.05, Long + 0.05);
    }

    [Fact]
    public void After_a_long_picture_it_comes_back_to_the_sound_with_no_jump()
    {
        var run = new StudioRun(Long);
        var heard = 0.0;
        for (var i = 0; i < 60; i++)
        {
            // The sound goes on in its own thread while one step of the loading holds the picture.
            var delta = i == 20 ? 0.3 : Picture;
            heard += delta;
            var before = run.Time;
            run.Pass(delta, heard);
            Assert.InRange(run.Time - before, 0, StudioRun.LongestStep * 2);
        }
        Assert.Equal(heard, run.Time, 2);
    }

    [Fact]
    public void A_sound_that_stands_still_does_not_hold_it()
    {
        var run = new StudioRun(Long);
        Assert.InRange(Pass(run, 100, () => 0), Long, Long + 1);
    }

    [Fact]
    public void The_player_can_end_it_and_it_still_goes_away_softly()
    {
        var run = new StudioRun(Long);
        Pass(run, 1, () => null);
        Assert.Equal(1, run.Strength);
        run.Skip();
        run.Pass(Picture, null);
        Assert.InRange(run.Strength, 0.9, 1);
        Assert.InRange(Pass(run, 10, () => null), 0.1, 0.5);
        Assert.True(run.IsOver);

        // A second key in the last moment makes it no longer.
        var late = new StudioRun(Long);
        Pass(late, Long - 0.1, () => null);
        late.Skip();
        Assert.InRange(Pass(late, 10, () => null), 0, 0.12);
    }

    private static double Pass(StudioRun run, double seconds, Func<double?> heard)
    {
        var passed = 0.0;
        while (passed < seconds && !run.IsOver)
        {
            run.Pass(Picture, heard());
            passed += Picture;
        }
        return passed;
    }
}
