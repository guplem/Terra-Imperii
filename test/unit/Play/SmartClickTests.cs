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

    [Fact]
    public void People_bring_what_a_site_needs_and_the_order_builds_it()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 20));
        var site = _town.Site(BuildingType.WoodCamp, 30, 30);
        var orders = Click(People(5), site)!.Orders.Cast<Send>().ToArray();
        Assert.Equal(4, orders.Sum(order => order.Errand.Amount));
        Assert.All(orders, order => Assert.Equal((ErrandKind.Haul, Good.Wood), (order.Errand.Kind, order.Errand.Good)));
        foreach (var order in orders)
        {
            _town.Order(order);
        }
        _town.Until(() => !_town.World.Has<Site>(site), 3_000);
    }

    [Fact]
    public void Some_build_when_the_goods_are_there_and_the_others_bring_the_rest()
    {
        _town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 20), (Good.Straw, 6));
        var site = _town.Site(BuildingType.Hut, 30, 30);
        _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 4), (Good.Straw, 2))));
        var kinds = Click(People(3), site)!.Orders.Cast<Send>().Select(order => order.Errand.Kind).ToArray();
        Assert.Equal([ErrandKind.Build, ErrandKind.Haul, ErrandKind.Haul], kinds);
    }

    [Fact]
    public void A_site_in_a_wood_gets_its_ground_free_first()
    {
        var trees = (int[])[_town.Tree(31, 31).Id, _town.Tree(32, 31).Id];
        var response = Click(People(3), _town.Site(BuildingType.WoodCamp, 30, 30))!;
        Assert.Equal("order.clear", response.Text);
        Assert.Equal(trees, response.Orders.Cast<Send>().Select(order => order.Errand.To).Distinct().Order());
    }

    [Fact]
    public void People_help_to_take_a_building_down()
    {
        var hut = _town.Building(BuildingType.Hut, 30, 30);
        _town.Order(CommandOrders.Of(_town.World, Command.Demolish, [hut.Id]).Single());
        _town.Run(1);
        var orders = Click(People(6), hut)!.Orders.Cast<Send>().ToArray();
        Assert.Equal(Construction.MostBuilders, orders.Length);
        Assert.All(orders, order => Assert.Equal(new Errand(ErrandKind.Demolish, hut.Id), order.Errand));
        Assert.Equal(new CancelSite(hut.Id), CommandOrders.Of(_town.World, Command.KeepBuilding, [hut.Id]).Single());
        foreach (var order in orders)
        {
            _town.Order(order);
        }
        _town.Until(() => !_town.World.Has<Building>(hut), 3_000);
    }

    [Fact]
    public void A_site_without_goods_in_the_city_says_why()
    {
        var site = _town.Site(BuildingType.WoodCamp, 30, 30);
        Assert.Equal("order.site-waits", Click(People(1), site)!.Text);
        _town.World.Set(_town.Person(5, 5), new Errand(ErrandKind.Haul, site.Id, 0, Good.Wood, 8));
        var response = Click(People(2), site)!;
        Assert.Equal((Answer.Build, "order.on-the-way", 2), (response.Answer, response.Text, response.Orders.Count));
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

    [Fact]
    public void The_buttons_give_orders_only_to_the_ones_who_can_do_them()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 30, 30);
        var people = People(2);
        _town.World.Set(new(people[0]), new Job(camp.Id, true));
        _town.World.Set(new(people[1]), new Hands(Good.Wood, 2, Good.None));
        Assert.Equal([new LeaveJob(people[0])], CommandOrders.Of(_town.World, Command.LeaveJob, people));
        Assert.Equal([new Perform(people[1], Act.Drop(Good.Wood, 2))], CommandOrders.Of(_town.World, Command.PutDown, people));
        var site = _town.Site(BuildingType.Hut, 40, 40);
        Assert.Equal([new CancelSite(site.Id)], CommandOrders.Of(_town.World, Command.CancelSite, [site.Id, camp.Id]));
        Assert.Empty(CommandOrders.Of(_town.World, Command.Center, people));
    }
}
