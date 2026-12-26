using Terra.Play.Build;
using Terra.Sim.Buildings;
using Xunit;

namespace Terra.Play.Tests.Build;

public sealed class DeckCrewStopTests
{
    private static DeckCrew Crew(int people, float seconds, bool isDown = false)
    {
        var crew = new DeckCrew(new(new(BuildingType.Footbridge, 10, 10, 1) { Length = 7 }), isDown);
        for (var i = 1; i <= people; i++)
        {
            crew.Join(i, new(0.4f * i, -0.5f));
        }
        crew.Pass(seconds);
        return crew;
    }

    // The faults of this test are loops with no end, so each call has a limit of time. It has its own thread, because on
    // a busy computer the shared ones begin late, and then the limit would be over before the call.
    private static T Soon<T>(Func<T> call)
    {
        var work = Task.Factory.StartNew(call, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Assert.True(work.Wait(TimeSpan.FromSeconds(150)), "It never ends.");
        return work.Result;
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(25, false)]
    [InlineData(60, false)]
    [InlineData(25, true)]
    [InlineData(60, true)]
    public void The_work_can_end_while_the_last_builders_still_bring_their_pieces_back(float seconds, bool isDown)
    {
        var crew = Crew(4, seconds, isDown);
        foreach (var person in crew.People)
        {
            crew.Leave(person);
        }
        Assert.Contains(crew.Items, crew.IsMoving);
        Assert.True(Soon(() => crew.Skip(1)));
        Assert.True(crew.IsDone);
        Assert.DoesNotContain(crew.Items, crew.IsMoving);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_job_that_cannot_end_stops_nobody_who_draws_the_bridge(int people)
    {
        var crew = Crew(people, 0);
        var job = crew.Plan.Jobs.Where(job => !job.IsHaul).ElementAt(12);
        job.Wait(job, job.Seconds + 1);
        Assert.Equal(DeckCrew.Forever, Soon(crew.SecondsLeft));
        Soon(() => crew.Skip(0.5f));
        Assert.False(crew.IsDone);
        Assert.Contains(crew.Items, crew.IsPlaced);

        // The rules say that the bridge is ready.
        Soon(() =>
        {
            if (people > 0)
            {
                crew.Follow(1, 0.1f);
            }
            return people > 0 || crew.Skip(1);
        });
        Assert.True(crew.IsDone);
        Assert.All(crew.Items, item => Assert.Equal(crew.Plan.Rest(item), crew.PoseOf(item)));
    }
}
