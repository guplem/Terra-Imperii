using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Terrain;
using Terra.Sim.Tests.Living;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.History;

public sealed class HistoryTests
{
    private const int Quarter = CityHistory.Interval;

    private static CityHistory Of(SmallTown town) => CityHistory.Of(town.World)!;

    private static int Living(World world) => world.All<Citizen>().Count(item => !world.Has<Leaving>(item.Entity) && !world.Has<Terra.Sim.Families.Traveller>(item.Entity));

    // Without the goods of a site: they are walls already.
    private static int Held(SmallTown town, Good good) =>
        town.Total(good) - town.World.All<Site>().Sum(site => town.Stored(site.Entity, good));

    [Fact, Trait("Time", "Long")]
    public void Two_years_of_a_city_are_exactly_what_somebody_counted_each_tick()
    {
        var (town, _) = Hamlet(6, 5, (Good.Bread, 60), (Good.Grain, 40), (Good.Wood, 60), (Good.Straw, 12), (Good.Stone, 20), (Good.StoneAxe, 14), (Good.StonePick, 14), (Good.StoneFieldTools, 14));
        var world = town.World;
        town.Farm(12, 20, 60);
        town.Building(BuildingType.Mill, 38, 24);
        town.Building(BuildingType.Bakery, 42, 30);
        town.Building(BuildingType.WoodCamp, 48, 40);
        for (var i = 0; i < 40; i++)
        {
            town.Tree(48 + (i % 8), 48 + (i / 8 * 2));
        }
        var start = GoodKinds.All.ToDictionary(good => good, good => Held(town, good));
        var people = Living(world);
        int harvested = 0, logs = 0, eaten = 0;
        for (var tick = 0; tick <= 2 * Calendar.TicksPerYear; tick++)
        {
            if (tick == 2_000)
            {
                // The first site is ready some time later, and the second one goes away again with its goods.
                town.Order(new PlaceBuilding(BuildingType.Hut, 10, 42, 0));
                town.Order(new PlaceBuilding(BuildingType.Store, 52, 10, 0));
            }
            if (tick == 5_000 && world.All<Site>().Select(item => (Entity?)item.Entity).LastOrDefault() is { } site)
            {
                town.Order(new CancelSite(site.Id));
            }
            var plots = world.All<Plot>();
            var trees = world.All<Falling>().ToDictionary(item => item.Entity, item => Fells.Logs(world.Get<Stump>(item.Entity)));
            var loaves = world.All<Hands>().Where(item => world.TryGet<Doing>(item.Entity, out var doing) && doing.Act.Deed == Deed.Eat && doing.Act.Good != Good.Stew)
                .ToDictionary(item => item.Entity, item => item.Component.Amount);
            var now = world.Now;
            world.Tick();

            // What goes into a pot is a meal too.
            eaten += world.All<Supper>().Where(item => item.Component.Cooked >= now).Sum(item => item.Component.From[Good.Bread] + item.Component.From[Good.Grain]);
            harvested += plots.Count(plot => !plot.Component.IsBare && world.Get<Plot>(plot.Entity).IsBare);
            logs += trees.Where(tree => !world.Has<Falling>(tree.Key)).Sum(tree => tree.Value);
            eaten += loaves.Where(item => world.TryGet<Hands>(item.Key, out var hands) && !world.Has<Leaving>(item.Key) && hands.Amount < item.Value)
                .Sum(item => item.Value - world.Get<Hands>(item.Key).Amount);
            if (tick % Quarter != 0 || tick == 0)
            {
                continue;
            }
            var last = Of(town).Samples.Items[^1];
            Assert.Equal(tick, last.At);
            var log = CityLog.Of(world);
            Assert.Equal(log, last.Log);
            Assert.Equal(Living(world), last.People);
            Assert.Equal(people + log.Born + log.Arrived - log.Left - log.DiedOfAge - log.DiedOfHunger - log.DiedOfThirst - log.DiedOfCold, last.People);
            foreach (var good in GoodKinds.All)
            {
                Assert.Equal(Held(town, good), last.Stock[good]);
                Assert.True(
                    start[good] + last.Goods.Made[good] - last.Goods.Used[good] == last.Stock[good],
                    $"tick {tick}, {good}: {start[good]} + {last.Goods.Made[good]} - {last.Goods.Used[good]} is not {last.Stock[good]}");
            }
            Assert.Equal(harvested, last.Goods.Made[Good.Grain]);
            Assert.InRange(last.Goods.Made[Good.Wood] - logs, 0, 12);
            Assert.Equal(eaten, last.Goods.Used[Good.Bread] + last.Goods.Used[Good.Grain] - last.Goods.Made[Good.Flour]);
            Assert.Equal((Pantry.FoodDays(world), Mood.Average(world)), (last.FoodDays, last.Mood));
        }
        Assert.True(harvested > 20 && logs > 20 && eaten > 100, $"{harvested} sacks, {logs} logs, {eaten} meals");
        Assert.Equal((2 * Calendar.TicksPerYear / Quarter) + 1, Of(town).Samples.Items.Count);
        Assert.Contains(Of(town).Marks.Items, mark => mark is { Kind: MarkKind.Built, Type: BuildingType.Hut, Count: 1 });
    }

    [Fact]
    public void The_samples_say_who_lives_and_works_here()
    {
        var town = new SmallTown();
        town.Building(BuildingType.WoodCamp, 10, 10);
        for (var i = 0; i < 40; i++)
        {
            town.Tree(4 + (i % 20 * 2), 24 + (i / 20 * 2));
        }
        for (var i = 0; i < 4; i++)
        {
            town.Settler(20 + i, 20);
        }
        town.Settler(26, 20, age: 6);
        town.Settler(27, 20, age: 60);
        town.Run(Quarter + 1);
        var last = Of(town).Samples.Items[^1];
        Assert.Equal((1, 4, 1), (last.Children, last.Adults, last.Old));
        Assert.Equal((3, 2), (last.Workers, last.Free));
        Assert.Equal(town.World.All<Mood>().Sum(item => item.Component.Value), last.Reasons.Items.Sum(reason => reason.Value));
    }

    // Five hundred years in small steps. The history itself never looks at the time between them.
    [Fact]
    public void The_history_never_grows_past_its_limit_and_still_shows_the_whole_time()
    {
        var samples = Samples.None;
        var type = 0;
        var marks = Marks.None;
        var one = new Sample(
            0, 100, 100, 100, new(9_000, 9_000, 9_000, 9_000, 9_000, 9_000, 9_000),
            Amounts.Of([.. Goods.Select(good => (good, 9_000))]),
            new(Many, Many, Many, Many), 1_000, 1_000, 200, 200, 200, -50, new(Enum.GetValues<MoodCause>().Select(cause => new MoodReason(cause, -5_000))));
        const int quarters = 500 * 16;
        for (var i = 0; i <= quarters; i++)
        {
            samples = samples.With(one with { At = (long)i * Quarter });
            marks = marks.With(new(i % 3 == 0 ? MarkKind.Hunger : MarkKind.Built, (long)i * Quarter, (long)i * Quarter, (BuildingType)(type++ % 12), 1));
            Assert.InRange(samples.Items.Count, 1, Samples.Most);
            Assert.InRange(marks.Items.Count, 1, Marks.Most);
        }
        var at = samples.Items.Select(sample => (int)(sample.At / Quarter)).ToArray();
        Assert.Equal((0, quarters), (at[0], at[^1]));
        Assert.Equal(Enumerable.Range(quarters - Samples.Recent + 1, Samples.Recent), at[^Samples.Recent..]);
        // No hole is larger than one part in fifteen of the whole time.
        Assert.True(at.Zip(at.Skip(1), (a, b) => b - a).Max() <= quarters / 15);
        Assert.Equal(0, marks.Items[0].At);

        var world = new World(1, []);
        world.Set(world.Create(), new CityHistory(samples, marks));
        using var stream = new MemoryStream();
        new WorldWriter(stream).Write(world);
        Assert.InRange(stream.Length, 1, MostBytes);
    }

    [Fact]
    public void People_who_freeze_with_no_home_make_a_hard_winter_too()
    {
        var town = new SmallTown();
        Entity[] people = [town.Settler(20, 20), town.Settler(21, 20), town.Settler(22, 20)];
        town.Run(60);
        foreach (var person in people[1..])
        {
            town.World.Set(person, town.World.Get<Needs>(person) with { Warmth = 0, Health = 1 });
        }
        town.World.Set(town.World.Create(), new Notice(NoticeKind.NoHome, Severity.Danger, SmallTown.At(20, 20), 0, 3, 0, 0));
        new HistorySystem().Tick(town.World);
        Assert.Equal((MarkKind.HardWinter, 2), Of(town).Marks.Items.Select(mark => (mark.Kind, mark.Count)).Single());
    }

    [Fact]
    public void New_buildings_never_push_a_hunger_out()
    {
        var hunger = new Mark(MarkKind.Hunger, 2 * Quarter, 3 * Quarter, default, 90);
        var marks = Marks.None.With(new(MarkKind.Hunger, 0, 0, default, 5)).With(hunger);
        for (var i = 4; i < 200; i++)
        {
            marks = marks.With(new(MarkKind.Built, i * Quarter, i * Quarter, (BuildingType)(i % 5), 1));
        }
        Assert.Equal(Marks.Most, marks.Items.Count);
        Assert.Contains(hunger, marks.Items);
    }

    // For the save, before it presses the bytes together. Each sample counts each good and each reason of the mood, so more of
    // them need more. This city has all of them at once, and no real city does.
    private static int MostBytes => 37_000 + (2_600 * Goods.Count());

    private static Amounts Many { get; } = Amounts.Of([.. Goods.Select(good => (good, 900_000))]);

    // The history does not count the arms.
    private static IEnumerable<Good> Goods => GoodKinds.All.Where(good => !GoodKinds.IsArm(good));

    [Fact]
    public void A_hunger_is_one_mark_as_long_as_it_lasts()
    {
        var (town, _) = Hamlet(2, 4, (Good.Bread, 30), (Good.Wood, 40));
        town.Until(() => CityLog.Of(town.World).DiedOfHunger > 0, 5 * Day);
        var hunger = Assert.Single(Of(town).Marks.Items, mark => mark.Kind == MarkKind.Hunger);
        Assert.InRange(town.World.Now - hunger.Until, 0, 200);
        Assert.True(hunger.Until - hunger.At > 1_000 && hunger.Count > 1, $"{hunger}");
    }

    [Fact]
    public void Two_buildings_of_a_type_in_the_same_hours_are_one_mark_and_a_road_is_none()
    {
        var town = new SmallTown();
        town.Run(1);
        CityHistory.Built(town.World, 0, new(BuildingType.Hut, 1, 1, 0));
        CityHistory.Built(town.World, 0, new(BuildingType.Hut, 1, 1, 0));
        CityHistory.Built(town.World, 0, new(BuildingType.Road, 1, 1, 0));
        CityHistory.Built(town.World, 5, new(BuildingType.Mill, 1, 1, 0));
        Assert.Equal(new Mark(MarkKind.Built, 1, 1, BuildingType.Hut, 2), Assert.Single(Of(town).Marks.Items));
    }

    [Fact]
    public void An_old_save_begins_its_history_at_the_moment_when_it_opens()
    {
        var (town, _) = Hamlet(2, 2, (Good.Bread, 50));
        town.Run(2_000);
        foreach (var (entity, _) in town.World.All<CityHistory>())
        {
            town.World.Remove<CityHistory>(entity);
        }
        town.Run(1);
        Assert.Equal(2_000, Assert.Single(Of(town).Samples.Items).At);
    }
}
