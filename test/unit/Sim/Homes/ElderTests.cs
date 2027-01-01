using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Xunit;

namespace Terra.Sim.Tests.Homes;

public sealed class ElderTests
{
    private readonly SmallTown _town = new();
    private readonly Entity _old;
    private readonly Entity _dead;
    private readonly Entity _daughter;
    private readonly Entity _man;
    private readonly Entity _far;
    private readonly Entity _near;

    public ElderTests()
    {
        _far = _town.Building(BuildingType.Hut, 40, 40, 0, (Good.Bread, 20), (Good.Wood, 10));
        _near = _town.Building(BuildingType.Hut, 60, 40, 0, (Good.Bread, 20), (Good.Wood, 10));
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
