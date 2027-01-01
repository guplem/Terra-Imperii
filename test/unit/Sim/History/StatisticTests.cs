using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.History;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Work;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Tests.Living;
using Terra.Sim.Wilds;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.History;

// What a city did since its first day. Each thing counts once, when it is finished, and nothing that comes back counts.
public sealed class StatisticTests
{
    private static int Count(SmallTown town, Statistic statistic, int city = Ownership.FirstCity) => Statistics.Of(town.World, city).Total[statistic];

    private static Statistic[] Counted(World world, int city = Ownership.FirstCity) =>
        [.. Enum.GetValues<Statistic>().Where(statistic => Statistics.Of(world, city).Total[statistic] > 0)];

    [Fact, Trait("Time", "Long")]
    public void A_year_of_a_city_is_exactly_what_somebody_counted_each_tick()
    {
        var (town, _) = Hamlet(5, 6, (Good.Bread, 60), (Good.Grain, 40), (Good.Wood, 60), (Good.Straw, 12), (Good.Stone, 20), (Good.StoneAxe, 14), (Good.StonePick, 14), (Good.WoodSpade, 14), (Good.StoneFieldTools, 14));
        var world = town.World;
        town.Farm(12, 20, 60);
        town.Building(BuildingType.Mill, 38, 24);
        town.Building(BuildingType.Bakery, 42, 30);
        town.Building(BuildingType.WoodCamp, 48, 40);
        town.Building(BuildingType.GatherersCamp, 14, 46);
        for (var i = 0; i < 40; i++)
        {
            town.Tree(48 + (i % 8), 48 + (i / 8 * 2));
        }
        for (var i = 0; i < 12; i++)
        {
            town.Wild((WildType)(i % 6), 8 + i, 52);
        }
        Good[] goods = [Good.Bread, Good.Grain, Good.Flour, Good.Water];
        var start = goods.ToDictionary(good => good, town.Total);
        Dictionary<Good, int> eaten = goods.ToDictionary(good => good, _ => 0);
        int trees = 0, sacks = 0, plants = 0, stones = 0, ready = 0, walls = 0;
        for (var tick = 0; tick < Calendar.TicksPerYear; tick++)
        {
            if (tick == 1)
            {
                // The town would learn this oven in the middle of the year, and then a jar gives more loaves.
                KnowledgeRules.Teach(world, [Piece.DomeOven]);
            }
            if (tick == 2_000)
            {
                town.Order(new PlaceBuilding(BuildingType.Hut, 10, 42, 0));
                town.Order(new PlaceBuilding(BuildingType.Store, 52, 10, 0));
            }
            if (tick == 5_000 && world.All<Site>().Select(item => (Entity?)item.Entity).LastOrDefault() is { } site)
            {
                town.Order(new CancelSite(site.Id));
            }
            var falling = world.All<Falling>().Select(item => item.Entity).ToArray();
            var plots = world.All<Plot>().Where(item => !item.Component.IsBare).Select(item => item.Entity).ToArray();
            var sites = world.All<Site>().Select(item => item.Entity).ToArray();
            var hands = world.All<Doing>().Where(item => item.Component.Act.Deed is Deed.Eat or Deed.Gather)
                .Select(item => (item.Entity, item.Component.Act, world.Get<Hands>(item.Entity))).ToArray();
            var now = world.Now;
            world.Tick();
            foreach (var (_, supper) in world.All<Supper>().Where(item => item.Component.Cooked >= now))
            {
                // What goes into a pot is a meal too.
                foreach (var food in eaten.Keys.ToArray())
                {
                    eaten[food] += supper.From[food];
                }
            }
            trees += falling.Count(tree => !world.Has<Falling>(tree));
            sacks += plots.Count(plot => world.TryGet<Plot>(plot, out var after) && after.IsBare);
            foreach (var done in sites.Where(done => world.Has<Building>(done) && !world.Has<Site>(done)))
            {
                ready++;
                walls += world.Get<Building>(done).Kind.Cost[Good.Stone];
            }
            foreach (var (person, act, before) in hands)
            {
                if (!world.TryGet<Hands>(person, out var after))
                {
                    continue;
                }
                if (act.Deed == Deed.Eat && eaten.ContainsKey(act.Good))
                {
                    eaten[act.Good] += Math.Max(0, before.Holds(act.Good) - after.Holds(act.Good));
                }
                foreach (var found in WildKinds.Goods.Where(_ => act.Deed == Deed.Gather))
                {
                    var more = Math.Max(0, after.Holds(found) - before.Holds(found));
                    plants += found is Good.Berries or Good.Greens ? more : 0;
                    stones += found == Good.Stone ? more : 0;
                }
            }
        }
        var baked = town.Total(Good.Bread) - start[Good.Bread] + eaten[Good.Bread];
        var drawn = town.Total(Good.Water) - start[Good.Water] + (baked / 9);
        var milled = start[Good.Grain] + sacks - eaten[Good.Grain] - town.Total(Good.Grain);
        var log = CityLog.Of(world);
        Assert.Equal(
            (trees, sacks, plants, milled, baked, drawn),
            (Count(town, Statistic.TreesCut), Count(town, Statistic.SacksHarvested), Count(town, Statistic.WildFoodGathered), Count(town, Statistic.SacksMilled), Count(town, Statistic.LoavesBaked), Count(town, Statistic.WaterDrawn)));
        Assert.Equal(
            (stones, walls, ready, eaten[Good.Bread], log.Born, log.Arrived),
            (Count(town, Statistic.StonesDug), Count(town, Statistic.StonesLaid), Count(town, Statistic.BuildingsFinished), Count(town, Statistic.LoavesEaten), Count(town, Statistic.ChildrenBorn), Count(town, Statistic.PeopleArrived)));
        Assert.True(trees > 5 && sacks > 20 && milled > 5 && baked > 40 && plants > 0 && stones > 0 && ready > 0 && log.Born + log.Arrived > 0, $"{Statistics.Of(world).Total}");
    }

    [Fact]
    public void What_comes_back_from_a_site_or_from_an_old_building_counts_nowhere()
    {
        var town = new SmallTown();
        town.Person(20, 26);
        town.Building(BuildingType.Store, 30, 30, 0, (Good.Wood, 40), (Good.Straw, 20));
        var site = town.Site(BuildingType.Hut, 40, 20);
        town.World.Set(site, new Stock(town.World.Get<Building>(site).Kind.Cost));
        town.Order(new CancelSite(site.Id));
        var hut = town.Building(BuildingType.Hut, 20, 20);
        town.Order(new Demolish(hut.Id));
        town.Until(() => !town.World.Has<Building>(hut), 6_000);
        Assert.True(GoodsLog.Of(town.World).Made[Good.Wood] > 0);
        Assert.Equal([], Counted(town.World));
    }

    [Fact]
    public void The_stones_of_a_wall_count_when_the_building_is_ready_and_a_road_does_not()
    {
        var town = new SmallTown();
        Finish(BuildingType.Road, 30);
        Assert.Equal([], Counted(town.World));
        var cost = Finish(BuildingType.Well, 20);
        Assert.True(cost[Good.Stone] > 0);
        Assert.Equal([Statistic.StonesLaid, Statistic.BuildingsFinished], Counted(town.World));
        Assert.Equal((cost[Good.Stone] + cost[Good.Block], 1), (Count(town, Statistic.StonesLaid), Count(town, Statistic.BuildingsFinished)));

        Amounts Finish(BuildingType type, int c)
        {
            var site = town.Site(type, c, 20);
            var (building, work) = (town.World.Get<Building>(site), LandGifts.WorkToBuild(town.World, town.World.Get<Building>(site)));
            // An old site can have more than the building needs. The rest lies on the ground.
            town.World.Set(site, new Stock(building.Kind.Cost.With(Good.Stone, 3)));
            Construction.Build(town.World, site, work - 1);
            Assert.Equal([], Counted(town.World));
            Construction.Build(town.World, site, 1);
            Assert.False(town.World.Has<Site>(site));
            return building.Kind.Cost;
        }
    }

    [Theory]
    [InlineData(BuildingType.ClayPit, Good.WoodSpade, Statistic.ClayDug)]
    [InlineData(BuildingType.Quarry, Good.StonePick, Statistic.StonesDug)]
    [InlineData(BuildingType.BlockQuarry, Good.StonePick, Statistic.StonesDug)]
    public void Each_pit_counts_what_people_dig_out(BuildingType type, Good tool, Statistic statistic)
    {
        var town = new SmallTown();
        var pit = town.Building(type, 20, 20);
        var digger = town.Puppet(22, 22);
        town.World.Set(digger, new Hands(Good.None, 0, tool));
        town.World.Set(digger, town.World.Get<Building>(pit).Middle);
        // Also when the player leads the body by hand.
        town.Do(digger, Act.Work(Deed.Dig, pit), 20_000);
        Assert.Equal([statistic], Counted(town.World));
        Assert.Equal(town.World.Get<Stock>(pit).Held.Total, Count(town, statistic));
    }

    [Fact]
    public void A_lesson_counts_one_whatever_it_is_about()
    {
        var town = new SmallTown();
        var school = town.Building(BuildingType.School, 30, 34, 2);
        var teacher = town.Settler(30, 30);
        town.Run(1);
        Schools.EndLesson(town.World, school, teacher);
        Schools.EndLesson(town.World, school, teacher);
        Assert.Equal(2, Count(town, Statistic.LessonsGiven));
    }

    [Fact]
    public void Each_city_counts_what_its_own_people_do()
    {
        var town = new SmallTown();
        var city = town.City(20, 60);
        var (tree, stranger) = (town.Tree(30, 30), town.Person(30, 31).For(town, city));
        town.World.Set(stranger, new Hands(Good.None, 0, Good.StoneAxe));
        town.World.Set(stranger, new Controlled());
        town.World.Set(stranger, SmallTown.At(30, 30) with { Z = SmallTown.At(30, 30).Z + 900 });
        town.Do(stranger, Act.Work(Deed.Chop, tree));
        Assert.Equal(0, Count(town, Statistic.TreesCut, city));
        town.Until(() => !town.World.Has<Falling>(tree), 200);
        Assert.Equal((1, 0), (Count(town, Statistic.TreesCut, city), Count(town, Statistic.TreesCut)));
    }

    [Fact]
    public void A_new_year_begins_at_zero_and_the_total_goes_on()
    {
        var town = new SmallTown();
        Statistics.Add(town.World, Ownership.FirstCity, Statistic.TreesCut, 3);
        var statistics = Statistics.Of(town.World);
        Assert.Equal((3, 0), (statistics.InYear(Statistic.TreesCut, 0), statistics.InYear(Statistic.TreesCut, Calendar.TicksPerYear)));

        // Nobody cuts a tree for more than a year.
        town.WaitUntil((2 * Calendar.TicksPerYear) + 5);
        Statistics.Add(town.World, Ownership.FirstCity, Statistic.TreesCut, 2);
        Statistics.Add(town.World, Ownership.FirstCity, Statistic.TreesCut, 2);
        statistics = Statistics.Of(town.World);
        Assert.Equal((7, 4), (statistics.Total[Statistic.TreesCut], statistics.InYear(Statistic.TreesCut, town.World.Now)));
    }

    // Two computers of one shared city compare this number.
    [Fact]
    public void The_state_hash_sees_each_count_and_a_save_keeps_it()
    {
        var town = new SmallTown();
        Statistics.Add(town.World, Ownership.FirstCity, Statistic.TreesCut, 3);
        var hash = town.World.StateHash();
        var opened = SavedWorld.Of(SaveFile.Payload(town.World)).Build([]);
        Assert.Equal((hash, 3), (opened.StateHash(), Statistics.Of(opened).Total[Statistic.TreesCut]));
        Statistics.Add(opened, Ownership.FirstCity, Statistic.TreesCut, 1);
        Assert.NotEqual(hash, opened.StateHash());
    }

    [Fact]
    public void An_old_save_counts_from_the_moment_when_it_opens()
    {
        var town = new SmallTown();
        var city = town.City(20, 60);
        town.Run(2_000);
        Assert.Equal((0, 0), (Statistics.Of(town.World).Since, Statistics.Of(town.World, city).Since));
        var saved = SavedWorld.Of(SaveFile.Payload(town.World));
        SaveSteps.All[51 - 2](saved);
        var opened = saved.Build([]);
        Assert.Equal((2_000, 2_000), (Statistics.Of(opened).Since, Statistics.Of(opened, city).Since));
        Assert.Equal([], Counted(opened));
    }
}
