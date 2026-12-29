using Terra.Play.Orders;
using Terra.Play.Selections;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

public sealed class SmartClickTests
{
    private readonly SmallTown _town = new(ground: (c, _) => c is >= 50 and < 54 ? Ground.Sea : Ground.Grass);

    private int[] People(int count, int c = 20, int r = 20) => [.. Enumerable.Range(0, count).Select(i => _town.Person(c + i, r).Id)];

    private Response? Click(int[] people, Entity target) =>
        new SmartClick(_town.World).At(people, target.Id, _town.World.Get<Position>(target));

    private Response? Click(int[] people, int c, int r) => new SmartClick(_town.World).At(people, 0, SmallTown.At(c, r));

    [Fact]
    public void A_click_with_no_person_does_nothing() =>
        Assert.Null(Click([_town.Building(BuildingType.Hut, 10, 10).Id], 20, 20));

    [Fact]
    public void People_walk_to_different_places_near_the_click()
    {
        var response = Click(People(5), 30, 30)!;
        Assert.Equal(Answer.Go, response.Answer);
        var places = response.Orders.Cast<Perform>().Select(order => Cell.Of(order.Act.Place!)).ToArray();
        Assert.Equal(5, places.Distinct().Count());
        Assert.All(places, cell => Assert.True(Math.Abs(cell.C - 30) <= 1 && Math.Abs(cell.R - 30) <= 1));
    }

    [Fact]
    public void Nobody_works_where_there_is_no_way_for_the_goods() =>
        Assert.Equal((Answer.No, "order.no-way"), Click(People(2), _town.Tree(58, 30)) is { } no ? (no.Answer, no.Text) : default);

    [Fact]
    public void Several_people_cut_several_trees()
    {
        var trees = Enumerable.Range(0, 3).Select(i => _town.Tree(30 + i, 30)).ToArray();
        _town.Tree(45, 5);
        var orders = Click(People(4), trees[1])!.Orders.Cast<Send>().ToArray();
        Assert.Equal(trees[1].Id, orders[0].Errand.To);
        Assert.Equal(3, orders.Select(order => order.Errand.To).Distinct().Count());
        Assert.All(orders, order => Assert.Contains(new Entity(order.Errand.To), trees));
    }

    // Each of them does all of the work, whatever the first step is: a tree, a load or the building.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(20, 0)]
    [InlineData(20, 2)]
    public void A_click_on_a_site_makes_it_the_place_of_work(int wood, int trees)
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, wood));
        for (var i = 0; i < trees; i++)
        {
            _town.Tree(31 + i, 31);
        }
        var site = _town.Site(BuildingType.WoodCamp, 30, 30);
        var people = People(6);
        var response = Click(people, site)!;
        Assert.Equal((Answer.Build, "order.build"), (response.Answer, response.Text));
        Assert.Equal(Construction.MostBuilders, response.Orders.Cast<AssignJob>().Select(order => order.Person).Distinct().Count());
        Assert.All(response.Orders.Cast<AssignJob>(), order => Assert.Equal((site.Id, false), (order.Workplace, order.IsForADay)));
        foreach (var order in response.Orders)
        {
            _town.Order(order);
        }
        _town.Run(1);

        // All places have people of the player, so nobody else gets one.
        Assert.Equal((Answer.No, "NoJobs"), Click([_town.Person(5, 5).Id], site) is { } no ? (no.Answer, no.Text.Split('.')[^1]) : default);
        if (wood > 0)
        {
            _town.Until(() => !_town.World.Has<Site>(site), 6_000);
        }
    }

    // One cell of a road has one place, so several people get several cells.
    [Fact]
    public void People_on_a_road_get_a_cell_each()
    {
        Entity[] cells = [.. Enumerable.Range(0, 5).Select(i => _town.Site(BuildingType.Road, 30 + i, 30))];
        var orders = Click(People(3), cells[1])!.Orders.Cast<AssignJob>().ToArray();
        Assert.Equal(cells[1].Id, orders[0].Workplace);
        Assert.Equal(3, orders.Select(order => order.Workplace).Distinct().Count());

        // Where somebody works already, the next cell is as good.
        _town.World.Set(_town.Person(40, 40), new Job(cells[1].Id, false));
        Assert.DoesNotContain(cells[1].Id, Click(People(1), cells[1])!.Orders.Cast<AssignJob>().Select(order => order.Workplace));
    }

    [Fact]
    public void People_help_to_take_a_building_down()
    {
        var hut = _town.Building(BuildingType.Hut, 30, 30);
        _town.Order(CommandOrders.Of(_town.World, Command.Demolish, [hut.Id]).Single());
        _town.Run(1);
        var orders = Click(People(6), hut)!.Orders.Cast<AssignJob>().ToArray();
        Assert.Equal(Construction.MostBuilders, orders.Length);
        Assert.All(orders, order => Assert.Equal(hut.Id, order.Workplace));
        Assert.Equal(new CancelSite(hut.Id), CommandOrders.Of(_town.World, Command.KeepBuilding, [hut.Id]).Single());
        foreach (var order in orders)
        {
            _town.Order(order);
        }
        _town.Until(() => !_town.World.Has<Building>(hut), 3_000);
    }

    [Fact]
    public void Who_goes_to_build_ends_the_hint_about_it()
    {
        var response = Click(People(2), _town.Site(BuildingType.WoodCamp, 30, 30))!;
        var hints = new Terra.Play.Words.Hints();
        hints.CameraMoved();
        hints.Gave(_town.World, new PlaceBuilding(BuildingType.WoodCamp, 1, 1, 0));
        hints.Gave(_town.World, response);
        Assert.Equal(3, hints.Current);
    }

    [Fact]
    public void A_workplace_takes_as_many_people_as_it_has_jobs()
    {
        var mill = _town.Building(BuildingType.Mill, 30, 30);
        var people = People(2);
        var response = Click(people, mill)!;
        Assert.Equal("order.work-some", response.Text);
        Assert.Equal(new AssignJob(people[1], mill.Id), Assert.Single(response.Orders));
        _town.World.Set(new(people[0]), new Job(mill.Id, true));
        Assert.Equal("refusal.NoJobs", Click([people[1]], mill)!.Text);
    }

    [Fact]
    public void Goods_go_to_the_nearest_store_with_room()
    {
        var pile = Piles.Drop(_town.World, SmallTown.At(30, 30), Good.Wood, 3);
        Assert.Equal("order.no-store", Click(People(1), pile)!.Text);
        _town.Building(BuildingType.Store, 5, 5);
        var near = _town.Building(BuildingType.Store, 24, 24);
        var orders = Click(People(3), pile)!.Orders.Cast<Send>().ToArray();
        Assert.Equal(3, orders.Sum(order => order.Errand.Amount));
        Assert.All(orders, order => Assert.Equal(near.Id, order.Errand.To));
    }

    [Fact]
    public void A_person_with_a_load_brings_it_to_the_store_and_the_others_work_there()
    {
        var store = _town.Building(BuildingType.Store, 30, 30);
        var person = People(1);
        Assert.Equal(new AssignJob(person[0], store.Id), Click(person, store)!.Orders.Single());
        _town.World.Set(new(person[0]), new Hands(Good.Grain, 2, Good.None));
        Assert.Equal(new Errand(ErrandKind.Haul, store.Id, 0, Good.Grain, 2), Click(person, store)!.Orders.Cast<Send>().Single().Errand);
    }

    [Fact]
    public void Children_walk_but_do_not_work()
    {
        var child = _town.Person(20, 20, 8).Id;
        Assert.Equal("refusal.TooYoung", Click([child], _town.Tree(30, 30))!.Text);
        Assert.Equal(Answer.Go, Click([child], 30, 30)!.Answer);
    }

    [Fact]
    public void A_rock_tells_the_player_about_the_quarry()
    {
        var rock = _town.World.Create();
        _town.World.Set(rock, SmallTown.At(30, 30));
        _town.World.Set(rock, new StoneOutcrop(1000, 0));
        Assert.Equal("order.stone-needs-quarry", Click(People(1), rock)!.Text);
    }

    // The view goes on behind the edge, and the pointer looked there with somebody selected.
    [Theory]
    [InlineData(-9_000, 40_000)]
    [InlineData(40_000, 900_000)]
    public void Nobody_goes_out_of_the_land(int x, int z) =>
        Assert.Equal("order.no-way", new SmartClick(_town.World).At(People(1), 0, new(x, z))!.Text);

    [Fact]
    public void The_buttons_give_orders_only_to_the_ones_who_can_do_them()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 30, 30);
        var people = People(2);
        _town.World.Set(new(people[0]), new Job(camp.Id, true));
        _town.World.Set(new(people[1]), new Hands(Good.Wood, 2, Good.None));
        Assert.Equal([new FixJob(people[0], false)], Holds.Turn(_town.World, [], people));
        Assert.Equal([new Perform(people[1], Act.Drop(Good.Wood, 2))], CommandOrders.Of(_town.World, Command.PutDown, people));
        var site = _town.Site(BuildingType.Hut, 40, 40);
        Assert.Equal([new CancelSite(site.Id)], CommandOrders.Of(_town.World, Command.CancelSite, [site.Id, camp.Id]));
        Assert.Empty(CommandOrders.Of(_town.World, Command.Center, people));
    }
}
