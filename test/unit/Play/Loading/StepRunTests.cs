using Terra.Play.Loading;
using Xunit;

namespace Terra.Play.Tests.Loading;

/// <summary>A long work in small steps gives the thread back in time, and does all in the same order.</summary>
public sealed class StepRunTests
{
    private double _now;

    [Fact]
    public void A_turn_ends_when_its_time_is_over_and_the_next_one_goes_on()
    {
        List<int> done = [];
        var run = new StepRun(Work(done), () => _now);

        Assert.False(run.Go(0.010));
        Assert.Equal([0, 1, 2], done);
        Assert.False(run.Go(0.010));
        Assert.Equal([0, 1, 2, 3, 4, 5], done);
        Assert.True(run.Go(1));
        Assert.Equal(10, done.Count);
        Assert.True(run.Go(1));
        Assert.Equal(10, done.Count);
    }

    [Fact]
    public void It_waits_for_a_task_with_no_stop_of_the_thread()
    {
        var other = new TaskCompletionSource();
        var isDone = false;
        IEnumerable<WorkStep> Steps()
        {
            yield return new("rules", other.Task);
            isDone = true;
        }
        var run = new StepRun(Steps(), () => _now);

        Assert.False(run.Go(1));
        Assert.False(run.Go(1));
        Assert.False(isDone);
        other.SetResult();
        Assert.True(run.Go(1));
        Assert.True(isDone);
    }

    [Fact]
    public void An_error_of_a_task_reaches_the_caller()
    {
        static IEnumerable<WorkStep> Steps()
        {
            yield return new("rules", Task.FromException(new InvalidDataException("bad")));
        }

        Assert.Throws<InvalidDataException>(() => new StepRun(Steps(), () => _now).Go(1));
        Assert.Throws<InvalidDataException>(() => new StepRun(Steps(), () => _now).Finish(() => { }));
    }

    [Fact]
    public void All_at_once_gives_the_same_work()
    {
        List<int> done = [];
        new StepRun(Work(done), () => _now).Finish(() => { });

        Assert.Equal(Enumerable.Range(0, 10), done);
    }

    [Fact]
    public void It_tells_the_part_and_the_time_of_each_step()
    {
        IEnumerable<WorkStep> Steps()
        {
            _now += 1;
            yield return "land";
            _now += 3;
            yield return "city";
            _now += 2;
            yield return "city";
        }
        var run = new StepRun(Steps(), () => _now);
        List<string> parts = [];
        run.Ended += (step, seconds) => parts.Add($"{step.Part} {seconds}");
        run.Finish(() => { });

        Assert.Equal(["land 1", "city 3", "city 2"], parts);
    }

    private IEnumerable<WorkStep> Work(List<int> done)
    {
        for (var i = 0; i < 10; i++)
        {
            done.Add(i);
            _now += 0.004;
            yield return "land";
        }
    }
}
