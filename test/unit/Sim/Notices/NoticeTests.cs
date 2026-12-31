using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Tests.Living;
using Terra.Sim.Work;
using Xunit;
using static Terra.Sim.Tests.Living.Settlers;

namespace Terra.Sim.Tests.Notices;

public sealed class NoticeTests
{
    private static Notice? Find(SmallTown town, NoticeKind kind) =>
        town.World.All<Notice>().Select(item => item.Component).SingleOrDefault(notice => notice.Kind == kind);

    [Fact]
    public void A_city_with_no_food_warns_first_and_much_later_loses_people()
    {
        var (town, _) = Hamlet(2, 4, (Good.Bread, 50), (Good.Wood, 40));
        var warned = town.Until(() => Find(town, NoticeKind.LittleFood) is { Severity: Severity.Warning }, Day);
        var danger = town.Until(() => Find(town, NoticeKind.LittleFood) is { Severity: Severity.Danger }, 2 * Day);
        var died = town.Until(() => CityLog.Of(town.World).DiedOfHunger > 0, 5 * Day);
        // Ten real minutes are one day.
        Assert.True(danger > Day / 4 && died > Day, $"{warned}, {danger}, {died}");
        Assert.Contains(town.World.All<Notice>(), item => item.Component is { Kind: NoticeKind.DiedOfHunger, Severity: Severity.Danger });
        Assert.All(town.World.All<Notice>().GroupBy(item => item.Component.Kind), group => Assert.Single(group));
    }

    [Fact]
    public void The_food_notice_goes_away_with_the_problem_and_keeps_its_start_while_it_lasts()
    {
        var (town, store) = Hamlet(1, 2, (Good.Bread, 12));
        town.Run(60);
        var first = Find(town, NoticeKind.LittleFood)!;
        Assert.Equal(store.Id, first.Place);
        town.Run(200);
        Assert.Equal(first.Since, Find(town, NoticeKind.LittleFood)!.Since);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80))));
        town.Run(100);
        Assert.Null(Find(town, NoticeKind.LittleFood));
    }

    [Theory]
    [InlineData(1, Severity.Info)]
    [InlineData(2, Severity.Warning)]
    [InlineData(3, Severity.Danger)]
    public void The_warning_about_wood_comes_long_before_the_winter(int season, Severity severity)
    {
        var (town, store) = Hamlet(2, 2);
        var day = season * Calendar.DaysPerSeason;
        for (var i = 0; i <= day; i++)
        {
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80))));
            town.Run(i == day ? 100 : Day);
        }
        Assert.Equal(severity, Find(town, NoticeKind.LittleFuel)?.Severity);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 60))));
        town.Run(100);
        Assert.Null(Find(town, NoticeKind.LittleFuel));
    }

    [Theory]
    [InlineData(1, Severity.Info)]
    [InlineData(2, Severity.Warning)]

    // The homes have their logs, so it is no danger. Only a wall can take them.
    [InlineData(3, Severity.Warning)]
    public void Open_sites_that_need_the_logs_of_the_winter_give_the_notice_but_change_no_work(int day, Severity severity)
    {
        var (town, store) = Hamlet(2, 1, (Good.Bread, 80), (Good.Wood, 40));
        town.WaitUntil(day * Calendar.TicksPerSeason);
        for (var i = 0; i < 6; i++)
        {
            town.Site(BuildingType.Hut, 4 + (i * 6), 4);
        }

        // With the logs at home, no wall can take them.
        FillStores(Pantry.WinterLogs);
        Assert.Null(Find(town, NoticeKind.LittleFuel));
        FillStores(0);
        Assert.Equal(severity, Find(town, NoticeKind.LittleFuel)?.Severity);
        Assert.Equal(Pantry.MissingWinterLogs(town.World), Find(town, NoticeKind.LittleFuel)!.Count);

        // The homes need no more than their own fire, however much the sites take.
        Assert.InRange(Pantry.MissingWinterLogs(town.World), 1, 2 * Pantry.LogsPerWinter);

        // The cutters and the school follow only the homes.
        Assert.True(Pantry.MissingFuel(town.World) <= 0);
        Assert.False(Schools.IsShort(town.World, Good.Wood, Ownership.FirstCity));

        void FillStores(int atHome)
        {
            // Up to the next look of the rules. Nobody carries far in so short a time.
            town.Run(50);
            foreach (var (home, _) in town.World.All<Household>())
            {
                town.World.Set(home, new Stock(Amounts.Of((Good.Wood, atHome))));
            }
            town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 80), (Good.Wood, 30))));
            town.Run(50);
        }
    }

    [Fact]
    public void Homes_far_from_water_and_people_without_a_home_give_one_notice_each()
    {
        var town = new SmallTown(200);
        town.Building(BuildingType.Well, 10, 10);
        town.Building(BuildingType.Hut, 150, 150);
        for (var i = 0; i < 8; i++)
        {
            town.Settler(150 + i, 156);
        }
        town.Run(60);
        Assert.Equal((Severity.Warning, 1), (Find(town, NoticeKind.WaterFar)!.Severity, Find(town, NoticeKind.WaterFar)!.Count));
        Assert.Equal(3, Find(town, NoticeKind.NoHome)!.Count);
        town.Building(BuildingType.Well, 158, 150);
        town.Building(BuildingType.Hut, 160, 160);
        town.Run(700);
        Assert.Null(Find(town, NoticeKind.WaterFar));
        Assert.Null(Find(town, NoticeKind.NoHome));
    }

    [Fact]
    public void Thirst_has_its_own_notice_with_the_people_and_those_who_go_away_do_not_count()
    {
        var town = new SmallTown();
        town.WaitUntil(Calendar.TicksPerSeason);
        town.Building(BuildingType.Well, 24, 20);
        town.Building(BuildingType.Hut, 20, 20);
        var dry = Needs.Fresh with { Water = 0, Food = 0, Health = 500 };
        var guest = town.Settler(20, 26, needs: dry);
        town.World.Set(guest, new Leaving(SmallTown.At(0, 26), Day));
        town.World.Set(guest, new Mood(-50, MoodReasons.None, 0));
        town.Settler(22, 26);
        town.Run(51);
        Assert.All((NoticeKind[])[NoticeKind.Thirsty, NoticeKind.Unhappy], kind => Assert.Null(Find(town, kind)));
        Assert.Equal(0, Find(town, NoticeKind.LittleFood)!.Count);
        for (var i = 0; i < 2; i++)
        {
            town.World.Set(town.Settler(30 + i, 26, needs: dry), new Controlled());
        }
        town.Run(100);
        Assert.Equal((Severity.Danger, 2), (Find(town, NoticeKind.Thirsty)!.Severity, Find(town, NoticeKind.Thirsty)!.Count));
        Assert.Null(Find(town, NoticeKind.WaterFar));
    }

    [Fact]
    public void Freezing_people_have_a_notice_also_when_the_store_is_full_of_wood()
    {
        var town = new SmallTown();
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        town.Building(BuildingType.Store, 40, 40, 0, (Good.Wood, 40));
        var home = town.Building(BuildingType.Hut, 20, 30);
        var cold = town.Settler(20, 26, needs: Needs.Fresh with { Warmth = 0, Health = 900 });
        town.World.Set(cold, new Controlled());
        town.World.Set(cold, new Resident(home.Id));
        town.Settler(22, 26);
        town.Run(51);
        Assert.Equal((Severity.Danger, 1), (Find(town, NoticeKind.Freezing)!.Severity, Find(town, NoticeKind.Freezing)!.Count));
        Assert.Null(Find(town, NoticeKind.LittleFuel));

        // The home has wood, and the person is only outside. That is no danger for the city.
        town.World.Set(home, new Stock(Amounts.Of((Good.Wood, 2))));
        town.Run(100);
        Assert.Null(Find(town, NoticeKind.Freezing));
    }

    // A family that moved into a house with no logs. The player can still help.
    [Fact]
    public void A_cold_home_has_a_warning_before_anybody_loses_health()
    {
        var town = new SmallTown();
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        var home = town.Building(BuildingType.Hut, 20, 30);
        var cold = town.Settler(20, 26, needs: Needs.Fresh with { Warmth = Needs.Urgent - 1 });
        town.World.Set(cold, new Controlled());
        town.World.Set(cold, new Resident(home.Id));
        town.Run(51);
        Assert.Equal((Severity.Warning, Needs.Full), (Find(town, NoticeKind.Freezing)!.Severity, town.World.Get<Needs>(cold).Health));
    }

    [Fact]
    public void Who_freezes_with_no_home_needs_a_home_and_not_wood()
    {
        var town = new SmallTown();
        town.WaitUntil(3 * Calendar.TicksPerSeason);
        var person = town.Settler(20, 26);
        town.World.Set(person, new Controlled());
        town.Run(51);
        Assert.Equal(Severity.Warning, Find(town, NoticeKind.NoHome)!.Severity);
        town.World.Set(person, Needs.Fresh with { Warmth = 0, Health = 900 });
        town.Run(100);
        Assert.Equal(Severity.Danger, Find(town, NoticeKind.NoHome)!.Severity);
        Assert.Null(Find(town, NoticeKind.Freezing));
    }

    private static void FirstSteps(SmallTown town)
    {
        town.Building(BuildingType.Mill, 8, 8);
        town.Building(BuildingType.Bakery, 8, 20);
    }

    [Fact]
    public void Nobody_says_in_winter_that_a_family_would_come()
    {
        var (town, _) = Hamlet(1, 2, (Good.Bread, 80), (Good.Wood, 40));
        FirstSteps(town);
        town.Run(151);
        Assert.NotNull(Find(town, NoticeKind.HomesFull));
        var (cold, _) = Hamlet(1, 0, (Good.Bread, 80), (Good.Wood, 40));
        cold.WaitUntil(3 * Calendar.TicksPerSeason);
        cold.Couple(28, 35);
        cold.Couple(30, 35);
        FirstSteps(cold);
        cold.Run(151);
        Assert.Null(Find(cold, NoticeKind.HomesFull));
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(4, true)]
    public void Full_homes_give_advice_only_when_no_family_fits(int people, bool isFull)
    {
        var (town, _) = Hamlet(1, people / 2, (Good.Bread, 80), (Good.Wood, 40));
        town.Run(151);
        Assert.Null(Find(town, NoticeKind.HomesFull)); // The city has no bakery yet, so other things come first.
        FirstSteps(town);
        town.Run(100);
        Assert.Equal(isFull, Find(town, NoticeKind.HomesFull) != null);
    }

    [Fact]
    public void News_counts_the_people_and_ends_after_a_day()
    {
        var town = new SmallTown();
        for (var i = 0; i < 3; i++)
        {
            Deaths.Die(town.World, town.Settler(20 + i, 20), DeathCause.Cold);
        }
        Assert.Equal(3, Find(town, NoticeKind.DiedOfCold)!.Count);
        town.Run(Day + 100);
        Assert.Null(Find(town, NoticeKind.DiedOfCold));
    }

    // 22 loaves for four people last a little longer than the time that starts a notice.
    [Theory]
    [InlineData(12, true)]
    [InlineData(22, false)]
    public void The_food_notice_ends_a_little_later_than_it_starts_so_it_does_not_blink(int before, bool stays)
    {
        var (town, store) = Hamlet(1, 2, (Good.Bread, before));
        town.Run(51);
        Assert.Equal(before == 12, Find(town, NoticeKind.LittleFood) != null);
        town.World.Set(store, new Stock(Amounts.Of((Good.Bread, 22))));
        town.Run(100);
        Assert.Equal(stays, Find(town, NoticeKind.LittleFood) != null);
    }

    [Fact]
    public void Unhappy_people_give_a_notice_after_half_a_bad_day_and_it_becomes_urgent_before_they_leave()
    {
        var town = new SmallTown();
        town.WaitUntil(2 * Calendar.TicksPerSeason);
        var person = town.Settler(20, 20, needs: Needs.Fresh with { LastMeal = Good.Grain });
        void Sad(int since) => town.World.Set(person, new Mood(-50, MoodReasons.None, town.World.Now - since));
        Sad(0);
        town.Run(51);
        Assert.Null(Find(town, NoticeKind.Unhappy));
        Sad(Day / 2);
        town.Run(100);
        Assert.Equal(Severity.Warning, Find(town, NoticeKind.Unhappy)!.Severity);
        Sad(MigrationSystem.Patience - (Day / 4));
        town.Run(100);
        Assert.Equal(Severity.Danger, Find(town, NoticeKind.Unhappy)!.Severity);
    }

    [Fact]
    public void A_wood_camp_with_no_tree_near_tells_it_until_another_camp_has_trees()
    {
        var town = new SmallTown(200);
        town.Settler(20, 20);
        var camp = town.Building(BuildingType.WoodCamp, 20, 30);
        var tree = town.Tree(40, 30);
        town.Tree(150, 150);
        town.Run(60);
        Assert.Null(Find(town, NoticeKind.NoTrees));
        town.World.Destroy(tree);
        town.Run(100);
        Assert.Equal((Severity.Warning, camp.Id), (Find(town, NoticeKind.NoTrees)!.Severity, Find(town, NoticeKind.NoTrees)!.Place));
        town.Building(BuildingType.WoodCamp, 140, 150);
        town.Run(100);
        Assert.Equal((Severity.Info, 1), (Find(town, NoticeKind.NoTrees)!.Severity, Find(town, NoticeKind.NoTrees)!.Count));

        // Each camp knows its own trees, also when a young one grows up.
        Assert.Equal([camp], town.World.All<BareCamp>().Select(item => item.Entity));
        town.Tree(40, 30);
        town.Run(100);
        Assert.Empty(town.World.All<BareCamp>());
        Assert.Null(Find(town, NoticeKind.NoTrees));
    }

    [Fact]
    public void The_advice_about_clothes_waits_for_the_second_summer_and_counts_only_what_people_can_wear()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 40, 40);
        int? Missing(Severity severity, params (Good, int)[] goods)
        {
            town.World.Set(store, new Stock(Amounts.Of(goods)));
            foreach (var person in town.World.All<Needs>())
            {
                town.World.Set(person.Entity, Needs.Fresh);
            }
            town.Run(100);
            var notice = Find(town, NoticeKind.FewClothes);
            Assert.True(notice == null || notice.Severity == severity);
            return notice?.Count;
        }
        void People()
        {
            // Two adults with nothing, one with new clothes, and a baby. Nobody moves.
            foreach (var (c, age, isWarm) in ((int, int, bool)[])[(20, 25, false), (21, 25, false), (22, 25, true), (23, 1, false)])
            {
                var person = town.Settler(c, 26, age);
                town.World.Set(person, new Controlled());
                if (isWarm)
                {
                    town.World.Set(person, new Garment(town.World.Now + Garment.Lasts));
                }
            }
        }

        // The first autumn: the city has other cares.
        town.Building(BuildingType.Sheepfold, 50, 20);
        town.WaitUntil(2 * Calendar.TicksPerSeason);
        People();
        Assert.Null(Missing(Severity.Info));
        foreach (var (person, _) in town.World.All<Needs>())
        {
            town.World.Destroy(person);
        }

        town.WaitUntil(5 * Calendar.TicksPerSeason);
        People();
        Assert.Equal(2, Missing(Severity.Info));
        Assert.Equal(1, Missing(Severity.Info, (Good.Clothes, 1)));

        // Who leaves the city needs no clothes from it.
        var leaver = town.World.All<Needs>().First(item => !town.World.Has<Garment>(item.Entity)).Entity;
        town.World.Set(leaver, new Leaving(new(0, 0), town.World.Now));
        Assert.Equal(1, Missing(Severity.Info));
        town.World.Remove<Leaving>(leaver);

        // Wool helps only when somebody can weave it.
        Assert.Equal(2, Missing(Severity.Info, (Good.Wool, 5)));
        town.Building(BuildingType.Weaver, 50, 40);
        Assert.Null(Missing(Severity.Info, (Good.Wool, 5)));
    }

    [Fact]
    public void In_autumn_missing_clothes_are_a_warning_but_only_for_a_city_with_sheep()
    {
        var town = new SmallTown();
        town.WaitUntil(6 * Calendar.TicksPerSeason);
        town.World.Set(town.Settler(20, 26), new Controlled());
        town.Run(100);
        Assert.Equal(Severity.Info, Find(town, NoticeKind.FewClothes)?.Severity);
        town.Building(BuildingType.Sheepfold, 50, 20);
        town.Run(100);
        Assert.Equal(Severity.Warning, Find(town, NoticeKind.FewClothes)?.Severity);
    }

    // Nobody weaves in a hamlet, so the notice would ask for the impossible.
    [Fact]
    public void A_hamlet_with_no_wool_reads_nothing_about_warm_clothes()
    {
        var town = new SmallTown(stage: 0);
        town.WaitUntil(6 * Calendar.TicksPerSeason);
        town.World.Set(town.Settler(20, 26), new Controlled());
        town.Run(100);
        Assert.Null(Find(town, NoticeKind.FewClothes));
        StageRules.Open(town.World, 1);
        town.Run(100);
        Assert.NotNull(Find(town, NoticeKind.FewClothes));
    }
}
