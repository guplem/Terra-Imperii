using Terra.Play.Goods;
using Terra.Play.History;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Play.Tests.History;

public sealed class LifeTests
{
    private static readonly Texts English = Texts.Load("en");

    private static LifeSheet Look(SmallTown town, LifePage page, LifeTime time = LifeTime.Day) => LifeWords.Of(town.World, English, page, time);

    private static string Sentence(SmallTown town, LifePage page, int chart = 0, LifeTime time = LifeTime.Day) => Look(town, page, time).Charts[chart].Sentence;

    // The top bar has a small triangle beside the days of food.
    [Fact]
    public void The_triangle_of_the_food_compares_with_a_day_ago()
    {
        var (town, _) = Hamlet(2, 4, (Good.Bread, 50), (Good.Wood, 40));
        Assert.Equal(0, FoodTrend.Of(town.World, 0));
        town.Run(Day + (Day / 2));
        var before = CityHistory.Of(town.World)!.Samples.Items.Last(sample => sample.At <= town.World.Now - Day).FoodDays;
        Assert.Equal((1, 0, -1), (FoodTrend.Of(town.World, before + 50), FoodTrend.Of(town.World, before + 5), FoodTrend.Of(town.World, before - 50)));
    }

    [Fact]
    public void A_hungry_city_shows_it_on_the_page_one_day_before_the_first_death()
    {
        var (town, _) = Hamlet(2, 4, (Good.Bread, 50), (Good.Wood, 40));
        var warned = -1;
        for (var tick = 0; CityLog.Of(town.World).DiedOfHunger == 0; tick += 50)
        {
            Assert.True(tick < 5 * Day);
            town.Run(50);
            if (warned < 0 && Look(town, LifePage.Food) is { Charts: [{ Level: not Level.Good } food, ..], Problems.Count: > 0 } page)
            {
                warned = tick;
                Assert.EndsWith("Nobody grows grain. Build a farm.", food.Sentence);
                Assert.Contains(page.Problems, row => row.Notice?.Key == "notice.LittleFood");
                Assert.Equal((page.Problems[0].Brief, page.Problems[0].Text), (page.Now.Words, page.Now.More));
            }
        }
        Assert.True(town.World.Now - warned > Day, $"warned at {warned}, and somebody died at {town.World.Now}");
        Assert.Contains(Look(town, LifePage.Food).Marks, mark => mark.Kind == MarkKind.Hunger && mark.Text.Contains("Hunger", StringComparison.Ordinal));
        Assert.Matches("(1 person|[2-9] people) died of hunger$", Sentence(town, LifePage.People, 1));
        Assert.Equal(Level.Bad, Look(town, LifePage.People).Charts[1].Level);
    }

    [Fact]
    public void A_sentence_compares_with_yesterday_and_the_line_ends_at_this_moment()
    {
        var (town, _) = Hamlet(3, 5, (Good.Bread, 100), (Good.Grain, 40), (Good.Wood, 40));
        town.Run(Day);
        Assert.EndsWith("at the start", Sentence(town, LifePage.People).Replace(" yesterday", "", StringComparison.Ordinal));
        town.Run(Day + 700);
        var before = CityHistory.Of(town.World)!.Samples.Items.Last(sample => sample.At <= town.World.Now - Day).People;
        for (var i = town.People(); i < before + 2; i++)
        {
            town.Settler(20 + i, 50);
        }
        var page = Look(town, LifePage.People);
        Assert.Equal($"{before + 2} people live here, 2 more than yesterday", page.Charts[0].Sentence);
        Assert.Equal(new ChartHead($"{before + 2}", 2, "2"), page.Charts[0].Head);
        Assert.Equal((4, 1), (page.Charts[0].Lines.Count, page.Charts[0].Simple.Lines.Count));
        Assert.Equal((town.World.Now, before + 2), (page.To, page.Charts[0].Lines[0].Points[^1].Value));
        Assert.Equal(6, page.Charts[0].Lines[0].Points.Count);

        var food = Pantry.FoodDays(town.World);
        Assert.StartsWith($"The food lasts {CityWords.Days(English, food)} days, ", Sentence(town, LifePage.Food));
        Assert.Contains(" fewer than yesterday", Sentence(town, LifePage.Food));
        Assert.Matches(@"^You have \d+ (loaf|loaves)\. In the last day: 0 made, \d+ used$", Sentence(town, LifePage.Food, 1));
    }

    // The reason must be true: a present is no harvest, and a load for a neighbor is no meal.
    [Theory]
    [InlineData(true, 0, "A neighbor brought much of it.")]
    [InlineData(false, 0, "Much of it went to a neighbor.")]
    [InlineData(null, 4, "There are more people to feed.")]
    public void The_sentence_about_food_knows_the_neighbor_and_the_new_people(bool? comes, int more, string why)
    {
        var (town, store) = Hamlet(3, 3, (Good.Bread, 80), (Good.Grain, 60));
        town.Farm(12, 20, 20);
        town.Run(CityHistory.Interval + 100);
        var (land, log) = town.World.All<GoodsLog>().Single();
        var grain = town.Stored(store, Good.Grain);
        if (comes is { } isGift)
        {
            var (change, load) = (isGift ? 20 : -40, Amounts.Of((Good.Grain, isGift ? 20 : 40)));
            town.World.Set(store, new Stock(town.World.Get<Stock>(store).Held.With(Good.Grain, change)));
            town.World.Set(land, isGift ? log with { Got = load } : log with { Given = load });
        }
        for (var i = 0; i < more; i++)
        {
            town.Settler(20 + i, 50);
        }
        Assert.True(grain > 40);
        Assert.EndsWith(why, Sentence(town, LifePage.Food));
    }

    // In spring a healthy city eats its stock, and it needs no new farm.
    [Theory]
    [InlineData(200, 60, "Your people live from their stock until the harvest.")]
    [InlineData(45, 28, "Your people eat more than they make. Build another farm.")]
    public void Only_a_city_in_need_hears_that_it_needs_a_farm(int before, int eaten, string why)
    {
        var (town, store) = Hamlet(3, 5, (Good.Bread, 0), (Good.Grain, 60));
        town.Farm(12, 20, 20);
        town.World.Set(store, new Stock(Amounts.Of((Good.Grain, before))));
        town.Run(CityHistory.Interval + 100);
        town.World.Set(store, new Stock(town.World.Get<Stock>(store).Held.With(Good.Grain, -eaten)));
        town.Run(100);
        Assert.EndsWith(why, Sentence(town, LifePage.Food));
    }

    [Fact]
    public void One_death_is_not_the_reason_of_a_large_harvest()
    {
        var (town, store) = Hamlet(3, 5, (Good.Bread, 80), (Good.Grain, 60));
        town.Farm(12, 20, 20);
        town.Run(CityHistory.Interval + 100);
        var (land, log) = town.World.All<GoodsLog>().Single();
        town.World.Set(store, new Stock(town.World.Get<Stock>(store).Held.With(Good.Grain, 200)));
        town.World.Set(land, log with { Made = log.Made.With(Good.Grain, 200) });
        town.World.Destroy(town.World.All<Citizen>()[^1].Entity);
        Assert.EndsWith("Your people make more food than they eat.", Sentence(town, LifePage.Food));
    }

    [Fact, Trait("Time", "Long")]
    public void The_bars_of_a_long_time_lose_no_event()
    {
        var (town, _) = Hamlet(6, 4, (Good.Bread, 80), (Good.Grain, 80), (Good.Wood, 60));
        town.Run(Calendar.TicksPerYear + Calendar.TicksPerSeason + 333);
        var log = GoodsLog.Of(town.World);
        var bread = Look(town, LifePage.Food, LifeTime.All).Charts.Single(chart => chart.Name == "Bread");
        Assert.Equal(log.Used[Good.Bread], bread.Bars.Single(bars => !bars.IsUp).Steps.Sum(step => step.Value));
        Assert.InRange(bread.Bars[0].Steps.Count, 8, 18);
        Assert.Equal(["Summer", "Autumn", "Winter", "Spring", "Summer"], Look(town, LifePage.Mood, LifeTime.Year).Axis.Select(word => word.Text));
    }

    [Fact]
    public void The_work_page_says_who_works_where_and_a_click_selects_the_place()
    {
        var town = new SmallTown();
        var camp = town.Building(BuildingType.WoodCamp, 10, 10);
        var mill = town.Building(BuildingType.Mill, 30, 10, 0, (Good.Grain, 4));
        town.Tree(16, 16);
        for (var i = 0; i < 4; i++)
        {
            town.Settler(20 + i, 20);
        }
        town.Run(30);
        var rows = Look(town, LifePage.Work).Rows;
        Assert.Equal([camp.Id], rows.Single(row => row.Text == "Wood camp").Things);
        town.World.Remove<Sim.Work.Job>(town.World.All<Sim.Work.Job>().Single(job => job.Component.Workplace == mill.Id).Entity);
        var empty = Look(town, LifePage.Work);
        Assert.Equal(("0/1", Level.Bad), empty.Rows.Where(row => row.Text == "Mill").Select(row => (row.Value, row.Level)).Single());
        Assert.Equal([mill.Id], empty.Rows.Single(row => row.Text == "Mill").Things);
        Assert.Contains(empty.Problems, row => row.Text == "Mill: nobody works here" && row.Notice?.Target == mill.Id);

        // The same problem is one of the food too.
        Assert.Contains(Look(town, LifePage.Food).Problems, row => row.Notice?.Target == mill.Id);
    }

    [Fact]
    public void The_mood_page_names_what_changed_the_most_and_who_feels_it()
    {
        var town = new SmallTown();
        int[] people = [town.Settler(20, 20).Id, town.Settler(21, 20).Id];
        void Feel(params MoodReason[] reasons)
        {
            foreach (var person in people)
            {
                town.World.Set(new(person), new Mood(reasons.Sum(reason => reason.Value), new(reasons)));
            }
        }
        town.Run(100);
        Feel(new MoodReason(MoodCause.Bread, 10), new MoodReason(MoodCause.Homeless, -15));
        new HistorySystem().Tick(town.World);
        town.Run(1);
        Feel(new MoodReason(MoodCause.Homeless, -15));
        Assert.EndsWith("10 points worse than at the start. Fewer people feel this now: Eats bread", Look(town, LifePage.Mood).Charts[0].Sentence);
        Feel(new MoodReason(MoodCause.Hungry, -35), new MoodReason(MoodCause.Homeless, -15));
        town.World.Set(new(people[1]), new Mood(-15, new([new(MoodCause.Homeless, -15)])));
        var page = Look(town, LifePage.Mood);
        Assert.Equal("The mood is very bad, 27 points worse than at the start. What hurt most: Is hungry", page.Charts[0].Sentence);
        Assert.Equal([("−17", "Is hungry: 1 person", people[..1]), ("−15", "Has no home: 2 people", people)], page.Rows.Select(row => (row.Value, row.Text, row.Things.ToArray())));
    }

    [Fact]
    public void The_bar_at_the_top_and_the_page_count_the_same_people()
    {
        var town = new SmallTown();
        var leaver = town.Settler(20, 20);
        town.Settler(21, 20);
        town.World.Set(leaver, new Leaving(town.World.Get<Position>(leaver), town.World.Now));
        Assert.Equal(1, CityState.Of(town.World).People);
        Assert.StartsWith("1 person lives here", Look(town, LifePage.People).Charts[0].Sentence);
        Assert.Single(CityWords.Free(town.World));

        // The misery of the family on the road is not the mood of the people who stay.
        foreach (var (person, _) in town.World.All<Citizen>())
        {
            var value = person == leaver ? -40 : 10;
            town.World.Set(person, new Mood(value, new([new(value < 0 ? MoodCause.Hungry : MoodCause.Bread, value)])));
        }
        Assert.Equal(10, CityState.Of(town.World).Mood);
        Assert.Equal([("+10", "Eats bread: 1 person")], Look(town, LifePage.Mood).Rows.Select(row => (row.Value, row.Text)));
    }

    [Fact]
    public void An_old_city_says_that_its_charts_begin_now()
    {
        var (town, _) = Hamlet(2, 2, (Good.Bread, 50));
        town.Run(CityHistory.Interval + 100);
        Assert.Empty(Look(town, LifePage.People).Beginning);
        foreach (var (entity, _) in town.World.All<CityHistory>())
        {
            town.World.Remove<CityHistory>(entity);
        }
        var first = Look(town, LifePage.People, LifeTime.All);
        Assert.Equal($"{town.People()} people live here", first.Charts[0].Sentence);
        town.Run(2);
        Assert.StartsWith("The charts begin", Look(town, LifePage.People).Beginning);
        Assert.StartsWith("Since these charts began: ", Sentence(town, LifePage.People, 1, LifeTime.All));
    }

    // Both languages, each page and each time, through a year with a new building, a hunger and a winter with no wood.
    [Fact, Trait("Time", "Long")]
    public void No_sentence_shows_a_key()
    {
        var (town, store) = Hamlet(3, 5, (Good.Bread, 20), (Good.StoneAxe, 3), (Good.StonePick, 3), (Good.StoneFieldTools, 3));
        var site = town.Site(BuildingType.WoodCamp, 45, 20);
        Texts[] languages = [.. Texts.Languages.Select(Texts.Load)];
        var said = new HashSet<string>();
        for (var i = 0; i < 80; i++)
        {
            town.Run(Calendar.TicksPerYear / 80);
            if (i is > 10 and < 76 && i % 5 == 0)
            {
                // The hunger is over, and the winter comes with no wood.
                town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80))));
            }
            if (i is >= 62 and < 67)
            {
                // The long autumn brought them enough wood, so the test takes it away.
                town.World.All<Stock>().ToList().ForEach(item => town.World.Set(item.Entity, new Stock(item.Component.Held.With(Good.Wood, -item.Component.Held[Good.Wood]))));
                town.World.All<Needs>().ToList().ForEach(item => town.World.Set(item.Entity, item.Component with { Warmth = 0, Health = 500 }));
            }
            if (i == 30)
            {
                town.Farm(12, 20, 20);
                town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 4))));
            }
            foreach (var texts in languages)
            {
                foreach (var page in Enum.GetValues<LifePage>())
                {
                    foreach (var time in Enum.GetValues<LifeTime>())
                    {
                        var sheet = LifeWords.Of(town.World, texts, page, time);
                        string[] all =
                        [
                            sheet.Beginning, sheet.RowsTitle, .. sheet.Axis.Select(word => word.Text), .. sheet.Marks.Select(mark => mark.Text),
                            .. sheet.Charts.SelectMany(chart => (string[])[chart.Title, chart.Sentence, .. chart.Lines.Select(line => line.Name), .. chart.Bars.Select(bars => bars.Name)]),
                            .. sheet.Rows.Concat(sheet.Problems).Select(row => row.Text),
                        ];
                        Assert.All(all, text => Assert.DoesNotMatch(@"\{|life\.[a-z]|[a-z]\.[A-Z]", text));
                        said.UnionWith(all);
                    }
                }
            }
        }
        Assert.Contains(said, text => text.Contains("Hard winter", StringComparison.Ordinal));
        Assert.Contains(said, text => text.EndsWith("New: Wood camp", StringComparison.Ordinal));
        Assert.Contains(said, text => text.Contains("Hunger.", StringComparison.Ordinal));
    }
}
