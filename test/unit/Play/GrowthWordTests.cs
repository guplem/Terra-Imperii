using Terra.Play.Goods;
using Terra.Play.History;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Play.Tests;

public sealed class GrowthWordTests
{
    private static readonly Texts English = Texts.Load("en");

    private static string[] Missing(IReadOnlyList<GrowthLine> lines) => [.. lines.Where(line => !line.IsMet).Select(line => line.Text)];

    [Fact]
    public void Each_missing_condition_says_its_numbers_and_the_repair()
    {
        var (town, store) = Hamlet(1, 2, (Good.Bread, 6), (Good.Wood, 3));
        town.Run(1);
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Set(person, new Mood(-8, new([new(MoodCause.NoWork, -8)])));
        }
        var lines = GrowthWords.Families(town.World, English);
        Assert.Equal(
            ["No home has two free beds. Build a hut", $"Little food: for {CityWords.Days(English, Pantry())} days with the new family, and 3.5 are needed. Plough a small field", "Little wood to welcome more people: 3 of 8 logs. Build a chopping place", "People are unhappy. What hurts most: the lack of work. Give people work"],
            Missing(lines));
        Assert.Equal([BuildingType.Hut, BuildingType.FieldChest, BuildingType.ChoppingPlace, null], lines.Select(line => line.Help!.Build));
        Assert.Equal(4, lines[^1].People.Count);

        // The repair follows what the city has already.
        var farm = town.Farm(12, 20, 20);
        var camp = town.Site(BuildingType.WoodCamp, 44, 20);
        lines = GrowthWords.Families(town.World, English);
        Assert.EndsWith("Give people work in the farm", lines[1].Text);
        Assert.EndsWith("Finish the wood camp", lines[2].Text);
        Assert.Equal((farm.Id, camp.Id), (lines[1].Help!.Target, lines[2].Help!.Target));
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 20))));
        lines = GrowthWords.Families(town.World, English);
        Assert.Equal([false, true, true, false], lines.Select(line => line.IsMet));
        Assert.Equal("Enough wood to welcome a family: 20 logs", lines[2].Text);

        int Pantry() => Growth.Families(town.World)[1].Now;
    }

    // The way from the field to the bread has three workplaces, and the first weak one is the reason for the hunger.
    [Fact]
    public void The_repair_for_food_names_the_workplace_that_is_missing_and_not_always_the_farm()
    {
        var (town, _) = Hamlet(1, 3, (Good.Bread, 1), (Good.Wood, 40));
        town.Deposit(1, 100, Good.Clay);
        var farm = town.Farm(12, 20, 20);
        Hire(farm, 0);
        Says("Build a mill", BuildingType.Mill);
        Hire(town.Building(BuildingType.Mill, 44, 20), 1);
        Says("Build an oven", BuildingType.Oven);
        var site = town.Site(BuildingType.Bakery, 44, 30);
        Assert.Equal(site.Id, Says("Finish the bakery", null));
        town.World.Destroy(site);
        var bakery = town.Building(BuildingType.Bakery, 44, 40);
        town.World.Set(bakery, new Stock(Amounts.Of((Good.Flour, 1), (Good.Water, 1))));
        Assert.Equal(bakery.Id, Says("Give people work in the bakery", null));
        town.World.Set(bakery, Stock.Empty);
        Hire(bakery, 2);

        // Everybody works, and the first harvest is not in yet. So one more farm would help nobody.
        Says("The first harvest is still in the field", null);
        town.World.Set(town.World.All<Land>()[0].Entity, GoodsLog.Empty with { Made = Amounts.Of((Good.Grain, 20)) });

        // A second farm gets nobody while the first one still has free places.
        Assert.Equal(farm.Id, Says("Give more people work in the farm", null));
        for (var i = town.World.Get<Building>(farm).Kind.Jobs; i > 1; i--)
        {
            town.World.Set(town.Person(20 + i, 26), new Job(farm.Id, false));
        }
        Says("Plough another small field", BuildingType.FieldChest);

        // Flour for everybody waits for an oven.
        town.World.Set(bakery, new Stock(Amounts.Of((Good.Flour, 8))));
        Says("Build another oven", BuildingType.Oven);

        // In winter the ripe grain still waits for people. After that the field sleeps, and a new one gives nothing before the spring.
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        foreach (var (place, _) in town.World.All<Stock>())
        {
            town.World.Set(place, Stock.Empty);
        }
        foreach (var (plot, plant) in town.World.All<Plot>())
        {
            town.World.Set(plot, plant with { SownAt = 10 });
        }
        Assert.EndsWith(". Give people work in the farm", WithoutFarmers());
        foreach (var (plot, plant) in town.World.All<Plot>())
        {
            town.World.Set(plot, plant with { SownAt = -1 });
        }
        Assert.EndsWith(". In spring the fields grow again", WithoutFarmers());

        string WithoutFarmers()
        {
            foreach (var (person, job) in town.World.All<Job>())
            {
                if (job.Workplace == farm.Id)
                {
                    town.World.Remove<Job>(person);
                }
            }
            return GrowthWords.Families(town.World, English)[1].Text;
        }

        void Hire(Entity place, int person) => town.World.Set(town.World.All<Needs>()[person].Entity, new Job(place.Id, false));

        int Says(string repair, BuildingType? build)
        {
            var line = GrowthWords.Families(town.World, English)[1];
            Assert.EndsWith($". {repair}", line.Text);
            Assert.Equal(build, line.Help!.Build);
            return line.Help.Target;
        }
    }

    // The player wanted less wood. Then one more camp would get only one person too.
    [Fact]
    public void With_less_work_the_repair_is_more_people_and_not_a_second_camp()
    {
        var (town, _) = Hamlet(2, 2, (Good.Bread, 80));
        var camp = town.Building(BuildingType.WoodCamp, 44, 20);
        town.Tree(44, 12);
        town.World.Set(town.World.All<Needs>()[0].Entity, new Job(camp.Id, false));
        town.World.Set(town.World.Create(), new WorkChoice(BuildingType.WoodCamp, Importance.Low));
        var line = GrowthWords.Families(town.World, English)[2];
        Assert.EndsWith(". Give more people work in the wood camp", line.Text);
        Assert.Equal((camp.Id, null), (line.Help!.Target, line.Help.Build));
    }

    [Fact]
    public void Each_workplace_of_the_food_of_each_people_has_a_repair() =>
        Assert.All(
            from people in Enum.GetValues<Civilization>() from type in PeopleKinds.Of(people).FoodChain.Select(PeopleKinds.Of(people).First) from state in "none site empty few more".Split(' ') select $"growth.advice.{type}.{state}",
            key => Assert.True(English.Has(key), key));

    [Fact]
    public void Each_home_that_is_larger_than_the_simplest_one_has_its_advice() =>
        Assert.All(
            Enum.GetValues<Civilization>().Select(PeopleKinds.Of).SelectMany(people => people.All(Role.Home).Where(type => people.Of(type).Home!.Beds > people.Of(people.First(Role.Home)).Home!.Beds)),
            type => Assert.True(English.Has($"growth.advice.large-home.{type}"), $"{type}"));

    // Each reason that hurts has something that helps. When nothing can help, the words say so.
    [Theory]
    [InlineData(MoodCause.Hungry, 1, "hunger. Plough a small field", BuildingType.FieldChest)]
    [InlineData(MoodCause.Hungry, 80, "hunger. There is enough, but the homes are far from it. A store nearer to them makes the way short", null)]
    [InlineData(MoodCause.Porridge, 80, "meals without bread. Plough a small field", BuildingType.FieldChest)]
    [InlineData(MoodCause.Cold, 1, "the cold. Build a chopping place", BuildingType.ChoppingPlace)]
    [InlineData(MoodCause.Cold, 80, "the cold. There is enough, but the homes are far from it. A store nearer to them makes the way short", null)]
    [InlineData(MoodCause.Thirsty, 80, "thirst. Build a well on blue ground near the homes", BuildingType.DugWell)]
    [InlineData(MoodCause.WaterFar, 80, "water far from home. Build a well on blue ground near the homes", BuildingType.DugWell)]
    [InlineData(MoodCause.Homeless, 80, "the lack of a home. Build a hut", BuildingType.Hut)]
    [InlineData(MoodCause.LongWalk, 80, "the long walk to work. Build a hut near the work", BuildingType.Hut)]
    [InlineData(MoodCause.Tired, 80, "too little sleep. Build a hut near the work", BuildingType.Hut)]
    [InlineData(MoodCause.Ill, 80, "bad health. Food, water and warm homes help", null)]
    [InlineData(MoodCause.NoWork, 80, "the lack of work. Give people work", null)]
    [InlineData(MoodCause.Grief, 80, "the loss of a relative. Only time helps", null)]
    public void Each_reason_of_a_bad_mood_has_its_repair(MoodCause cause, int goods, string repair, BuildingType? build)
    {
        var (town, _) = Hamlet(1, 2, (Good.Bread, goods), (Good.Wood, goods));
        town.Run(1);
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Set(person, new Mood(-8, new([new(cause, -8)])));
        }
        foreach (var line in new[] { GrowthWords.Families(town.World, English)[^1], GrowthWords.Births(town.World, English)[^1] })
        {
            Assert.Equal(GrowthPart.Mood, line.Part);
            Assert.EndsWith($". What hurts most: {repair}", line.Text);
            Assert.Equal(build, line.Help!.Build);

            // A click goes to the repair, or to the people when no place helps.
            Assert.Equal(build is null, line.People.Count > 0);
        }
    }

    // Nobody has a child each season. It is no problem, so nothing asks for a repair.
    [Fact]
    public void After_a_birth_the_couple_rests_and_the_page_does_not_promise_a_child()
    {
        var (town, _) = Hamlet(2, 1, (Good.Bread, 80), (Good.Wood, 40));
        town.Run(1);
        var woman = town.World.All<Family>().Single(item => town.World.Get<Citizen>(item.Entity).Sex == Sex.Female);
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Set(person, new Mood(5, MoodReasons.None));
        }
        Assert.All(GrowthWords.Births(town.World, English), line => Assert.True(line.IsMet));
        Assert.True(LifeWords.Of(town.World, English, LifePage.Mood, LifeTime.Day).IsWell);
        town.World.Set(woman.Entity, woman.Component with { LastBirth = 0 });
        var rest = Assert.Single(GrowthWords.Births(town.World, English), line => !line.IsMet);
        Assert.Equal(("Each young couple had a child less than a year ago. The next one comes later", null), (rest.Text, rest.Help));
        Assert.True(rest.Meter.IsShort);
        Assert.All(Enum.GetValues<LifePage>(), page => Assert.False(LifeWords.Of(town.World, English, page, LifeTime.Day).IsWell));
        Assert.Equal(Level.Good, LifeWords.Of(town.World, English, LifePage.People, LifeTime.Day).Growth!.Births[0].Level);
    }

    // A family of five fills a hut alone. One more hut would not help it.
    [Theory]
    [InlineData(3, "No young couple has a free bed at home. A timber house has one more bed", BuildingType.TimberHouse)]
    [InlineData(1, "No young couple has a free bed at home. Build a hut", BuildingType.Hut)]
    public void A_full_family_needs_a_larger_home_and_a_shared_home_needs_a_second_one(int children, string text, BuildingType build)
    {
        var (town, _) = Hamlet(1, 0, (Good.Bread, 80), (Good.Wood, 20));
        var couple = town.Couple(24, 35);
        for (var i = 0; i < children; i++)
        {
            town.Child(26 + i, 36, 5 + i, couple);
        }
        for (var i = children; i < 3; i++)
        {
            town.Settler(30 + i, 36, 60);
        }
        town.Run(1);
        var line = Assert.Single(GrowthWords.Births(town.World, English), line => !line.IsMet && line.Part == GrowthPart.Beds);
        Assert.Equal((text, build, couple.Woman.Id), (line.Text, line.Help!.Build, line.Help.Target));
    }

    [Fact, Trait("Time", "Long")]
    public void No_page_says_that_all_is_well_while_nobody_can_come()
    {
        var (town, store) = Hamlet(3, 2, (Good.Bread, 40), (Good.Grain, 20), (Good.Wood, 40));
        town.Run(1);
        BeHappy();
        // The people have nothing to do, so the page of the work has its own line. The statistics say only what was.
        Assert.Equal([true, true, false, true, false], Enum.GetValues<LifePage>().Select(page => Look(page).IsWell));
        Assert.Equal("All is ready: a new family comes soon", Look(LifePage.People).Growth!.Outlook);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 14), (Good.Wood, 40))));
        Assert.All(Enum.GetValues<LifePage>(), page => Assert.False(Look(page).IsWell));
        Assert.StartsWith("No new family comes now. Little food", Assert.Single(Look(LifePage.Mood).Problems).Text);

        // Only the page of the people says it in its first line. A condition with enough shows no limit.
        Assert.Equal(("", "No family wants to come"), (Look(LifePage.Mood).Now.Words, Look(LifePage.People).Now.Words));
        Assert.All(Look(LifePage.People).Growth!.Families, line => Assert.Equal(line.Meter!.IsShort && line.Meter.Text.Length > 0, line.Meter.Text.Contains('/', StringComparison.Ordinal)));
        Assert.Equal([true, false, true, true], Look(LifePage.People).Growth!.Families.Select(row => row.IsDone));
        Assert.Null(Look(LifePage.Mood).Growth);

        // In winter nobody travels. The player can repair nothing, but the city does not grow.
        FillStore();
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        town.Building(BuildingType.Hut, 14, 44);
        FillStore();
        BeHappy();
        Assert.False(GrowthWords.StandsStill(town.World));
        Assert.Equal("Nobody travels in winter. New families come again in spring", Look(LifePage.People).Growth!.Outlook);
        Assert.Empty(Look(LifePage.Mood).Problems);
        Assert.False(Look(LifePage.Mood).IsWell);

        LifeSheet Look(LifePage page) => LifeWords.Of(town.World, English, page, LifeTime.Day);

        void FillStore() => town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 900), (Good.Wood, 900))));

        void BeHappy()
        {
            foreach (var (person, _) in town.World.All<Needs>())
            {
                town.World.Set(person, new Mood(5, MoodReasons.None));
            }
        }
    }

    [Fact]
    public void A_traveller_speaks_in_the_notices_and_is_nobody_of_a_city()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 30, 30);
        var person = town.Person(34, 34);
        town.World.Set(person, new Sim.Cities.Owner(person.Id));
        town.World.Set(person, new Traveller(GrowthPart.Food, SmallTown.At(0, 0), 0));
        Assert.Empty(CityWords.AllNotices(town.World, English));
        Assert.Equal(("Walks to the store", ""), GrowthWords.Passer(town.World, English, person.Id));
        Assert.Equal(("Looks for a home", "Walks to the store"), (PersonWords.Job(town.World, English, person.Id), PersonWords.Doing(town.World, English, person.Id)));
        town.World.Set(person, new Traveller(GrowthPart.Food, SmallTown.At(0, 0), 0, 0));
        var notice = Assert.Single(CityWords.AllNotices(town.World, English));
        Assert.Equal(("A traveller at the store: “Good land, but little bread.”", person.Id), (notice.Text, notice.Target));
        Assert.True(Kind.Of(town.World, person.Id).IsForeign);
        var (words, help) = GrowthWords.Passer(town.World, English, person.Id);
        Assert.Equal("“Good land, but little bread.”", words);
        Assert.StartsWith("Little food", help);
        Assert.Equal(0, CityState.Of(town.World).People);
        town.WaitUntil(Traveller.Stands);
        Assert.Equal(("Goes on to another place", ""), GrowthWords.Passer(town.World, English, person.Id));
        Assert.Equal("Goes on to another place", PersonWords.Doing(town.World, English, person.Id));
        Assert.DoesNotContain(CityWords.AllNotices(town.World, English), item => item.Key == "notice.traveller");
    }

    [Theory]
    [InlineData(1, 1, "Aquí viven 1 adulto y 1 niño.")]
    [InlineData(5, 0, "Aquí viven 5 adultos y 0 niños.")]
    public void One_child_is_not_one_children(int adults, int children, string words) =>
        Assert.Equal(words, GrowthWords.Inhabitants(Texts.Load("es"), adults, children));

    // The code makes these keys from parts, so nothing else finds a missing one.
    [Theory]
    [InlineData("traveller.Food traveller.Wood traveller.Mood growth.advice.Farm.none growth.advice.Farm.site growth.advice.Farm.empty")]
    [InlineData("growth.advice.Farm.more growth.advice.WoodCamp.none growth.advice.WoodCamp.site growth.advice.WoodCamp.empty growth.advice.WoodCamp.more growth.family.Beds")]
    [InlineData("growth.family.Food growth.family.Wood growth.family.Mood growth.birth.Couple growth.birth.Beds growth.birth.Food")]
    [InlineData("growth.birth.Mood growth.doors growth.winter growth.soon growth.stands")]
    public void Each_reason_and_each_repair_has_words(string keys) =>
        Assert.All(keys.Split(' '), key => Assert.True(English.Has(key), key));

    // The bread went 60, 24, 48, 60 in the first minute, because a load in the hands did not count.
    [Fact]
    public void In_the_first_minutes_a_number_of_the_bar_changes_only_when_something_happened()
    {
        var world = NewGame.Create(GameChoices.Land(7) with { Neighbors = [Civilization.Rome] }, GameRules.Systems());
        var (before, was) = (CityGoods.Count(world)[(int)Good.Bread].Total, GoodsLog.Of(world));
        Assert.Equal(48, before);
        var mostInHands = 0;
        for (var i = 0; i < 1_200; i++)
        {
            world.Tick();
            var (count, log) = (CityGoods.Count(world)[(int)Good.Bread], GoodsLog.Of(world));
            Assert.Equal(before + log.Made[Good.Bread] - was.Made[Good.Bread] - (log.Used[Good.Bread] - was.Used[Good.Bread]), count.Total);
            mostInHands = Math.Max(mostInHands, count.InHands);
            (before, was) = (count.Total, log);
        }
        Assert.True(mostInHands > 5);
    }

    // A village begins with bread for its own people only. A new game must not begin with a sign of a problem.
    [Fact]
    public void The_bar_warns_of_too_little_for_a_new_family_only_after_the_first_harvest()
    {
        var world = NewGame.Create(GameChoices.Land(7), GameRules.Systems());
        Assert.Contains(Growth.Families(world), need => need is { Part: GrowthPart.Food, IsMet: false });
        Assert.False(GrowthWords.NeedsCare(world));

        var later = new SmallTown();
        later.Settler(20, 20);
        later.Run(GrowthWords.FirstDays);
        Assert.True(GrowthWords.NeedsCare(later.World));
    }

    [Fact]
    public void A_site_says_whether_the_goods_are_missing_or_only_not_there_yet()
    {
        var town = new SmallTown();
        // The well of Egypt is only of stone, so the sentences speak of one good.
        Culture.Settle(town.World, Civilization.Egypt);
        var store = town.Building(BuildingType.Store, 28, 28, 0, (Good.Stone, 60));
        var site = Site(40);
        var need = BuildingKinds.Of(BuildingType.Well, Civilization.Egypt).Cost[Good.Stone];
        Assert.Equal($"You have all of it: {need} stones. The people of the site will bring it", BuildingWords.State(town.World, English, site.Id));
        var carrier = town.Person(30, 34);
        town.World.Set(carrier, new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Stone, 2));
        Assert.Equal("On the way: 2 stones. The rest lies ready", BuildingWords.State(town.World, English, site.Id));
        town.World.Set(town.Person(31, 34), new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Stone, need));
        Assert.Equal($"On the way: {need} stones", BuildingWords.State(town.World, English, site.Id));

        // The last two stones are in the hands of the carrier, and two sites cannot have the same ones.
        town.World.Set(store, new Stock(Amounts.Of((Good.Stone, need - 2))));
        town.World.Set(carrier, new Hands(Good.Stone, 2, Good.None));
        Assert.StartsWith("On the way", BuildingWords.State(town.World, English, site.Id));
        var second = Site(48);
        Assert.Equal($"The site waits for {need} stones", BuildingWords.State(town.World, English, second.Id));
        town.World.Set(store, new Stock(Amounts.Of((Good.Stone, 1))));
        Assert.Equal($"The site waits for {need - 3} stones", BuildingWords.State(town.World, English, site.Id));

        Entity Site(int column) => Construction.Found(town.World, Culture.Plan(town.World, BuildingType.Well, column, 28, 0), false);
    }
}
