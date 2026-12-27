using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class JobWordTests
{
    private readonly SmallTown _town = new();
    private readonly Texts _english = Texts.Load("en");

    [Fact]
    public void The_screen_says_who_chose_a_job_and_a_click_on_the_lock_counts_at_once()
    {
        var (me, camp) = (_town.Person(20, 20), _town.Building(BuildingType.WoodCamp, 30, 30));
        JobHold Now(params Order[] waiting) => JobWords.Of(_town.World, waiting, me.Id);
        Assert.Equal(JobHold.None, Now(new FixJob(me.Id, true)));
        _town.World.Set(me, new Job(camp.Id, false));
        Assert.Equal(JobHold.Alone, Now());
        Assert.Equal(JobHold.Fixed, Now(new FixJob(me.Id, true)));
        Assert.Equal(JobHold.Alone, Now(new FixJob(me.Id, true), new FixJob(me.Id, false)));
        Assert.Equal((JobHold.Fixed, JobHold.Yours), (Now(new AssignJob(me.Id, camp.Id, true)), Now(new AssignJob(me.Id, camp.Id))));
        _town.World.Set(me, new Job(camp.Id, true));
        Assert.Equal(JobHold.Yours, Now());
        _town.World.Set(me, new Job(camp.Id, true, true));
        Assert.Equal((JobHold.Fixed, JobHold.Yours), (Now(), Now(new FixJob(me.Id, false))));
    }

    [Fact]
    public void Who_left_the_job_of_the_player_says_why()
    {
        var store = _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 60));
        var (me, camp) = (_town.Person(29, 28), _town.Building(BuildingType.WoodCamp, 30, 30));
        var farm = _town.Building(BuildingType.Farm, 20, 40);
        _town.World.Set(me, new Job(camp.Id, true));
        _town.Until(() => _town.World.Get<Job>(me).Workplace == farm.Id, 30);
        Assert.StartsWith("Went to the farm, because food was short.", JobWords.Help(_town.World, _english, JobWords.Of(_town.World, [], me.Id), me.Id), StringComparison.Ordinal);
        Assert.Equal("", JobWords.Help(_town.World, _english, JobHold.None, store.Id));
    }
}
