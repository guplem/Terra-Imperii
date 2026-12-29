using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Moods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// A site is a place of work: its people cut the trees, bring the goods and build, until it is ready.
public sealed class CrewTests
{
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private int PlaceOf(Entity person) => World.TryGet<Job>(person, out var job) ? job.Workplace : 0;

    [Fact]
    public void One_builder_fetches_and_builds_in_turns_until_the_building_is_ready()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        var site = _town.Site(BuildingType.Hut, 30, 10);
        World.Set(_town.Tree(31, 11), new Felling(site.Id));
        var person = _town.Person(12, 18);
        _town.Order(new AssignJob(person.Id, site.Id));
        List<ErrandKind> steps = [];
        _town.Until(() =>
        {
            if (World.TryGet<Errand>(person, out var errand) && (steps.Count == 0 || steps[^1] != errand.Kind))
            {
                steps.Add(errand.Kind);
            }
            return !World.Has<Site>(site);
        }, 20_000);
        Assert.Equal([ErrandKind.Chop, ErrandKind.Haul, ErrandKind.Build, ErrandKind.Haul, ErrandKind.Build], steps.Take(5));
        Assert.Equal(ErrandKind.Build, steps[^1]);

        // The hut is a home now, and nobody works in it.
        Assert.Equal(0, PlaceOf(person));
    }

    [Fact]
    public void Only_the_people_of_a_site_bring_goods_there()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        var site = _town.Site(BuildingType.Hut, 30, 10);
        Entity[] people = [.. Enumerable.Range(0, 7).Select(i => _town.Person(12 + i, 18))];
        var most = 0;
        _town.Until(() =>
        {
            if (!World.Has<Site>(site))
            {
                return true;
            }
            foreach (var person in people)
            {
                if (World.TryGet<Errand>(person, out var errand) && errand.To == site.Id)
                {
                    Assert.Equal(site.Id, PlaceOf(person));
                }
            }
            most = Math.Max(most, HireSystem.Workers(World, site).Count);
            return false;
        }, 20_000);
        Assert.Equal(Construction.MostBuilders, most);
    }

    [Fact]
    public void After_the_mill_is_ready_its_builders_are_free_again()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Stone, 40), (Good.Straw, 40), (Good.Clay, 40));
        var site = _town.Site(BuildingType.Mill, 30, 10);
        for (var i = 0; i < 6; i++)
        {
            _town.Order(new AssignJob(_town.Person(12 + i, 18).Id, site.Id));
        }
        _town.Until(() => !World.Has<Site>(site), 40_000);
        Assert.Empty(HireSystem.Workers(World, site));
        _town.Run(100);
        Assert.InRange(HireSystem.Workers(World, site).Count, 0, 1);
    }

    [Fact]
    public void Who_came_alone_leaves_a_site_that_lacks_a_material_and_who_the_player_sent_waits_there()
    {
        var store = _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 6));
        var site = _town.Site(BuildingType.Hut, 30, 10);
        Entity[] people = [.. Enumerable.Range(0, 4).Select(i => _town.Person(12 + i, 18))];
        _town.Order(new AssignJob(people[0].Id, site.Id));
        _town.Until(() => HireSystem.Workers(World, site).Count > 1, 100);
        _town.Until(() => HireSystem.Workers(World, site).Count == 1, 6_000);
        _town.Run(2_000);
        Assert.Equal([people[0]], HireSystem.Workers(World, site));
        Assert.True(World.Get<Job>(people[0]).IsFixed);
        Assert.True(Terra.Sim.Actions.Reach.Near(World.Get<Position>(people[0]), World.Get<Building>(site).Middle, 30_000));

        // The free places fill again when the city has the goods.
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 40), (Good.Straw, 40))));
        _town.Until(() => HireSystem.Workers(World, site).Count > 1, 100);
        _town.Until(() => !World.Has<Site>(site), 20_000);
    }

    [Fact]
    public void The_same_people_go_on_from_cell_to_cell_of_a_road()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Stone, 40));
        Entity[] people = [.. Enumerable.Range(0, 3).Select(i => _town.Person(12 + i, 18))];
        _town.Order(new PlaceRoad(new([.. Enumerable.Range(20, 12).Select(c => new Cell(c, 24))])));
        _town.Run(1);
        _town.Order(new AssignJob(people[0].Id, World.All<Site>()[0].Entity.Id));
        _town.Run(2);
        var cells = 0;
        var last = 0;
        _town.Until(() =>
        {
            if (World.All<Site>().Count == 0)
            {
                return true;
            }
            var now = PlaceOf(people[0]);

            // At the end, others can have the last cells.
            var isOpen = World.All<Site>().Any(item => HireSystem.Workers(World, item.Entity).Count == 0);
            Assert.True(World.Has<Site>(new(now)) || !isOpen);
            cells += now != last ? 1 : 0;
            last = now;
            return false;
        }, 20_000);
        Assert.True(cells > 3);
        Assert.All(people, person => Assert.Equal(0, PlaceOf(person)));
    }

    [Fact]
    public void The_people_who_take_a_building_down_build_the_next_one_in_its_place()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40), (Good.Stone, 40), (Good.Clay, 40));
        var old = _town.Building(BuildingType.Mill, 30, 10);
        var (miller, breaker) = (_town.Person(29, 18), _town.Person(12, 18));
        World.Set(miller, new Job(old.Id, true));
        Assert.Equal(Refusal.None, Demolishing.Start(World, old, new(BuildingType.Hut, 30, 10, 0)));

        // The work in the mill is over, and to take it down is another work.
        Assert.Equal(0, PlaceOf(miller));
        _town.Order(new AssignJob(breaker.Id, old.Id));
        _town.Until(() => World.All<Site>().Count == 1, 20_000);
        Assert.Equal(World.All<Site>()[0].Entity.Id, PlaceOf(breaker));

        // A demolition that stops keeps nobody.
        var mill = _town.Building(BuildingType.Mill, 50, 10);
        Demolishing.Start(World, mill, null);
        World.Set(miller, new Job(mill.Id, true));
        Construction.Cancel(World, mill);
        Assert.Equal(0, PlaceOf(miller));
    }

    [Fact]
    public void The_first_site_calls_who_came_alone_to_another_one()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        var (old, wished) = (_town.Site(BuildingType.Hut, 20, 10), _town.Site(BuildingType.Hut, 40, 10));
        Entity[] people = [.. Enumerable.Range(0, 4).Select(i => _town.Person(12 + i, 18))];
        _town.Order(new AssignJob(people[0].Id, old.Id));
        _town.Run(50);
        Assert.True(HireSystem.Workers(World, old).Count > 1);
        _town.Order(new GoFirst(wished.Id, true));
        _town.Run(100);
        Assert.Equal([people[0]], HireSystem.Workers(World, old));
        Assert.True(HireSystem.Workers(World, wished).Count > 1);
    }

    [Fact]
    public void Hunger_calls_who_came_alone_from_a_site_and_nobody_whom_the_player_sent()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        var site = _town.Site(BuildingType.Hut, 40, 10);
        Entity[] people = [.. Enumerable.Range(0, 2).Select(i => _town.Settler(12 + i, 18))];
        _town.Order(new AssignJob(people[0].Id, site.Id));
        World.Set(people[1], new Job(site.Id, false));
        var farm = _town.Farm(20, 30, 12);
        _town.Run(100);
        Assert.Equal((site.Id, farm.Id), (PlaceOf(people[0]), PlaceOf(people[1])));
    }

    // The work at a site has an end, so it says nothing about the life of a person.
    [Fact]
    public void A_far_site_changes_no_mood()
    {
        var town = new SmallTown(120);
        town.Building(BuildingType.Hut, 10, 10);
        var (far, near) = (town.Site(BuildingType.Mill, 100, 100), town.Site(BuildingType.Mill, 16, 20));
        foreach (var site in new[] { far, near })
        {
            var person = town.Settler(10, 16);
            town.World.Set(person, new Job(site.Id, true));
            town.World.Set(person, new Controlled());
            town.Run(200);
            Assert.DoesNotContain(Mood.Of(town.World, person).Reasons.Items, reason => reason.Cause is MoodCause.LongWalk or MoodCause.WorkNear);
        }
    }

    // The people of each site gather for it, so one site never stops the other one.
    [Fact]
    public void Two_sites_that_need_straw_both_get_it_from_the_land()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40));
        var (one, two) = (_town.Site(BuildingType.Hut, 20, 10), _town.Site(BuildingType.Hut, 20, 30));
        for (var i = 0; i < 8; i++)
        {
            _town.Wild(WildType.HighGrass, 28 + i, 20);
        }
        _town.Order(new AssignJob(_town.Person(12, 18).Id, two.Id));
        _town.Until(() => _town.Stored(two, Good.Straw) > 0, 6_000);
        Assert.Equal(0, _town.Stored(one, Good.Straw));
    }

    // A gap in the row does not stop them, because each cell of an old road goes away when it is done.
    [Fact]
    public void The_people_of_a_road_go_on_near_it_and_not_beyond_the_water()
    {
        var town = new SmallTown(ground: (c, _) => c is 30 or 31 ? Ground.Sea : Ground.Grass);
        var (cell, near, beyond, far) = (town.Site(BuildingType.Canal, 20, 20), town.Site(BuildingType.Canal, 24, 20), town.Site(BuildingType.Canal, 33, 20), town.Site(BuildingType.Canal, 20, 50));
        Assert.Equal([near, beyond], Crews.NextCells(town.World, cell));
        Assert.Empty(Crews.NextCells(town.World, far));

        var person = town.Person(18, 20);
        town.World.Set(person, new Job(cell.Id, true));
        town.Until(() => !town.World.Has<Job>(person), 6_000);
        Assert.Equal((false, true), (town.World.Has<Site>(near), town.World.Has<Site>(beyond)));
    }

    // Nobody gets a place that nobody can walk to, or the city would call the same person again and again.
    [Fact]
    public void A_site_beyond_the_water_calls_nobody()
    {
        var town = new SmallTown(ground: (c, _) => c is 30 or 31 ? Ground.Sea : Ground.Grass);
        town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 40), (Good.Straw, 40));
        var (here, beyond) = (town.Site(BuildingType.Hut, 20, 10), town.Site(BuildingType.Hut, 40, 10));
        for (var i = 0; i < 6; i++)
        {
            town.Person(12 + i, 18);
        }
        town.Run(50);
        Assert.Equal((Construction.MostBuilders, 0), (HireSystem.Workers(town.World, here).Count, HireSystem.Workers(town.World, beyond).Count));
    }

    [Fact]
    public void Who_goes_on_a_long_trip_leaves_the_place_at_the_site()
    {
        var site = _town.Site(BuildingType.Hut, 30, 10);
        var person = _town.Person(12, 18);
        World.Set(person, new Job(site.Id, true));
        World.Set(person, new Terra.Sim.Diplomacy.Journey(99, Terra.Sim.Diplomacy.Purpose.Visit, 0, Terra.Sim.Diplomacy.Stage.Go, 0, Terra.Sim.Diplomacy.Load.None, Terra.Sim.Diplomacy.Load.None));
        new HireSystem(new()).Tick(World);
        Assert.Equal(0, PlaceOf(person));
    }

    // A builder and who works in a store are both of the people with no usual job, so a store does not wait for the end of the site.
    [Fact]
    public void A_store_with_nobody_calls_a_builder_who_came_alone()
    {
        Entity[] stores = [_town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 60), (Good.Straw, 60)), _town.Building(BuildingType.Store, 10, 20)];
        Entity[] sites = [_town.Site(BuildingType.Hut, 30, 10), _town.Site(BuildingType.Hut, 40, 10), _town.Site(BuildingType.Hut, 30, 20)];
        Entity[] people = [.. Enumerable.Range(0, 40).Select(i => _town.Person(5 + i, 40))];
        foreach (var person in people[..27])
        {
            World.Set(person, new Controlled());
        }
        World.Set(people[27], new Job(stores[0].Id, false));
        foreach (var (person, i) in people[28..].Select((person, i) => (person, i)))
        {
            World.Set(person, new Job(sites[i % 3].Id, false));
        }
        World.Set(stores[0], new StoreCall(1, false, StoreState.Waits, 0));
        World.Set(stores[1], new StoreCall(1, true, StoreState.Waits, 0));
        new HireSystem(new()).Tick(World);
        Assert.Single(HireSystem.Workers(World, stores[1]));
        Assert.Equal(11, sites.Sum(site => HireSystem.Workers(World, site).Count));
    }
}
