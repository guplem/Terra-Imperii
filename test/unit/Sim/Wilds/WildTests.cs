using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Sim.Tests.Wilds;

public class WildTests
{
    private const long Summer = Calendar.TicksPerSeason;
    private const long Autumn = 2 * Summer;
    private const long Winter = 3 * Summer;
    private const long Year = Calendar.TicksPerYear;

    [Theory]
    [InlineData(WildType.Greens, 3, 0, 0, 0)]
    [InlineData(WildType.BerryBush, 0, 4, 4, 0)]
    [InlineData(WildType.FruitTree, 0, 0, 8, 0)]
    [InlineData(WildType.HighGrass, 4, 4, 4, 4)]
    [InlineData(WildType.LooseStones, 4, 4, 4, 4)]
    public void Each_season_gives_its_own_things(WildType type, int spring, int summer, int autumn, int winter)
    {
        var wild = new Wild(type, 1000, 0, WildKinds.Of(type).Most);
        Assert.Equal([spring, summer, autumn, winter], new[] { 10, Summer, Autumn, Winter }.Select(now => WildRules.Left(wild, now)));
        Assert.Equal([spring, summer, autumn, winter], new[] { 10, Summer, Autumn, Winter }.Select(now => WildRules.Left(wild, now + (3 * Year))));
    }

    [Fact]
    public void An_empty_bush_gives_as_often_in_a_year_as_a_season_has_days()
    {
        // Berries have two seasons, so a harvest needs two days.
        const long two = 2 * Calendar.TicksPerDay;
        var bush = new Wild(WildType.BerryBush, 1000, 0, 0, Summer + 500);
        Assert.Equal((0, 4), (WildRules.Left(bush, Summer + two - 1), WildRules.Left(bush, Summer + two)));
        Assert.Equal(Summer + two, WildRules.NextHarvest(bush, Summer + 600));
        Assert.InRange(WildRules.Fullness(bush, Summer + (two / 2)), 400, 600);
        var harvests = 0;
        for (var now = 0L; now < Year; now += 500)
        {
            if (WildRules.Left(bush, now) > 0 || now == Summer)
            {
                (harvests, bush) = (harvests + 1, bush with { Picked = now });
            }
        }
        Assert.Equal(Calendar.DaysPerSeason, harvests);
    }

    [Fact]
    public void After_the_last_harvest_a_bush_is_full_again_in_the_next_summer()
    {
        var bush = new Wild(WildType.BerryBush, 1000, 0, 0, Winter - 500);
        Assert.Equal(0, WildRules.Left(bush, Year));
        Assert.Equal(4, WildRules.Left(bush, Year + Summer));
        Assert.Equal(Year + Summer, WildRules.NextHarvest(bush, Winter));
        Assert.Null(WildRules.NextHarvest(bush, Year + Summer));
        Assert.InRange(WildRules.Fullness(bush, Year + (Summer / 2)), 400, 600);
    }

    [Fact]
    public void Straw_grows_again_in_one_day_and_the_winter_does_not_count()
    {
        var grass = new Wild(WildType.HighGrass, 1000, 0, 0, Summer);
        Assert.Equal(0, WildRules.Left(grass, Summer + Calendar.TicksPerDay - 1));
        Assert.Equal(4, WildRules.Left(grass, Summer + Calendar.TicksPerDay));
        Assert.Equal(Summer + Calendar.TicksPerDay, WildRules.NextHarvest(grass, Summer + 10));

        var late = grass with { Picked = Winter - (Calendar.TicksPerDay / 6) };
        Assert.Equal(0, WildRules.Left(late, Year));
        Assert.Equal(4, WildRules.Left(late, Year + (Calendar.TicksPerDay * 5 / 6)));
        Assert.Equal(Year + (Calendar.TicksPerDay * 5 / 6), WildRules.NextHarvest(late, Winter + 10));
    }

    [Fact]
    public void A_person_sent_to_a_bush_fills_the_basket_from_the_group_and_brings_it_to_the_store()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 10, 10);
        var (first, second, far) = (town.Wild(WildType.Greens, 30, 30), town.Wild(WildType.Greens, 32, 31), town.Wild(WildType.Greens, 56, 56));
        var person = town.Person(26, 26);
        town.Order(new Send(person.Id, new(ErrandKind.Gather, first.Id)));
        town.Until(() => town.Stored(store, Good.Greens) == 6, 3_000);
        Assert.Equal([0, 0, 3], new[] { first, second, far }.Select(source => WildRules.Left(town.World.Get<Wild>(source), town.World.Now)));
    }

    [Fact]
    public void Small_stones_are_gone_when_somebody_took_them_all()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 10, 10);
        var stones = town.Wild(WildType.LooseStones, 26, 20);
        var person = town.Person(26, 22);
        for (var load = 1; load <= 2; load++)
        {
            town.Order(new Send(person.Id, new(ErrandKind.Gather, stones.Id)));
            town.Until(() => town.Stored(store, Good.Stone) == 2 * load, 3_000);
        }
        Assert.False(town.World.Has<Wild>(stones));
    }

    [Fact]
    public void Nobody_can_pick_berries_in_spring()
    {
        var town = new SmallTown();
        var bush = town.Wild(WildType.BerryBush, 20, 20);
        var person = town.Person(20, 20);
        Assert.Equal(Refusal.NotReady, ActionRules.Check(town.World, person, Act.Work(Deed.Gather, bush)));
        Assert.Equal(Refusal.WrongPlace, OrderCheck.Errand(town.World, person, new(ErrandKind.Gather, bush.Id)));
    }

    [Fact]
    public void Free_hands_gather_the_straw_that_a_site_waits_for()
    {
        var town = new SmallTown();
        town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 10));
        for (var i = 0; i < 3; i++)
        {
            town.Wild(WildType.HighGrass, 36 + (2 * i), 36);
        }
        town.Person(20, 20);
        town.Person(21, 20);
        var camp = town.Site(BuildingType.GatherersCamp, 26, 26);
        town.Until(() => !town.World.Has<Site>(camp), 6_000);
    }

    // A town takes the ground of its tall grass. Then its next hut must not wait for years.
    [Fact]
    public void For_a_site_that_waited_a_day_free_hands_go_far()
    {
        var town = new SmallTown(128);
        town.Building(BuildingType.Store, 10, 10, 0, (Good.Wood, 10));
        for (var i = 0; i < 3; i++)
        {
            town.Wild(WildType.HighGrass, 100 + (2 * i), 26);
        }
        town.Person(20, 20);
        town.Person(21, 20);
        var camp = town.Site(BuildingType.GatherersCamp, 26, 26);
        town.Run(Calendar.TicksPerDay - 100);
        Assert.True(town.World.Has<Site>(camp));
        town.Until(() => !town.World.Has<Site>(camp), Calendar.TicksPerDay);
    }

    [Fact]
    public void The_people_of_a_camp_stop_when_the_store_has_enough_fresh_food()
    {
        var town = new SmallTown();
        var store = town.Building(BuildingType.Store, 10, 10);
        town.Building(BuildingType.GatherersCamp, 26, 26);
        for (var i = 0; i < 12; i++)
        {
            town.Wild(WildType.Greens, 24 + (2 * (i % 6)), 34 + (2 * (i / 6)));
        }
        for (var i = 0; i < 6; i++)
        {
            town.Person(20 + i, 20);
        }
        town.Run(5_500);
        Assert.InRange(town.Stored(store, Good.Greens), 10, ShelfRules.FreshFood);
        Assert.Equal(town.Stored(store, Good.Greens), town.Total(Good.Greens));
        Assert.Equal(new Shelf(Good.Greens, 0, ShelfRules.FreshFood, 80, false), ShelfRules.Of(town.World, store, Good.Greens));
    }

    [Fact]
    public void A_building_takes_the_ground_of_what_grew_there()
    {
        var town = new SmallTown();
        var (under, beside) = (town.Wild(WildType.HighGrass, 11, 11), town.Wild(WildType.HighGrass, 20, 20));
        town.Site(BuildingType.Hut, 10, 10);
        Assert.Equal([beside], town.World.All<Wild>().Select(item => item.Entity));
        _ = under;
    }
}
