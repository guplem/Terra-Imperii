using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Families;

// A new family walks over the edge of the map. It goes to its new home first, so the player understands the walk.
public sealed class NewcomerTests
{
    private readonly SmallTown _town;
    private readonly Entity _store;

    public NewcomerTests() => (_town, _store) = Settlers.Hamlet(1, 0, (Good.Bread, 80), (Good.Wood, 40));

    private World World => _town.World;

    private Entity Comes(Needs? needs = null)
    {
        var person = _town.Settler(3, 3, needs: needs);
        World.Set(person, new Resident(World.All<Household>()[0].Entity.Id));
        World.Set(person, new Newcomer(World.Now));
        return person;
    }

    [Fact]
    public void A_family_that_comes_walks_to_its_home_before_any_work()
    {
        var (town, store) = Settlers.Hamlet(2, 2, (Good.Bread, 80), (Good.Wood, 20));
        for (var i = 0; i < 20 && town.World.All<Newcomer>().Count == 0; i++)
        {
            town.Run(600);
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 20))));
        }
        var family = town.World.All<Newcomer>().Select(item => item.Entity).ToArray();
        Assert.True(family.Length >= 2);
        town.Run(2);
        Assert.All(family, person =>
        {
            Assert.Equal(Act.WalkTo(new Entity(town.HomeOf(person))), town.World.Get<Doing>(person).Act);
            Assert.False(Idleness.IsIdle(town.World, person));
        });
        foreach (var person in family)
        {
            town.Until(() => !town.World.Has<Newcomer>(person), 1_500);
            Assert.True(Reach.At(town.World, town.World.Get<Position>(person), new(town.HomeOf(person))));
        }
    }

    [Fact]
    public void A_hungry_newcomer_eats_first_and_then_goes_on()
    {
        var person = Comes(Needs.Fresh with { Food = 100 });
        _town.Run(2);
        Assert.Equal(ErrandKind.Eat, World.Get<Errand>(person).Kind);
        _town.Until(() => !World.Has<Errand>(person), 1_500);
        _town.Until(() => !World.Has<Newcomer>(person), 1_500);
        Assert.True(Reach.At(World, World.Get<Position>(person), new(_town.HomeOf(person))));
    }

    [Fact]
    public void An_order_of_the_player_comes_before_the_new_home()
    {
        var person = Comes();
        _town.Run(2);
        _town.Order(new AssignJob(person.Id, _store.Id));
        _town.Run(3);
        Assert.False(World.Has<Newcomer>(person));
    }

    [Fact]
    public void Nobody_walks_to_a_home_that_is_gone()
    {
        var person = Comes();
        World.Remove<Resident>(person);
        World.Destroy(World.All<Household>()[0].Entity);
        _town.Run(2);
        Assert.False(World.Has<Newcomer>(person));
    }
}
