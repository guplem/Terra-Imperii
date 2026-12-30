using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;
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

    private int Houses => World.All<Building>().Count(item => item.Component.Type == BuildingType.BrickHouse && Storage.IsReady(World, item.Entity));

    private int Outside => World.All<Doing>().Count(item => item.Component.Act is { Deed: Deed.Sleep, Target: 0 });

    // One free hut is enough for the whole street, also in winter.
    [Fact]
    public void Five_huts_become_brick_houses_in_winter_and_nobody_sleeps_outside()
    {
        var huts = Street(5, (3 * Day) + 200);
        _town.Building(BuildingType.Hut, 90, 66);
        Change(huts);
        while (Houses < 5)
        {
            Assert.Equal(0, Outside);
            Assert.True(World.Now < 6 * Day, $"{Houses} houses");

            // The homes look at their families each ten seconds, so the people of one hut can have none for a moment.
            Assert.InRange(World.All<Needs>().Count - World.All<Resident>().Count, 0, 4);
            if (World.Now < 4 * Day)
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
        var huts = Street(2, (3 * Day) + 200);
        Change(huts);
        Assert.All(huts, hut => Assert.Equal(ChangeWait.Beds, HomeChange.WaitOf(World, hut)));
        while (World.Now < 4 * Day)
        {
            Assert.Equal((World.All<Needs>().Count, 0), (People(huts), Outside));
            _town.Run(50);
        }
        _town.Until(() => Houses == 2, 2 * Day);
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
        var huts = Street(3, (3 * Day) + 200);
        Change(huts);
        Assert.Equal(Refusal.NotReady, Demolishing.CheckReplace(World, huts[0], new(BuildingType.TimberHouse)));
        _town.Order(new CancelSite(huts[0].Id));
        _town.Order(new Demolish(huts[1].Id));
        _town.Run(1);
        Assert.False(World.Has<HomeChange>(huts[0]) || World.Has<Demolition>(huts[0]));
        Assert.Null(World.Get<Demolition>(huts[1]).Next);
        Assert.False(World.Has<HomeChange>(huts[1]));
    }
}
