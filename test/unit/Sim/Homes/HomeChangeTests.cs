using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Sim.Tests.Homes;

// The player changes a whole street at once. The families go on living there, and the houses change one after the other.
public sealed class HomeChangeTests
{
    private const int Day = Calendar.TicksPerDay;

    private readonly SmallTown _town = new(120);

    private World World => _town.World;

    private Entity[] Huts(int number) => [.. Enumerable.Range(0, number).Select(i => _town.Building(BuildingType.Hut, 12 + (i % 7 * 14), 20 + (i / 7 * 16)))];

    // Beds for all, and nothing free. Each family is in its hut after some ticks.
    private Entity[] Street(int number, long from, int bricks = 80)
    {
        var huts = Huts(number);
        _town.Building(BuildingType.Store, 30, 84, 0, (Good.Bricks, bricks), (Good.Wood, 80), (Good.Stone, 60));
        _town.Building(BuildingType.Store, 46, 84, 0, (Good.Bread, 80), (Good.Grain, 80), (Good.Wood, 80));
        _town.Building(BuildingType.DugWell, 60, 70, 0, (Good.Water, 8));
        _town.Know(BuildingType.BrickHouse);
        _town.WaitUntil(from);
        for (var i = 0; i < number * 2; i++)
        {
            _town.Couple(20 + i, 66);
        }
        _town.Until(() => People(huts) == number * 4, 400);
        return huts;
    }

    private int People(IEnumerable<Entity> homes) => homes.Sum(home => World.TryGet<Household>(home, out var house) ? house.People : 0);

    private void Change(IEnumerable<Entity> huts)
    {
        foreach (var hut in huts)
        {
            _town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        }
        _town.Run(1);
        Assert.Empty(World.All<RefusedOrder>());
    }

    // The homes look again some seconds after a change.
    private void Look() => new HomeChanges(new Ways()).Start(World, Ownership.FirstCity);

    private int Houses => World.All<Building>().Count(item => item.Component.Type == BuildingType.BrickHouse && Storage.IsReady(World, item.Entity));

    private int Outside => World.All<Doing>().Count(item => item.Component.Act is { Deed: Deed.Sleep, Target: 0 });

    // One free hut is enough for the whole street, also in winter.
    [Fact]
    public void Five_huts_become_brick_houses_in_winter_and_nobody_sleeps_outside()
    {
        var huts = Street(5, (3 * Calendar.TicksPerSeason) + 200);
        _town.Building(BuildingType.Hut, 90, 66);
        Change(huts);
        while (Houses < 5)
        {
            Assert.Equal(0, Outside);
            Assert.True(World.Now < Calendar.TicksPerYear, $"{Houses} houses");

            // The homes look at their families each ten seconds, so the people of one hut can have none for a moment.
            Assert.InRange(World.All<Needs>().Count - World.All<Resident>().Count, 0, 4);
            if (World.Now < (3 * Calendar.TicksPerSeason) + Day)
            {
                Assert.All(World.All<Needs>(), item => Assert.True(item.Component.Health > 400, $"{item}"));
            }
            _town.Run(10);
        }
    }

    // Without a free bed, the families stay in their huts until spring, and then only one of them waits outside.
    [Fact]
    public void With_no_free_bed_a_hut_waits_for_the_spring()
    {
        var huts = Street(2, (3 * Calendar.TicksPerSeason) + 200);
        Change(huts);
        Assert.All(huts, hut => Assert.Equal(ChangeWait.Beds, HomeChange.WaitOf(World, hut)));
        while (World.Now < Calendar.TicksPerYear)
        {
            Assert.Equal((World.All<Needs>().Count, 0), (People(huts), Outside));
            _town.Run(50);
        }
        _town.Until(() => Houses == 2, 2 * Day);
    }

    // A house that begins at the end of the summer is not ready before the cold. So this hut waits too.
    [Theory]
    [InlineData((2 * Calendar.TicksPerSeason) - 300)]
    [InlineData((2 * Calendar.TicksPerSeason) - 2_500)]
    public void With_no_free_bed_nobody_leaves_a_hut_too_late_in_the_summer(long from)
    {
        var huts = Street(2, from);
        Change(huts);
        Assert.All(huts, hut => Assert.Equal(ChangeWait.Beds, HomeChange.WaitOf(World, hut)));
        _town.Run(1_000);
        Assert.Equal(World.All<Needs>().Count, People(huts));
    }

    [Fact]
    public void In_the_middle_of_the_warm_months_a_house_is_ready_before_the_cold()
    {
        var huts = Street(1, Day);
        Change(huts);
        Assert.Equal(ChangeWait.None, HomeChange.WaitOf(World, huts[0]));
        _town.Until(() => Houses == 1, (int)((2 * Calendar.TicksPerSeason) - World.Now));
    }

    [Fact]
    public void Nobody_leaves_a_hut_before_the_goods_of_the_new_house_are_in_the_city()
    {
        var huts = Street(3, 200, bricks: 20);
        Change(huts);
        Assert.Equal(1, huts.Count(hut => World.Has<Demolition>(hut)));
        _town.Building(BuildingType.Hut, 90, 66);
        _town.Run(Day / 4);
        Assert.Equal(ChangeWait.Goods, HomeChange.WaitOf(World, huts.First(World.Has<HomeChange>)));
        Assert.Equal(2, huts.Count(hut => World.Has<Building>(hut) && Storage.IsReady(World, hut)));
    }

    [Fact]
    public void Twenty_huts_at_once_leave_no_crowd_without_a_home()
    {
        var huts = Street(20, 200);
        Change(huts);
        for (var i = 0; i < 40; i++)
        {
            _town.Run(50);
            Assert.InRange(World.All<Needs>().Count - World.All<Resident>().Count, 0, 4);
        }
    }

    [Fact]
    public void The_player_can_keep_a_hut_that_waits_and_can_take_it_down()
    {
        var huts = Street(3, (3 * Calendar.TicksPerSeason) + 200);
        Change(huts);
        Assert.Equal(Refusal.NotReady, Demolishing.CheckReplace(World, huts[0], new(BuildingType.TimberHouse)));
        _town.Order(new CancelSite(huts[0].Id));
        _town.Order(new Demolish(huts[1].Id));
        _town.Run(1);
        Assert.False(World.Has<HomeChange>(huts[0]) || World.Has<Demolition>(huts[0]));
        Assert.Null(World.Get<Demolition>(huts[1]).Next);
        Assert.False(World.Has<HomeChange>(huts[1]));
    }

    // Each hut alone has room for a brick house. All of them together have not.
    [Fact]
    public void Homes_that_do_not_fit_together_do_not_cost_a_home()
    {
        var wide = World.Get<Building>(_town.Building(BuildingType.Hut, 100, 100)).Columns + 1;
        var huts = Enumerable.Range(0, 5).Select(i => _town.Building(BuildingType.Hut, 20 + (i * wide), 20)).ToArray();
        _town.Building(BuildingType.Store, 30, 84, 0, (Good.Bricks, 80), (Good.Wood, 80), (Good.Stone, 60));
        _town.Building(BuildingType.Store, 46, 84, 0, (Good.Bread, 80), (Good.Wood, 80));
        _town.Building(BuildingType.DugWell, 60, 70, 0, (Good.Water, 8));
        _town.Know(BuildingType.BrickHouse);
        for (var i = 0; i < 6; i++)
        {
            _town.Person(30 + i, 60);
        }
        foreach (var hut in huts)
        {
            _town.Order(new Replace(hut.Id, BuildingType.BrickHouse));
        }
        _town.Run(1);
        var refused = World.All<RefusedOrder>().Count;
        Assert.InRange(refused, 1, 4);
        _town.Until(() => Houses == 5 - refused, 2 * Day);
        Assert.Equal(6, World.All<Building>().Count(item => item.Component.Kind.Home is not null));
    }

    // A house comes here, also when its hut still stands.
    [Fact]
    public void Nothing_takes_the_ground_of_a_house_that_a_home_waits_for()
    {
        var hut = Street(1, (3 * Calendar.TicksPerSeason) + 200)[0];
        var next = Demolishing.Successor(World, World.Get<Building>(hut), new(BuildingType.BrickHouse));
        var free = next.Cells().First(cell => !World.Get<Building>(hut).Cells().Contains(cell));
        Building Way() => new(BuildingType.Road, free.C, free.R, 0);
        Assert.Equal(Refusal.None, Placement.Check(World, Way(), Ownership.FirstCity));
        Change([hut]);
        Assert.Equal(Refusal.HouseComesHere, Placement.Check(World, Way(), Ownership.FirstCity));
        _town.Order(new CancelSite(hut.Id));
        _town.Run(1);
        Assert.Equal(Refusal.None, Placement.Check(World, Way(), Ownership.FirstCity));
    }

    // Goods or a feast can come to the ground at any moment, and nobody forbids that.
    [Fact]
    public void A_home_stays_while_something_lies_on_the_ground_of_its_house()
    {
        var hut = Street(1, 200)[0];
        var next = Demolishing.Successor(World, World.Get<Building>(hut), new(BuildingType.BrickHouse));
        var free = next.Cells().First(cell => !World.Get<Building>(hut).Cells().Contains(cell));
        World.Set(hut, new HomeChange(World.Now, next));
        var pile = Piles.Drop(World, free.Center, Good.Bricks, 1);
        Look();
        Assert.Equal(ChangeWait.Place, HomeChange.WaitOf(World, hut));
        World.Destroy(pile);
        _town.Until(() => World.Has<Demolition>(hut), 200);
        while (World.Has<Demolition>(hut))
        {
            // Always there, so also at the moment when the hut would be gone.
            pile = World.Has<Pile>(pile) ? pile : Piles.Drop(World, free.Center, Good.Bricks, 1);
            _town.Run(1);
        }
        Assert.True(Storage.IsReady(World, hut));
        Assert.Equal(next, World.Get<HomeChange>(hut).Next);
    }

    // The logs beside a fire stay there, and no carrier brings them to a site.
    [Fact]
    public void Only_goods_that_a_site_can_get_let_a_home_change()
    {
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        var store = _town.Building(BuildingType.Store, 30, 84, 0, (Good.Bricks, 80), (Good.Wood, 7), (Good.Stone, 60));
        var home = _town.Building(BuildingType.Hut, 50, 20);
        _town.Settler(50, 30);
        _town.Know(BuildingType.BrickHouse);
        _town.Until(() => World.Has<Household>(home) || World.Has<Household>(hut), 200);
        World.Set(World.Has<Household>(home) ? home : hut, new Stock(Amounts.Empty.With(Good.Wood, 6)));
        World.Set(store, new Stock(Amounts.Empty.With(Good.Wood, 7).With(Good.Bricks, 80).With(Good.Stone, 60)));
        Change([hut]);
        Look();
        Assert.Equal(ChangeWait.Goods, HomeChange.WaitOf(World, hut));
        Assert.Equal(1, HomeChange.LacksOf(World, hut)[Good.Wood]);
        Assert.Equal(1, HomeChange.LacksOf(World, hut).Total);
        World.Set(store, new Stock(Amounts.Empty.With(Good.Wood, 8).With(Good.Bricks, 80).With(Good.Stone, 60)));
        var site = _town.Site(BuildingType.Hut, 80, 80);
        Look();
        Assert.Equal(ChangeWait.Goods, HomeChange.WaitOf(World, hut));
        World.Destroy(site);
        Look();
        Assert.True(World.Has<Demolition>(hut));
    }

    [Fact]
    public void A_family_that_the_player_gave_a_home_gets_the_new_house()
    {
        var huts = Street(2, 200);
        var one = World.All<Resident>().First(item => item.Component.Home == huts[0].Id).Entity;
        _town.Order(new MoveHome(one.Id, huts[0].Id));
        _town.Run(1);
        Assert.Equal(huts[0].Id, World.Get<ChosenHome>(one).Home);
        Change([huts[0]]);
        _town.Until(() => Houses == 1, 2 * Day);
        var house = World.All<Building>().Single(item => item.Component.Type == BuildingType.BrickHouse).Entity;
        _town.Run(200);
        Assert.Equal((house.Id, house.Id), (World.Get<ChosenHome>(one).Home, World.Get<Resident>(one).Home));
    }

    // The family of a hut moves into the free one next to it, and later into the new house. Each time its logs and its bread go
    // along. Without them, somebody walked through the winter night for a loaf, and lost health.
    [Theory]
    [InlineData(900)]
    [InlineData(1600)]
    [InlineData(2300)]
    public void A_family_that_moves_in_winter_takes_its_logs_and_its_food_along(int hour)
    {
        var hut = _town.Building(BuildingType.Hut, 12, 20);
        _town.Building(BuildingType.Store, 20, 44, 0, (Good.Bricks, 20), (Good.Wood, 40), (Good.Stone, 10), (Good.Bread, 80));
        _town.Building(BuildingType.DugWell, 40, 36, 0, (Good.Water, 8));
        _town.Know(BuildingType.BrickHouse);
        _town.WaitUntil((3 * Calendar.TicksPerSeason) + hour);
        _town.Couple(20, 30);
        _town.Couple(21, 30);
        _town.Until(() => People([hut]) == 4, 400);
        var other = _town.Building(BuildingType.Hut, 34, 20);
        World.Set(hut, new Stock(Amounts.Of((Good.Wood, 6), (Good.Bread, 6))));
        Change([hut]);
        _town.Until(() => World.Has<Household>(other), 300);
        _town.Until(() => World.Get<Stock>(other).Held is var held && held[Good.Wood] >= 4 && held[Good.Bread] > 0, 1_200);
        while (World.Now < Calendar.TicksPerYear)
        {
            Assert.All(World.All<Needs>(), item => Assert.Equal(Needs.Full, item.Component.Health));
            _town.Run(50);
        }
        _town.Until(() => Houses == 1, Day);
    }

    [Fact]
    public void A_replaced_store_leaves_its_goods_to_the_town()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Pot, 30), (Good.Clay, 20));
        _town.Building(BuildingType.Store, 40, 20, 0, (Good.Wood, 40), (Good.Bricks, 40));
        _town.Know(BuildingType.Warehouse);
        for (var i = 0; i < 6; i++)
        {
            _town.Settler(30 + i, 40);
        }
        _town.Order(new Replace(store.Id, BuildingType.Warehouse));
        _town.Until(() => World.All<Building>().Any(item => item.Component.Type == BuildingType.Warehouse && Storage.IsReady(World, item.Entity)), 3 * Day);
        Assert.Equal((30, 20), (_town.Total(Good.Pot), _town.Total(Good.Clay)));
    }
}
