using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Work;

// What a player sees when nobody gives an order.
public sealed class TownTests
{
    private static (SmallTown Town, Entity Store) ManyTrades(int people = 16)
    {
        var town = new SmallTown(ground: (c, r) => c > 46 && r > 46 ? Ground.Stone : Ground.Grass);
        var store = town.Building(BuildingType.Store, 28, 28, 0, (Good.StoneAxe, 10), (Good.StonePick, 10), (Good.StoneFieldTools, 10));
        town.Building(BuildingType.WoodCamp, 18, 14);
        town.Building(BuildingType.Quarry, 48, 48);
        town.Building(BuildingType.Mill, 34, 22);
        town.Building(BuildingType.Bakery, 38, 28);
        town.Building(BuildingType.Well, 36, 34);
        town.Farm(20, 34, 24);
        for (var i = 0; i < 30; i++)
        {
            town.Tree(10 + (i % 10), 4 + (i / 10 * 2));
        }
        for (var i = 0; i < people; i++)
        {
            town.Person(26 + (i % 8), 36 + (i / 8));
        }
        return (town, store);
    }

    [Fact]
    public void A_wood_camp_a_quarry_and_a_farm_fill_the_store_with_no_order_and_bread_comes_out_of_the_bakery()
    {
        var (town, store) = ManyTrades();
        town.Run(Calendar.TicksPerDay * 3 / 2);
        Assert.InRange(town.Stored(store, Good.Wood), 20, 80);
        Assert.InRange(town.Stored(store, Good.Stone), 10, 80);
        Assert.InRange(town.Stored(store, Good.Bread), 6, 80);
        Assert.InRange(town.Stored(store, Good.Grain) + town.Stored(store, Good.Flour), 1, 160);
    }

    [Fact]
    public void Goods_are_never_lost_and_never_come_from_nothing()
    {
        var (town, _) = ManyTrades();
        var world = town.World;
        var site = town.Site(BuildingType.Hut, 40, 14);
        Piles.Drop(world, SmallTown.At(36, 14), Good.Straw, 6);
        var logs = world.All<Tree>().Sum(tree => Timber.Logs(tree.Component));
        var harvested = 0;
        var ripe = 0;
        for (var i = 0; i < 9_000; i++)
        {
            var before = world.All<Plot>();
            world.Tick();
            harvested += before.Where((plot, index) => !plot.Component.IsBare && world.All<Plot>()[index].Component.IsBare).Count();
            ripe = Math.Max(ripe, before.Count(plot => plot.Component.Stage(world) == PlotStage.Ripe));
            if (i % 50 != 0)
            {
                continue;
            }
            var standing = world.All<Tree>().Sum(tree => Timber.Logs(tree.Component));
            standing += world.All<Falling>().Sum(tree => Fells.Logs(world.Get<Stump>(tree.Entity)));
            var built = world.Has<Site>(site) ? 0 : BuildingKinds.Of(BuildingType.Hut, Civilization.Rome).Cost[Good.Wood];
            // The site got some of the logs that the city used, and the fire of the bakery burned the rest.
            var burned = GoodsLog.Of(world).Used[Good.Wood] - (world.Has<Site>(site) ? town.Stored(site, Good.Wood) : built);
            Assert.Equal(logs, standing + town.Total(Good.Wood) + built + burned);
            Assert.Equal((10, 10, 10), (town.Total(Good.StoneAxe), town.Total(Good.StonePick), town.Total(Good.StoneFieldTools)));
            // Six loaves come from one sack of flour, and one sack of flour from one of grain.
            var grain = town.Total(Good.Grain) + town.Total(Good.Flour);
            Assert.Equal(harvested * 6, (grain * 6) + town.Total(Good.Bread));
        }
        Assert.True(harvested > 10 && ripe > 0, $"harvested {harvested}");
        Assert.False(world.Has<Site>(site));
    }

    [Fact]
    public void No_two_people_go_for_the_same_goods()
    {
        var (town, _) = ManyTrades();
        for (var i = 0; i < 3_000; i++)
        {
            town.World.Tick();
            var promised = town.World.All<Errand>()
                .Where(item => item.Component is { Kind: ErrandKind.Haul, From: > 0 }
                    && town.World.Get<Hands>(item.Entity).Holds(item.Component.Good) == 0)
                .GroupBy(item => (item.Component.From, item.Component.Good));
            foreach (var group in promised)
            {
                var from = new Entity(group.Key.From);
                var there = town.World.TryGet<Pile>(from, out var pile)
                    ? pile.Amount
                    : town.World.TryGet<Stock>(from, out var stock) ? stock.Held[group.Key.Good] : 0;
                // A cart gets its load in several movements, so a part of the promise is on it already.
                var loaded = group.Where(item => item.Component.By != 0).Sum(item => town.World.Get<Carrier>(new(item.Component.By)).Amount);
                Assert.True(group.Sum(item => item.Component.Amount) - loaded <= there, $"tick {i}: {group.Key}");
            }
            Assert.DoesNotContain(
                town.World.All<Errand>().Where(item => item.Component.Kind == ErrandKind.Chop).GroupBy(item => item.Component.To),
                group => group.Count() > 1);
        }
    }

    [Fact]
    public void Workers_take_the_tool_at_the_workplace_and_leave_it_there_when_the_work_stops()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 30, 30, 0, (Good.StoneAxe, 3));
        var tree = town.Tree(36, 36);
        var person = town.Person(20, 30);
        town.Order(new AssignJob(person.Id, camp.Id));
        town.Until(() => town.World.TryGet<Doing>(person, out var doing) && doing.Act.Deed == Deed.Chop, 600);
        Assert.True(town.World.Get<Hands>(person).HasTool);
        Assert.Equal(2, town.Stored(camp, Good.StoneAxe));
        town.Until(() => !town.World.Has<Tree>(tree), 600);
        town.Run(Falling.Ticks);
        Assert.Equal(4, town.World.All<Pile>().Single().Component.Amount);
        town.Until(() => town.Stored(camp, Good.StoneAxe) == 3, 600);
        Assert.False(town.World.Get<Hands>(person).HasTool);
    }

    [Fact]
    public void A_log_goes_from_the_tree_to_the_store_in_about_a_minute()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 30, 30);
        var camp = town.Building(BuildingType.WoodCamp, 40, 40, 0, (Good.StoneAxe, 3));
        var tree = town.Tree(46, 46);
        var cutter = town.Person(41, 43);
        town.Person(32, 34);
        town.Order(new AssignJob(cutter.Id, camp.Id));
        town.Until(() => !town.World.Has<Tree>(tree), 600);
        Assert.InRange(town.Until(() => town.Stored(store, Good.Wood) > 0, 1_200), 200, 900);
    }

    [Fact]
    public void One_adult_in_four_stays_free_and_no_workplace_waits_while_another_is_full()
    {
        var town = new SmallTown();
        Entity[] camps = [town.Building(BuildingType.WoodCamp, 10, 10), town.Building(BuildingType.WoodCamp, 50, 50)];
        town.Tree(16, 18);
        town.Tree(56, 58);
        for (var i = 0; i < 6; i++)
        {
            town.Person(12 + i, 14);
        }
        town.Person(12, 16, age: 8);
        town.Run(20);
        Assert.Equal([2, 2], camps.Select(camp => HireSystem.Workers(town.World, camp).Count));
    }

    [Fact]
    public void A_site_far_from_everything_is_built_when_carriers_brought_its_goods()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 18), (Good.Straw, 6));
        for (var i = 0; i < 3; i++)
        {
            town.Person(12 + i, 16);
        }
        var place = new PlaceBuilding(BuildingType.Hut, 40, 40, 0);
        town.Order(place);
        town.Run(1);
        var site = town.World.All<Site>().Single().Entity;
        var last = 0;
        town.Until(
            () =>
            {
                var progress = Construction.Progress(town.World, site);
                Assert.True(progress >= last);
                last = progress;
                return progress == 1000;
            },
            4_000);
        Assert.Equal(12, town.Total(Good.Wood));
        Assert.Equal(Refusal.SomethingInTheWay, Placement.Check(town.World, new(BuildingType.Hut, 41, 41, 0), Ownership.FirstCity));
    }

    [Fact]
    public void A_new_workplace_gets_a_worker_from_a_full_one_when_nobody_is_free()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 10, 10);
        town.Tree(16, 18);
        for (var i = 0; i < 4; i++)
        {
            town.Person(12 + i, 14);
        }
        town.Run(20);
        Assert.Equal(3, HireSystem.Workers(town.World, camp).Count);
        var well = town.Building(BuildingType.Well, 30, 30);
        town.Run(20);
        Assert.Single(HireSystem.Workers(town.World, well));
        Assert.Equal(2, HireSystem.Workers(town.World, camp).Count);
    }

    [Fact]
    public void Builders_with_a_narrow_site_go_in_by_the_door_and_finish_it()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 4), (Good.Stone, 8), (Good.Bricks, 4));
        for (var i = 0; i < 6; i++)
        {
            town.Person(20 + i, 26);
        }
        var well = town.Site(BuildingType.Well, 26, 30);
        town.Until(() => !town.World.Has<Site>(well), 1_500);
    }

    [Fact]
    public void A_far_site_is_built_although_there_is_always_a_chore_near_the_store()
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 18), (Good.Straw, 6));
        for (var i = 0; i < 3; i++)
        {
            town.Person(12 + i, 16);
        }
        var camp = town.Site(BuildingType.WoodCamp, 180, 180);
        for (var i = 0; i < 12_000 && town.World.Has<Site>(camp); i++)
        {
            if (i % 40 == 0)
            {
                Piles.Drop(town.World, SmallTown.At(16 + (i / 40 % 9), 20), i % 80 == 0 ? Good.Stone : Good.Grain, 1);
            }
            town.World.Tick();
        }
        Assert.False(town.World.Has<Site>(camp));
    }
}
