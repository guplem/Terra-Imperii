using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Who chose a job, and when a person can leave it.
public sealed class HoldTests
{
    private const int Day = Calendar.TicksPerDay;

    // Four cutters and nobody who is free: one adult in four carries.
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

    private void Assign(bool isFixed)
    {
        foreach (var cutter in _cutters)
        {
            _town.Order(new AssignJob(cutter.Id, _camp.Id, isFixed));
        }
        _town.Run(1);
        Assert.Empty(World.All<RefusedOrder>());
    }

    // The bread is gone, and a new farm needs hands.
    private Entity Hunger()
    {
        World.Set(_store, new Stock(Amounts.Of((Good.Wood, 60), (Good.Stone, 60))));
        return _town.Building(BuildingType.Farm, 20, 40);
    }

    [Fact]
    public void In_a_hunger_a_locked_cutter_stays_and_an_unlocked_one_goes_to_the_farm()
    {
        Assign(false);
        _town.Order(new FixJob(_cutters[0].Id, true));
        _town.Order(new FixJob(_cutters[1].Id, true));
        _town.Run(1);
        var farm = Hunger();
        _town.Run(30);
        Assert.Equal([_cutters[2]], HireSystem.Workers(World, farm));
        Assert.Equal(new Job(farm.Id, false), JobOf(_cutters[2]));
        Assert.All(_cutters[..2], cutter => Assert.Equal(new Job(_camp.Id, true, true), JobOf(cutter)));
    }

    [Fact]
    public void The_story_says_why_a_person_left_the_job_of_the_player()
    {
        Assign(false);
        var farm = Hunger();
        _town.Until(() => HireSystem.Workers(World, farm).Count > 0, 30);
        var mover = Assert.Single(HireSystem.Workers(World, farm));
        var line = Assert.Single(Life.Of(World, mover).Lines, line => line.Event == LifeEvent.Called);
        Assert.Equal(BuildingType.Farm, line.Place);
        Assert.All(_cutters.Where(cutter => cutter != mover), cutter => Assert.DoesNotContain(Life.Of(World, cutter).Lines, line => line.Event == LifeEvent.Called));
    }

    [Fact]
    public void Work_that_is_not_urgent_takes_nobody_from_the_job_of_the_player()
    {
        Assign(false);
        World.Set(_store, new Stock(Amounts.Of((Good.Bread, 300), (Good.Wood, 60))));
        var quarry = _town.Building(BuildingType.Quarry, 20, 40);
        _town.Run(60);
        Assert.Empty(HireSystem.Workers(World, quarry));
    }

    [Fact]
    public void Who_chose_the_job_alone_goes_before_the_people_of_the_player()
    {
        World.Set(_cutters[0], new Job(_camp.Id, false));
        World.Set(_cutters[1], new Job(_camp.Id, true));
        World.Set(_cutters[2], new Job(_camp.Id, true));
        var farm = Hunger();
        _town.Until(() => HireSystem.Workers(World, farm).Count > 0, 30);
        Assert.Equal([_cutters[0]], HireSystem.Workers(World, farm));
    }

    // Else the person walks away one second after the click.
    [Fact]
    public void An_order_during_a_hunger_counts_for_one_day()
    {
        var farm = Hunger();
        Assert.Equal(Urgency.Food, HireSystem.Urgent(World, Sim.Cities.Ownership.FirstCity));
        Assign(false);
        _town.Run(Day - 20);
        Assert.All(_cutters, cutter => Assert.Equal(_camp.Id, JobOf(cutter).Workplace));
        _town.Until(() => HireSystem.Workers(World, farm).Any(_cutters.Contains), 60);
    }

    [Fact]
    public void The_lock_goes_on_and_off_and_nobody_takes_a_locked_place()
    {
        World.Set(_cutters[0], new Job(_camp.Id, false));
        _town.Order(new FixJob(_cutters[0].Id, true));
        _town.Run(1);
        Assert.Equal(new Job(_camp.Id, false, true), JobOf(_cutters[0]));
        Assert.True(HireSystem.Stays(World, _cutters[0]));

        // A click on the same place never opens the lock.
        _town.Order(new AssignJob(_cutters[0].Id, _camp.Id));
        _town.Run(1);
        Assert.Equal(new Job(_camp.Id, true, true), JobOf(_cutters[0]));
        _town.Order(new FixJob(_cutters[0].Id, false));
        _town.Run(1);
        Assert.Equal(new Job(_camp.Id, true), JobOf(_cutters[0]));
        _town.Order(new FixJob(_town.Person(50, 50).Id, true));
        _town.Run(1);
        Assert.Equal(Refusal.NoJobs, World.All<RefusedOrder>().Single().Component.Reason);
    }

    [Fact]
    public void The_story_keeps_only_the_last_call()
    {
        // A full life loses a short work, and never a child, for a line about a call.
        World.Set(_cutters[1], new Life(new(Enumerable.Range(0, Life.MostLines).Select(i => new LifeLine(LifeEvent.HadChild, i)))));
        LifeBook.Called(World, _cutters[1], BuildingType.Mill);
        Assert.All(Life.Of(World, _cutters[1]).Lines, line => Assert.Equal(LifeEvent.HadChild, line.Event));
        for (var i = 0; i < 3; i++)
        {
            LifeBook.Called(World, _cutters[0], BuildingType.Mill);
        }
        Assert.Single(Life.Of(World, _cutters[0]).Lines);
    }
}
