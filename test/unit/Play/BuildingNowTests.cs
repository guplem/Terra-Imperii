using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Tests;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests;

// The one line below the name of a building, and the goods of a home and a site.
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

    // The first logs come from a tree near, so the site of the woodcutters is never a dead end. Another site waits for them.
    [Fact]
    public void The_site_of_the_woodcutters_says_how_it_gets_its_first_logs()
    {
        var site = _town.Site(BuildingType.ChoppingPlace, 40, 40);
        var hut = _town.Site(BuildingType.Hut, 60, 40);
        Assert.Equal("No trees near", Seen(site).Words);
        _town.Tree(52, 44);
        _town.Run(60);
        Assert.Equal(("Add people to cut wood", Level.Low), (Seen(site).Words, Seen(site).Level));
        Hire(site);
        Hire(hut);
        Assert.Equal(("Its people cut a tree", Level.Good), (Seen(site).Words, Seen(site).Level));
        Assert.Equal("Needs wood and straw", Seen(hut).Words);

        BuildingNow Seen(Entity place)
        {
            _ = Now(place);
            WayOut.Wait(_town.World);
            return Now(place);
        }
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
        Assert.Equal("", Now(_town.Building(BuildingType.Shrine, 20, 20)).Words);
    }

    [Fact]
    public void A_store_says_when_nothing_waits_for_it_and_when_all_goals_are_met()
    {
        var store = _town.Building(BuildingType.Store, 20, 20);
        _town.Run(20);
        Assert.Equal(("Nothing to bring now", Level.Good), (Now(store).Words, Now(store).Level));
        var quarry = _town.Building(BuildingType.Quarry, 40, 20, 0, (Good.Stone, 5));
        _town.Run(100);
        Assert.Equal("", Now(store).Words);
        Assert.Equal("Goods wait outside. Soon people come to bring them", BuildingWords.State(_town.World, English, store.Id));

        // A goal of zero is met too, and a full shelf is a problem only when more of the good waits.
        _town.World.Set(store, Shelves.None.With(Good.Stone, 0, 0));
        _town.Run(100);
        Assert.Equal("Nothing to bring now", Now(store).Words);
        _town.World.Remove<Shelves>(store);
        _town.World.Set(store, new Stock(Amounts.Of((Good.Stone, 80))));
        _town.Run(100);
        Assert.Equal(("One shelf is full", Level.Low), (Now(store).Words, Now(store).Level));
        _town.World.Set(quarry, new Stock(Amounts.Empty));
        _town.Run(100);
        Assert.Equal("Nothing to bring now", Now(store).Words);

        // The player wants stone and nothing else, and the shelf has it.
        _town.World.Set(store, GoodKinds.All.Where(good => good != Good.Stone).Aggregate(Shelves.None, (all, good) => all.With(good, 0, 0)));
        _town.Run(100);
        Assert.Equal(("Everything in its place", Level.Good), (Now(store).Words, Now(store).Level));
    }

    // The words of the person: one look says what stops the work.
    [Fact]
    public void A_site_says_what_stops_its_work()
    {
        var site = _town.Site(BuildingType.Hut, 60, 60);
        string[] Words() => [Now(site).Words, BuildingNow.Of(_town.World, Texts.Load("es"), site.Id).Words];
        void Holds(int wood, int straw) => _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, wood), (Good.Straw, straw))));
        Assert.Equal(["Needs materials and workers", "Necesita material y mano de obra"], Words());
        Assert.Equal(Level.Low, Now(site).Level);

        // With somebody there, only a good that the city lacks stops the work.
        Holds(0, 6);
        var builder = _town.Person(10, 10);
        _town.World.Set(builder, new Job(site.Id, false));
        _town.World.Set(site, new WorkDone(Construction.Allowed(_town.World, site)));
        Assert.Equal(["Needs wood", "Necesita madera"], Words());
        Holds(0, 0);
        Assert.Equal(["Needs wood and straw", "Necesita madera y paja"], Words());

        Holds(0, 6);
        var store = _town.Building(BuildingType.Store, 10, 20, 0, (Good.Wood, 20));
        Assert.Equal(["Its people bring wood", "Su gente trae madera"], Words());
        Assert.Equal(Level.Good, Now(site).Level);
        _town.World.Remove<Job>(builder);
        Assert.Equal(["Needs workers", "Necesita mano de obra"], Words());
        _town.World.Destroy(store);
        Holds(6, 6);
        Assert.Equal(["Needs workers", "Necesita mano de obra"], Words());
        _town.World.Set(builder, new Job(site.Id, false));
        Assert.Equal(["", ""], Words());
        Assert.Equal("Nobody can walk there", BuildingNow.Of(_town.World, English, site.Id, true).Words);
    }

    // At night all builders sleep and come back. Then a warning would be no help.
    [Fact]
    public void A_site_with_its_goods_is_quiet_at_night()
    {
        var site = _town.Site(BuildingType.Hut, 60, 60);
        _town.World.Set(site, new Stock(Amounts.Of((Good.Wood, 6), (Good.Straw, 6))));
        _town.Run(Clock.NightStart + 1);
        Assert.Equal(("", ""), (Now(site).Words, BuildingNow.Rest(_town.World, English, site.Id)));
    }

    [Fact]
    public void A_demolition_says_that_it_needs_workers_and_what_comes_next()
    {
        var hut = _town.Building(BuildingType.Hut, 60, 60);
        _town.World.Set(hut, new Demolition(0, null));
        Assert.Equal(("Needs workers", Level.Low), (Now(hut).Words, Now(hut).Level));
        _town.World.Set(_town.Person(10, 10), new Job(hut.Id, false));
        Assert.Equal("", Now(hut).Words);
        _town.World.Set(hut, new Demolition(0, new(BuildingType.BrickHouse, 60, 60, 0)));
        Assert.Equal("Next here: Brick house", Now(hut).Words);
    }

    [Fact]
    public void The_name_says_that_a_building_is_not_ready()
    {
        string After(Entity place, string language = "en") => BuildingWords.Unready(_town.World, Texts.Load(language), place);
        var (site, hut) = (_town.Site(BuildingType.Hut, 60, 60), _town.Building(BuildingType.Hut, 20, 20));
        Assert.Equal(("(being built)", "(en construcción)", ""), (After(site), After(site, "es"), After(hut)));
        _town.World.Set(hut, new Demolition(0, null));
        Assert.Equal(("(being taken down)", "(en demolición)"), (After(hut), After(hut, "es")));
    }

    [Fact]
    public void A_site_shows_its_work_in_percent_and_its_goods_as_numbers()
    {
        _town.Building(BuildingType.Store, 20, 20, 0, (Good.Straw, 80));
        var site = _town.Site(BuildingType.Hut, 60, 60);
        _town.World.Set(site, new Stock(Amounts.Of((Good.Straw, 6))));
        _town.World.Set(site, new WorkDone(Construction.Allowed(_town.World, site)));
        Assert.Equal(("50 %", false), (GoodCounts.Work(_town.World, site).Text, GoodCounts.Work(_town.World, site).IsShort));
        var goods = GoodCounts.Site(_town.World, English, site);
        Assert.Equal(["Wood 0 of 6", "Straw 6 of 6"], goods.Select(good => $"{good.Name} {good.Number}"));

        // The city has no wood at all, so its number is a warning. All of the straw is here.
        Assert.Equal([(true, false), (false, true)], goods.Select(good => (good.IsShort, good.IsWhole)));
    }

    [Fact]
    public void A_demolition_shows_what_comes_back()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Grain, 7));
        _town.World.Set(store, new Demolition(0, null));
        var back = GoodCounts.Back(_town.World, English, store);
        var kind = _town.World.Get<Building>(store).Kind;
        Assert.Contains(back, good => good is { Good: Good.Grain, Number: "7" });
        Assert.Contains(back, good => good.Good == Good.Wood && good.Number == $"{kind.Rest(Good.Wood)}");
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
        Assert.Equal("6", GoodCounts.Home(_town.World, English, hut).Single(good => good.Good == Good.Wood).Number);
        _town.World.Set(hut, new Household(2, false, 0, false, false));
        Assert.Matches("^4 of [0-9]+$", GoodCounts.Home(_town.World, English, hut).Single(good => good.Good == Good.Bread).Number);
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

            // `brief.life.idle` counts people and names no good.
            // The words of the person. A site has no link behind them, and a picture shows that they fit.
            if (key is "brief.site-both" or "brief.life.idle")
            {
                continue;
            }
            Assert.True(text.Split(' ').Length <= MostWords && text.Length <= MostLetters, $"{language}: \"{text}\" is long");
        }
    }

    // A neighbor sends carriers for a trade, so the English word stays there.
    [Theory]
    [InlineData("en", "helper")]
    [InlineData("es", "ayudante")]
    [InlineData("es", "transportista")]
    public void No_text_speaks_of_helpers(string language, string word)
    {
        var texts = Texts.Load(language);
        Assert.DoesNotContain(texts.Keys, key => texts[key].Contains(word, StringComparison.OrdinalIgnoreCase));
    }
}
