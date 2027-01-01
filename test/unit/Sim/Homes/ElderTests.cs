using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Homes;

public sealed class ElderTests
{
    private readonly SmallTown _town = new(160);
    private readonly Entity _old;
    private readonly Entity _dead;
    private readonly Entity _daughter;
    private readonly Entity _man;
    private readonly Entity _far;
    private readonly Entity _near;

    public ElderTests()
    {
        _far = _town.Building(BuildingType.Hut, 20, 40, 0, (Good.Bread, 20), (Good.Wood, 10));
        _near = _town.Building(BuildingType.Hut, 140, 40, 0, (Good.Bread, 20), (Good.Wood, 10));
        (_old, _dead) = (Person(55), Person(56));
        (_daughter, _man) = (Person(44), Person(45));
        World.Set(_old, new Family(_dead.Id, 0, 0));
        World.Set(_dead, new Family(_old.Id, 0, 0));
        World.Set(_daughter, new Family(_man.Id, _old.Id, _dead.Id));
        World.Set(_man, new Family(_daughter.Id, 0, 0));
        Live(_far, _old, _dead);
        Live(_near, _daughter, _man);
    }

    private World World => _town.World;

    [Fact]
    public void An_old_person_who_is_alone_moves_to_a_grown_child()
    {
        Look();
        Assert.Equal(_far.Id, Home(_old));

        World.Destroy(_dead);
        Look();

        Assert.Equal(_near.Id, Home(_old));
        Assert.Equal(FamilyUnits.HeadOf(World, _daughter), FamilyUnits.HeadOf(World, _old));
        Assert.Equal(3, World.Get<Household>(_near).People);
        Assert.Contains(Life.Of(World, _old).Lines, line => line.Event == LifeEvent.MovedToChild && line.Who!.Id == _daughter.Id);
        Assert.Contains(Mood.Of(World, _old).Reasons.Items, reason => reason.Cause == MoodCause.WithFamily);
    }

    [Fact]
    public void Nobody_moves_when_a_home_gets_worse()
    {
        World.Destroy(_dead);
        World.Set(_near, new Stock(Amounts.Empty));
        Look();
        Assert.Equal(_far.Id, Home(_old));

        // No bed is free for the old person.
        World.Set(_near, new Stock(Amounts.Of((Good.Bread, 20), (Good.Wood, 10))));
        List<Entity> others = [];
        while (others.Count + 2 < World.Get<Building>(_near).Kind.Home!.Beds)
        {
            others.Add(Person(8));
            World.Set(others[^1], new Family(0, _daughter.Id, _man.Id));
            Live(_near, others[^1]);
        }
        Look();
        Assert.Equal(_far.Id, Home(_old));

        // A young couple keeps the last bed for a child.
        World.Destroy(others[0]);
        World.Set(_daughter, World.Get<Citizen>(_daughter) with { Born = Body.BornFor(25, World.Now) });
        Look();
        Assert.Equal(_far.Id, Home(_old));
    }

    [Fact]
    public void The_home_that_the_player_gave_stays()
    {
        World.Destroy(_dead);
        World.Set(_old, new ChosenHome(_far.Id));

        Look();

        Assert.Equal(_far.Id, Home(_old));
    }

    [Fact]
    public void The_family_stays_one_when_the_partner_of_the_child_dies()
    {
        World.Destroy(_dead);
        Look();
        World.Destroy(_man);
        Look();

        Assert.Equal(_near.Id, Home(_old));
        Assert.Equal(_old, FamilyUnits.HeadOf(World, _daughter));
        Assert.Equal(_old, FamilyUnits.HeadOf(World, _old));
    }

    [Fact]
    public void The_new_home_is_as_good_and_has_food_and_lies_near_the_work()
    {
        World.Destroy(_dead);

        // The old home is a better one.
        var better = _town.Building(BuildingType.TimberHouse, 40, 50, 0, (Good.Bread, 20), (Good.Wood, 10));
        World.Set(_old, new Resident(better.Id));
        World.Set(_daughter, new ChosenHome(_near.Id));
        Look();
        Assert.Equal(better.Id, Home(_old));
        Live(_far, _old);

        // The work is beside the old home, and the other one is far away from it.
        var mill = _town.Building(BuildingType.Mill, 4, 40, 0, (Good.Grain, 3));
        World.Set(_old, new Job(mill.Id, true));
        World.Destroy(better);
        Look();
        Assert.Equal(_far.Id, Home(_old));
        World.Remove<Job>(_old);
        World.Destroy(mill);
        Look();
        Assert.Equal(_near.Id, Home(_old));
    }

    [Fact]
    public void Two_purses_become_one_and_the_old_person_takes_a_part_back()
    {
        var market = _town.Building(BuildingType.Market, 50, 56);
        Assert.NotEqual(default, market);
        World.Destroy(_dead);
        Purses.Give(World, _old, 500);
        Purses.Give(World, _daughter, 1_000);
        World.Set(_old, new LivesWith(_daughter.Id));
        Purses.Tidy(World);
        Assert.Equal(1_500, Assert.Single(World.All<Purse>()).Component.Coins);

        Elders.Leave(World, _old);
        Assert.Equal(1_500, World.All<Purse>().Sum(item => item.Component.Coins));
        Assert.Equal(500, Purses.Of(World, _old)!.Coins);
    }

    [Fact]
    public void A_family_that_is_too_large_for_each_home_lets_the_old_person_live_alone()
    {
        World.Destroy(_dead);
        var children = Enumerable.Range(0, World.Get<Building>(_near).Kind.Home!.Beds - 3).Select(_ => Person(8)).ToArray();
        foreach (var child in children)
        {
            World.Set(child, new Family(0, _daughter.Id, _man.Id));
        }
        Live(_near, children);
        Look();
        Assert.Equal(_near.Id, Home(_old));

        // One more child, and the home is full. Then somebody takes it down.
        var last = Person(8);
        World.Set(last, new Family(0, _daughter.Id, _man.Id));
        Live(_far, last);
        World.Destroy(_near);
        var next = _town.Building(BuildingType.Hut, 140, 46, 0, (Good.Bread, 20), (Good.Wood, 10));
        Look();

        var home = Home(_daughter);
        Assert.All(children.Append(last).Append(_man), one => Assert.Equal(home, Home(one)));
        Assert.NotEqual(home, Home(_old));
        Assert.Contains(home, new[] { next.Id, _far.Id });
        Assert.False(World.Has<LivesWith>(_old));
    }

    [Fact]
    public void An_order_of_the_player_gives_the_old_person_an_own_home()
    {
        World.Destroy(_dead);
        Look();
        Assert.Equal(_near.Id, Home(_old));

        _town.Order(new MoveHome(_old.Id, _far.Id));
        Look();

        Assert.Equal((_far.Id, _near.Id, _near.Id), (Home(_old), Home(_daughter), Home(_man)));
        Assert.False(World.Has<LivesWith>(_old));
        Assert.NotEqual(FamilyUnits.HeadOf(World, _daughter), FamilyUnits.HeadOf(World, _old));
    }

    private void Look() => _town.Run(201);

    private int Home(Entity person) => World.Get<Resident>(person).Home;

    private void Live(Entity home, params Entity[] people)
    {
        foreach (var person in people)
        {
            World.Set(person, new Resident(home.Id));
        }
    }

    private Entity Person(int age)
    {
        var person = _town.Person(50, 50, age);
        World.Set(person, Needs.Fresh);
        return person;
    }
}
