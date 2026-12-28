using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// Each load has one owner: the people of a place bring what it needs, and nobody carries for a place where they do not work.
public sealed class OwnPlaceTests
{
    private const int Day = Calendar.TicksPerDay;

    /// <summary>Everything that a workplace can take, in a store near it.</summary>
    private static readonly (Good, int)[] All = [.. GoodKinds.All.Where(good => GoodKinds.Of(good).Stored).Select(good => (good, 20))];

    private readonly SmallTown _town = new();

    public static TheoryData<BuildingType> Workplaces =>
        [.. Enum.GetValues<BuildingType>().Where(type => PeopleKinds.Of(default(Civilization)).All(BuildingKinds.RoleOf(type)).Contains(type) && PeopleKinds.Of(default(Civilization)).Of(type) is { Recipes.Count: > 0, Jobs: > 0, Role: not (Role.Tools or Role.Water or Role.Herd) })];

    [Theory]
    [MemberData(nameof(Workplaces))]
    public void The_people_of_a_place_bring_all_that_it_uses(BuildingType type)
    {
        var store = _town.Building(BuildingType.Store, 8, 8, 0, All);
        _town.Building(BuildingType.Well, 20, 8, 0, (Good.Water, 12));
        var place = _town.Building(type, 30, 30);
        var worker = _town.Person(28, 28);
        _town.Order(new AssignJob(worker.Id, place.Id, true));
        for (var i = 0; i < 4; i++)
        {
            _town.Person(12 + i, 20);
        }
        var hauls = 0;
        for (var i = 0; i < 3_000; i++)
        {
            _town.Run(1);
            foreach (var (person, errand) in _town.World.All<Errand>().Where(item => item.Component.Kind == ErrandKind.Haul && item.Component.To == place.Id))
            {
                Assert.Equal(place.Id, _town.World.Get<Job>(person).Workplace);
                hauls++;
            }
        }
        Assert.True(hauls > 0, $"Nobody brought anything to {type}.");
        Assert.True(_town.Stored(store, Good.Wood) <= 20);
    }

    [Fact]
    public void A_person_with_no_place_of_work_carries_nothing_for_others()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 20), (Good.StonePick, 1));
        _town.Building(BuildingType.Mill, 40, 20);
        Piles.Drop(_town.World, SmallTown.At(30, 40), Good.Stone, 1);
        var free = _town.Person(30, 38);
        for (var i = 0; i < Day / 2; i++)
        {
            _town.Run(1);
            Assert.False(_town.World.TryGet<Errand>(free, out var errand) && errand.Kind == ErrandKind.Haul && !_town.World.Has<Job>(free));
        }
    }

    // The mill waits for grain, and no field gives any.
    [Fact]
    public void Who_came_alone_leaves_a_mill_with_no_grain_and_nobody_new_comes()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        var (alone, sent) = (_town.Person(28, 28), _town.Building(BuildingType.Mill, 10, 30));
        _town.World.Set(alone, new Job(mill.Id, false));
        var loyal = _town.Person(12, 28);
        _town.Order(new AssignJob(loyal.Id, sent.Id));
        for (var i = 0; i < 3; i++)
        {
            _town.Person(20 + i, 40);
        }
        _town.Run(HireSystem.LongPatience / 2);
        Assert.Equal([alone], HireSystem.Workers(_town.World, mill));
        _town.Until(() => HireSystem.Workers(_town.World, mill).Count == 0, HireSystem.LongPatience);
        for (var i = 0; i < 20; i++)
        {
            _town.Run(100);
            Assert.Empty(HireSystem.Workers(_town.World, mill));
        }
        Assert.Equal([loyal], HireSystem.Workers(_town.World, sent));

        // With grain in the city, the work begins again.
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 10));
        _town.Until(() => _town.Total(Good.Flour) > 0, 3_000);
    }

    [Fact]
    public void A_home_in_need_calls_somebody_of_a_store_when_its_keeper_cannot_go()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 40));
        var home = _town.Building(BuildingType.Hut, 40, 20);
        var ill = _town.Settler(40, 26, needs: Needs.Fresh);
        _town.World.Set(ill, new Resident(home.Id));
        _town.World.Set(ill, new Controlled());
        for (var i = 0; i < 4; i++)
        {
            _town.Person(20 + i, 30);
        }
        _town.Run(120);
        Assert.True(StoreWork.Wanted(_town.World, store) > 0);
        _town.Until(() => _town.Stored(home, Good.Bread) > 0, 1_500);
    }

    [Fact]
    public void The_people_of_a_store_bring_the_straw_of_a_stable()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Straw, 20));
        var stable = _town.Building(BuildingType.Stable, 40, 20);
        for (var i = 0; i < 4; i++)
        {
            _town.Person(20 + i, 30);
        }
        _town.Until(() => _town.Stored(stable, Good.Straw) > 0, 3_000);
        Assert.NotEmpty(HireSystem.Workers(_town.World, store));
    }
}
