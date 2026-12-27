using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// The one line below the name of a building, and the meters of a home and a site.
public sealed class BuildingNowTests
{
    private const int MostWords = 5;

    // The line has room for the link to a place behind it.
    private const int MostLetters = 26;

    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new(128);

    private BuildingNow Now(Entity building) => BuildingNow.Of(_town.World, English, building.Id);

    private void Hire(Entity place) => _town.World.Set(_town.Person(10, 10), new Job(place.Id, true));

    [Fact]
    public void A_bakery_with_no_flour_leads_to_the_nearest_mill()
    {
        var bakery = _town.Building(BuildingType.Bakery, 20, 20, 0, (Good.Water, 4));
        Hire(bakery);
        Assert.Equal(("Waits for flour", Level.Low, 0), (Now(bakery).Words, Now(bakery).Level, Now(bakery).Helper));
        _town.Building(BuildingType.Mill, 90, 90);
        var mill = _town.Building(BuildingType.Mill, 40, 20);
        Assert.Equal(mill.Id, Now(bakery).Helper);

        // The arrow repeats no words, but it has the longer sentence.
        Assert.Equal("", BuildingNow.Rest(_town.World, English, bakery.Id));
        _town.World.Set(bakery, new Stock(Amounts.Empty));
        Assert.Equal(("Waits for flour", "Waits for flour and water"), (Now(bakery).Words, BuildingNow.Rest(_town.World, English, bakery.Id)));
        _town.World.Set(bakery, new Stock(Amounts.Of((Good.Water, 4), (Good.Flour, 4))));
        var camp = _town.Building(BuildingType.WoodCamp, 60, 20);
        Assert.Equal(("No wood for the fire", Level.Low, camp.Id), (Now(bakery).Words, Now(bakery).Level, Now(bakery).Helper));
        _town.World.Set(bakery, new Stock(Amounts.Of((Good.Water, 4), (Good.Flour, 4), (Good.Wood, 1))));
        Assert.Equal(("", Level.Good, 0), (Now(bakery).Words, Now(bakery).Level, Now(bakery).Helper));
    }

    [Fact]
    public void A_full_stack_leads_to_the_store()
    {
        var camp = _town.Building(BuildingType.WoodCamp, 40, 40);
        _town.Tree(42, 49);
        Hire(camp);
        _town.World.Set(camp, new Stock(Amounts.Of((Good.Wood, Storage.Capacity(_town.World, camp, Good.Wood)))));
        var store = _town.Building(BuildingType.Store, 20, 20);
        Assert.Equal(("Full of wood", Level.Low, store.Id), (Now(camp).Words, Now(camp).Level, Now(camp).Helper));
    }

    [Fact]
    public void A_place_where_all_goes_well_says_nothing()
    {
        Assert.Equal("", Now(_town.Building(BuildingType.Store, 20, 20)).Words);
        var market = _town.Building(BuildingType.Market, 40, 20);
        Assert.Equal(("", "People meet here"), (Now(market).Words, BuildingNow.Rest(_town.World, English, market.Id)));
    }

    [Fact]
    public void A_site_shows_what_the_city_lacks_as_signs()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 80), (Good.Stone, 11));
        var site = _town.Site(BuildingType.Temple, 60, 60);
        var now = Now(site);
        var stone = _town.World.Get<Building>(site).Kind.Cost[Good.Stone];
        Assert.Equal(("The city lacks", Level.Low, $"{stone - 11}"), (now.Words, now.Level, now.Lacks.Single().Number));
        var meters = GoodMeters.Site(_town.World, English, site);
        Assert.Equal([(Good.Wood, false), (Good.Stone, true)], meters.Select(meter => (meter.Good, meter.Meter.IsShort)));
        Assert.Equal($"0/{stone}", meters.Single(meter => meter.Good == Good.Stone).Meter.Text);
        Assert.Equal("no way", GoodMeters.SiteWork(_town.World, English, site, null).Text);
    }

    // The city has 20 stones, so "the city lacks 8" would be false.
    [Fact]
    public void A_site_behind_older_ones_does_not_say_that_the_city_lacks_goods()
    {
        _town.Building(BuildingType.Store, 40, 20, 0, (Good.Wood, 20), (Good.Stone, 20));
        _town.Site(BuildingType.Temple, 60, 20);
        var now = Now(_town.Site(BuildingType.Bakery, 20, 20));
        Assert.Equal(("Still missing", Good.Stone, "8"), (now.Words, now.Lacks.Single().Good, now.Lacks.Single().Number));
    }

    [Fact]
    public void A_home_with_no_food_is_in_danger_and_an_empty_one_waits()
    {
        var hut = _town.Building(BuildingType.Hut, 20, 20);
        Assert.Equal(("Waits for a family", Level.Good), (Now(hut).Words, Now(hut).Level));
        var person = _town.Person(10, 10);
        _town.World.Set(person, new Resident(hut.Id));
        Assert.Equal(("No food", Level.Bad), (Now(hut).Words, Now(hut).Level));
        _town.World.Set(hut, new Stock(Amounts.Of((Good.Bread, 4), (Good.Wood, 6))));
        Assert.Equal("", Now(hut).Words);

        // Nobody brings wood in spring, so "6 of 0" would be nonsense.
        Assert.Equal("6", GoodMeters.Home(_town.World, English, hut).Single(meter => meter.Good == Good.Wood).Meter.Text);
        _town.World.Set(hut, new Household(2, false, 0, false, false));
        Assert.Matches("^4/[0-9]+$", GoodMeters.Home(_town.World, English, hut).Single(meter => meter.Good == Good.Bread).Meter.Text);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void The_line_is_short_in_each_language(string language)
    {
        var texts = Texts.Load(language);
        var longest = GoodKinds.All.Select(good => texts[$"good.{good}"]).Where(name => !name.Contains(' ', StringComparison.Ordinal)).MaxBy(name => name.Length)!;
        foreach (var key in texts.Keys.Where(key => key.StartsWith("brief.", StringComparison.Ordinal) || key.EndsWith(".brief", StringComparison.Ordinal)))
        {
            var text = texts[key, longest];
            Assert.True(text.Split(' ').Length <= MostWords && text.Length <= MostLetters, $"{language}: \"{text}\" is long");
        }
    }

    [Theory]
    [InlineData(100, "1 hour")]
    [InlineData(CostEstimatesDay * 9, "4.5 days")]
    [InlineData(CostEstimatesDay * 4, "2 days")]
    [InlineData(CostEstimatesDay * 40, "20 days")]
    public void The_time_beside_the_hammer_is_a_number(int ticks, string text) => Assert.Equal(text, WorkWords.Brief(English, ticks));

    private const int CostEstimatesDay = Terra.Sim.Costs.CostEstimates.WorkDay;
}
