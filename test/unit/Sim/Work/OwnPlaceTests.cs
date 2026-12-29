using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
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

    // The city has food, but not so much that a school may take it. Else one teacher stands there for ever.
    [Fact]
    public void A_school_that_may_not_take_the_bread_calls_no_teacher()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Bread, 40), (Good.Wood, 60));
        var school = _town.Building(BuildingType.School, 40, 20);
        for (var i = 0; i < 6; i++)
        {
            _town.World.Set(_town.Person(20 + i, 30), Needs.Fresh);
        }
        for (var i = 0; i < 20; i++)
        {
            _town.Run(100);
            Assert.False(Terra.Sim.Knowledge.Schools.HasLessons(_town.World, school));
            Assert.Empty(HireSystem.Workers(_town.World, school));
        }
    }

    // The flour of another oven is not free, so a second baker would have nothing to do.
    [Fact]
    public void A_good_that_another_workshop_keeps_for_itself_calls_nobody()
    {
        _town.Building(BuildingType.Bakery, 10, 10, 0, (Good.Flour, 2), (Good.Wood, 4));
        var oven = _town.Building(BuildingType.Bakery, 40, 20, 0, (Good.Wood, 4), (Good.Water, 4));
        var mill = _town.Building(BuildingType.Mill, 30, 40, 0, (Good.Grain, 4));
        Assert.True(WorkGoods.AreThere(_town.World, mill));
        Assert.False(WorkGoods.AreThere(_town.World, oven));

        // The player wants no flour there at all.
        _town.Order(new FixShelf(mill.Id, Good.Flour, 0, 0));
        _town.Run(1);
        Assert.False(WorkGoods.AreThere(_town.World, mill));
    }

    // The way of the grain has a fault that the city does not see. Somebody else must not come at once.
    [Fact]
    public void Nobody_waits_at_a_place_for_ever()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 10));
        var person = _town.Person(28, 28);
        _town.World.Set(person, new Job(mill.Id, false));
        for (var i = 0; i < 3; i++)
        {
            _town.Person(20 + i, 40);
        }
        _town.World.Set(person, new Waits(mill.Id, _town.World.Now - HireSystem.LongPatience));
        new HireSystem(new()).Tick(_town.World);
        Assert.Empty(HireSystem.Workers(_town.World, mill));
        Assert.True(_town.World.Has<Idled>(mill));
        _town.Run(HireSystem.LongPatience / 2);
        Assert.Empty(HireSystem.Workers(_town.World, mill));
        _town.Until(() => HireSystem.Workers(_town.World, mill).Count > 0, HireSystem.LongPatience);
        Assert.False(_town.World.Has<Idled>(mill));
    }

    // The potter has nothing to do, but the player asked for clay there.
    [Fact]
    public void An_order_to_bring_goods_calls_somebody_also_to_a_place_with_nothing_to_do()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Pot, 80), (Good.Clay, 20));
        var potter = _town.Building(BuildingType.Potter, 40, 20);
        var ground = _town.Building(BuildingType.TrainingGround, 10, 40);
        for (var i = 0; i < 8; i++)
        {
            // The city is busy, and only two people have no work.
            var person = _town.Person(20 + i, 30);
            if (i < 6)
            {
                _town.World.Set(person, new Job(ground.Id, true, true));
            }
        }
        _town.Order(new AskFor(potter.Id, Good.Clay, Terra.Sim.Asks.AskForm.Bring, 2));
        _town.Until(() => _town.Stored(potter, Good.Clay) >= 2, Day);
    }

    [Fact]
    public void The_straw_in_the_stable_itself_calls_nobody()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        _town.Building(BuildingType.Stable, 40, 20, 0, (Good.Straw, 2));
        _town.Person(20, 30);
        _town.Run(300);
        Assert.Equal(0, StoreWork.Wanted(_town.World, store));
    }

    // The whole village, with no order of a player: each load goes to the own place, to the own home or into a store.
    [Fact]
    public void In_a_village_everybody_carries_for_the_own_place_or_the_own_home()
    {
        var world = Terra.Measure.StartCheck.Village(2);
        var hauls = 0;
        for (var i = 0; i < Day; i++)
        {
            world.Tick();
            foreach (var (person, errand) in world.All<Errand>())
            {
                if (errand.Kind != ErrandKind.Haul || Storage.IsStore(world, new(errand.To)))
                {
                    continue;
                }
                hauls++;
                var isOwn = (world.TryGet<Job>(person, out var job) && (job.Workplace == errand.To || Storage.IsStore(world, new(job.Workplace))))
                    || (world.TryGet<Resident>(person, out var home) && home.Home == errand.To);
                Assert.True(isOwn, $"{errand} at {world.Now}, job {job}.");
            }
        }
        Assert.True(hauls > 0);
    }

    // Nobody can reach the second mill. It must not keep the turn of the first one.
    [Fact]
    public void A_place_across_a_river_does_not_stop_the_moves_to_other_places()
    {
        var town = new SmallTown(ground: (c, _) => c is > 48 and < 54 ? Ground.River : Ground.Grass);
        var far = town.Building(BuildingType.Mill, 58, 20);
        var near = town.Building(BuildingType.Mill, 30, 20);
        town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 30));
        var quarry = town.Building(BuildingType.Quarry, 20, 40);
        for (var i = 0; i < 3; i++)
        {
            town.World.Set(town.Person(20 + i, 34), new Job(quarry.Id, false));
        }
        town.Until(() => HireSystem.Workers(town.World, near).Count > 0, Day / 4);
        Assert.Empty(HireSystem.Workers(town.World, far));
    }

    // One mill is faster than one oven. Then the grain must not become flour that nobody can eat.
    [Fact]
    public void A_mill_stops_when_the_store_has_enough_flour()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 60));
        var mill = _town.Building(BuildingType.Mill, 32, 20);
        _town.Order(new AssignJob(_town.Person(32, 28).Id, mill.Id, true));
        _town.Order(new AssignJob(_town.Person(22, 28).Id, store.Id, true));
        _town.Run(4 * Day);
        Assert.Equal(ShelfRules.MostFlour, _town.Stored(store, Good.Flour));
        Assert.True(_town.Total(Good.Grain) > 20);
    }
}
