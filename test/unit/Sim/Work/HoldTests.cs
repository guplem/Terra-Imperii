using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Whom the player sent stays, for ever or for one day. Who came alone can go to other work.
public sealed class HoldTests
{
    private const int Day = Calendar.TicksPerDay;

    // Three cutters and nobody who is free.
    private readonly SmallTown _town = new();
    private readonly Entity _camp;
    private readonly Entity _store;
    private readonly Entity[] _cutters;

    public HoldTests()
    {
        _store = _town.Building(BuildingType.Store, 10, 10, 0, (Good.Bread, 300), (Good.Wood, 60), (Good.Stone, 60));
        _camp = _town.Building(BuildingType.WoodCamp, 30, 30, 0, (Good.StoneAxe, 3));
        _town.Tree(36, 36);
        _cutters = [.. Enumerable.Range(0, 3).Select(i => _town.Person(30 + i, 28))];
        _town.Person(20, 20);
    }

    private World World => _town.World;

    private Job JobOf(Entity person) => World.Get<Job>(person);

    private void Order(params Order[] orders)
    {
        foreach (var order in orders)
        {
            _town.Order(order);
        }
        _town.Run(1);
        Assert.Empty(World.All<RefusedOrder>());
    }

    private void Send(bool isForADay = false) => Order([.. _cutters.Select(cutter => new AssignJob(cutter.Id, _camp.Id, isForADay))]);

    // The bread is gone, and a new farm needs hands.
    private Entity Hunger()
    {
        World.Set(_store, new Stock(Amounts.Of((Good.Wood, 60), (Good.Stone, 60))));
        return _town.Farm(20, 40, 10);
    }

    [Fact]
    public void In_a_hunger_whom_the_player_sent_stays_and_a_released_one_goes_to_the_farm()
    {
        Send();
        Order(new FixJob(_cutters[2].Id, false));
        var farm = Hunger();
        _town.Run(30);
        Assert.Equal([_cutters[2]], HireSystem.Workers(World, farm));
        Assert.Equal(new Job(farm.Id), JobOf(_cutters[2]));
        Assert.All(_cutters[..2], cutter => Assert.Equal(new Job(_camp.Id, true), JobOf(cutter)));
    }

    // Nothing is lost by a click on "Release".
    [Fact]
    public void Who_is_released_goes_on_with_the_work_until_another_one_is_more_important()
    {
        Send();
        Order(new FixJob(_cutters[0].Id, false));
        Assert.Equal(new Job(_camp.Id), JobOf(_cutters[0]));
        Assert.False(HireSystem.Stays(World, _cutters[0]));
        Order(new FixJob(_cutters[0].Id, true));
        Assert.Equal(new Job(_camp.Id, true), JobOf(_cutters[0]));
    }

    [Fact]
    public void After_a_day_the_person_chooses_alone_again()
    {
        var farm = Hunger();
        Send(isForADay: true);
        var end = World.Now + Day;
        _town.Run(Day - 20);
        Assert.All(_cutters, cutter => Assert.Equal((_camp.Id, true), (JobOf(cutter).Workplace, JobOf(cutter).IsFixed)));
        _town.Until(() => World.Now >= end + 10, 60);
        Assert.All(_cutters, cutter => Assert.False(JobOf(cutter).IsFixed));
        _town.Until(() => HireSystem.Workers(World, farm).Any(_cutters.Contains), 60);
    }

    // Also a click on "Pin" makes a day into always.
    [Fact]
    public void Another_order_for_the_same_place_changes_how_long_it_counts()
    {
        Send(isForADay: true);
        Assert.NotEqual(0, JobOf(_cutters[0]).Until);
        Order(new AssignJob(_cutters[0].Id, _camp.Id), new FixJob(_cutters[1].Id, true));
        Assert.All(_cutters[..2], cutter => Assert.Equal(new Job(_camp.Id, true), JobOf(cutter)));
        Order(new AssignJob(_cutters[0].Id, _camp.Id, true));
        Assert.NotEqual(0, JobOf(_cutters[0]).Until);
    }

    [Fact]
    public void Who_came_alone_can_get_the_pin_and_only_with_a_job()
    {
        World.Set(_cutters[0], new Job(_camp.Id));
        Order(new FixJob(_cutters[0].Id, true));
        Assert.Equal(new Job(_camp.Id, true), JobOf(_cutters[0]));
        Assert.True(HireSystem.Stays(World, _cutters[0]));
        _town.Order(new FixJob(_town.Person(50, 50).Id, true));
        _town.Run(1);
        Assert.Equal(Refusal.NoJobs, World.All<RefusedOrder>().Single().Component.Reason);
    }

    // The person whom the player sent to a mill with no grain is still there after two days.
    [Fact]
    public void Whom_the_player_sent_stays_at_a_mill_with_no_grain()
    {
        var mill = _town.Building(BuildingType.Mill, 20, 44);
        Order(new AssignJob(_cutters[0].Id, mill.Id));
        _town.Run(2 * Day);
        Assert.Equal(new Job(mill.Id, true), JobOf(_cutters[0]));
    }

    // Else the release takes the work away in the same moment, and one more click cannot give it back.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Who_waited_long_with_a_pin_keeps_the_work_for_some_time_after_it(bool isReleased)
    {
        var mill = _town.Building(BuildingType.Mill, 20, 44);
        Order(new AssignJob(_cutters[0].Id, mill.Id, !isReleased));
        _town.Run(Day / 2);
        World.Set(_cutters[0], new Waits(mill.Id, 0));
        if (isReleased)
        {
            Order(new FixJob(_cutters[0].Id, false));
        }
        else
        {
            _town.Until(() => !JobOf(_cutters[0]).IsFixed, Day);
        }
        _town.Run(30);
        Assert.Equal(new Job(mill.Id), JobOf(_cutters[0]));
    }

    [Fact]
    public void The_pin_of_a_site_goes_away_with_the_site_and_the_player_can_release_before()
    {
        var site = _town.Site(BuildingType.Hut, 24, 24);
        Order(new AssignJob(_cutters[0].Id, site.Id), new AssignJob(_cutters[1].Id, site.Id));
        Assert.All(_cutters[..2], cutter => Assert.Equal(new Job(site.Id, true), JobOf(cutter)));
        Order(new FixJob(_cutters[1].Id, false));
        Assert.Equal(new Job(site.Id), JobOf(_cutters[1]));
        Crews.Finish(World, site);
        Assert.False(World.TryGet<Job>(_cutters[0], out _));
    }
}
