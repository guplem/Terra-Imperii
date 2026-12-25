using Terra.Play.Diplomacy;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Cities;
using Terra.Sim.Transport;
using Terra.Sim.Work;
using Xunit;

namespace Terra.Play.Tests.Goods;

// The player reads goods from pictures with numbers. A test reads them as short words: a "!" is the warning sign.
public sealed class GoodLineTests
{
    private static readonly Texts English = Texts.Load("en");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private static string Read(GoodLine? line)
    {
        static string All(IEnumerable<GoodSign> signs) => string.Join(", ", signs.Select(sign => $"{(sign.IsMissing ? "!" : "")}{sign.Good} {sign.Number}".TrimEnd()));
        return line is null ? "" : $"{line.Title}: {All(line.Signs)}{(line.Into.Count > 0 ? $" > {All(line.Into)}" : line.MakesWords ? " >" : "")}{(line.Words.Length > 0 ? $" | {line.Words}" : "")}";
    }

    private string[] Inside(Entity building) => [.. GoodLines.Inside(World, English, building).Select(Read)];

    private static BuildingKind Kind(BuildingType type) => BuildingKinds.Of(type, Civilization.Rome);

    [Fact]
    public void A_price_shows_what_the_city_has_of_a_good_that_it_lacks()
    {
        var cost = Amounts.Of((Good.Wood, 12), (Good.Stone, 8));
        Assert.Equal("Costs: Wood 12, Stone 8", Read(GoodLines.Costs(English, cost, Amounts.Empty)));
        var line = GoodLines.Costs(English, cost, Amounts.Of((Good.Stone, 6)));
        Assert.Equal("Costs: Wood 12, !Stone 2 of 8", Read(line));
        Assert.Equal("Costs 12 logs and 8 stones. The city lacks 6 stones now. The site will wait.", line.Name);
        Assert.Equal("Cuesta: Wood 12, !Stone 2 de 8", Read(GoodLines.Costs(Texts.Load("es"), cost, Amounts.Of((Good.Stone, 6)))));
        Assert.Equal("Costs:  | only work", Read(GoodLines.Costs(English, Amounts.Empty, Amounts.Empty)));
    }

    [Theory]
    [InlineData(BuildingType.Bakery, "Makes: Flour 1, Water 1 > Bread 6")]
    [InlineData(BuildingType.Quarry, "Makes: Stone 1")]
    [InlineData(BuildingType.Farm, "Makes: Grain")]
    [InlineData(BuildingType.School, "Makes: Wood 1, Bread 3 > | 1 lesson")]
    [InlineData(BuildingType.Hut, "")]
    public void A_recipe_shows_what_goes_in_and_what_comes_out(BuildingType type, string signs) =>
        Assert.Equal(signs, Read(GoodLines.Recipe(World, English, Kind(type))));

    [Fact]
    public void A_workshop_shows_what_it_needs_makes_and_keeps_with_each_limit()
    {
        var bakery = _town.Building(BuildingType.Bakery, 20, 20, 0, (Good.Flour, 3), (Good.Bread, 12));
        Assert.Equal(["Needs: Flour 3 of 4, !Water 0 of 4", "Makes: Bread 12 of 36"], Inside(bakery));
        Assert.Equal("Needs: flour 3 of 4, water 0 of 4", GoodLines.Inside(World, English, bakery)[0].Name);
        var quarry = _town.Building(BuildingType.Quarry, 40, 20, 0, (Good.Tool, 1), (Good.Wood, 2));
        Assert.Equal(["Makes: Stone 0 of 12", "Keeps: Wood 2, Tool 1 of 3"], Inside(quarry));
        Assert.Equal(["Makes: Grain 0 of 40", "Keeps: Tool 0 of 3"], Inside(_town.Farm(10, 40, 16)));
        Assert.Equal(["Needs: !Wood 0 of 4, !Bread 0 of 12", "Makes:  | lessons"], Inside(_town.Building(BuildingType.School, 40, 40)));
    }

    [Fact]
    public void A_store_shows_only_what_lies_there_and_says_when_it_is_empty()
    {
        var store = _town.Building(BuildingType.Store, 20, 20, 0, (Good.Wood, 12), (Good.Flour, 3), (Good.Bread, 80), (Good.Grain, 5), (Good.Tool, 2));

        // The groups have the order of the bar at the top.
        Assert.Equal(["Inside: Grain 5 of 80, Bread 80 of 80", ": Wood 12 of 80, Flour 3 of 80", ": Tool 2 of 80"], Inside(store));
        World.Set(store, Stock.Empty);
        Assert.Equal(["Inside:  | nothing yet"], Inside(store));
        Assert.Empty(Inside(_town.Building(BuildingType.Temple, 40, 20)));
    }

    [Fact]
    public void A_sheepfold_shows_the_wool_of_the_next_spring()
    {
        var fold = _town.Building(BuildingType.Sheepfold, 20, 20);
        World.Set(fold, new Flock(10, SmallTown.At(20, 20), Flocks.FullFleece, 0, 0, 0));
        Assert.Equal(["Makes: Wool 0 of 40", $"In spring: Wool {Flocks.Wool(World.Get<Flock>(fold))}"], Inside(fold));
    }

    // Nothing comes to a building that people take down.
    [Fact]
    public void A_building_that_goes_away_shows_only_what_is_left()
    {
        var bakery = _town.Building(BuildingType.Bakery, 20, 20, 0, (Good.Flour, 2));
        World.Set(bakery, new Demolition(0, null));
        Assert.Equal(["Inside: Flour 2"], Inside(bakery));
        World.Set(bakery, Stock.Empty);
        Assert.Empty(Inside(bakery));
    }

    [Fact]
    public void The_cost_of_a_bridge_says_for_which_length_it_is()
    {
        var line = GoodLines.Costs(English, Kind(BuildingType.Footbridge), 1, Amounts.Of((Good.Wood, 2)));
        Assert.Equal(("Costs: !Wood 0 of 2 | for each 2 m", "Costs 2 logs for each 2 m. The city lacks 2 logs now. The site will wait. Work: from 1 hour for two people"), (Read(line), line.Name));
    }

    // The city has 20 stones, so "the city lacks 8" would be false.
    [Fact]
    public void A_site_behind_older_sites_does_not_say_that_the_city_lacks_goods()
    {
        _town.Building(BuildingType.Store, 40, 20, 0, (Good.Wood, 20), (Good.Stone, 20));
        _town.Site(BuildingType.Temple, 60, 20);
        var site = _town.Site(BuildingType.Bakery, 20, 20);
        Assert.Equal(["At the site: Wood 0 of 6, Stone 0 of 8", "Still missing: !Stone 8"], Inside(site));
        Assert.Equal("The site waits for 8 stones. Other sites come first.", GoodLines.Inside(World, English, site)[1].Signs[0].More);
    }

    [Fact]
    public void A_site_shows_what_lies_there_and_what_the_city_lacks()
    {
        var store = _town.Building(BuildingType.Store, 40, 20, 0, (Good.Wood, 20));
        var site = _town.Site(BuildingType.Bakery, 20, 20);
        World.Set(site, new Stock(Amounts.Of((Good.Wood, 2), (Good.Stone, 5))));
        Assert.Equal(["At the site: Wood 2 of 6, Stone 5 of 8", "The city lacks: !Stone 3"], Inside(site));
        string[] Tips() => [.. GoodLines.Inside(World, English, site)[0].Signs.Select(sign => sign.More)];
        Assert.Equal(["The city has the rest. Somebody brings it soon.", "The city lacks 3 stones."], Tips());
        World.Set(site, Stock.Empty);
        Assert.Equal("The site waits for goods", BuildingWords.StateBesideGoods(World, English, site.Id));
        World.Set(store, new Stock(Amounts.Of((Good.Wood, 20), (Good.Stone, 8))));
        Assert.Single(Inside(site));
        var carrier = _town.Person(30, 30);
        World.Set(carrier, new Errand(ErrandKind.Haul, site.Id, store.Id, Good.Stone, 2));
        Assert.Equal("On the way: 2 stones.", Tips()[1]);
        World.Destroy(carrier);
        World.Set(site, new Stock(Amounts.Of((Good.Wood, 6))));
        Assert.Equal("All of it is here.", Tips()[0]);
        World.Set(site, Stock.Empty);
        Assert.Equal("The city has all of it. Somebody brings it soon", BuildingWords.StateBesideGoods(World, English, site.Id));
    }

    // Six goods are more than any building costs today.
    [Fact]
    public void A_long_price_keeps_each_good()
    {
        Good[] goods = [Good.Wood, Good.Stone, Good.Grain, Good.Tool, Good.Wool, Good.Clothes];
        var line = GoodLines.Costs(English, Amounts.Of([.. goods.Select(good => (good, 40))]), Amounts.Of((Good.Tool, 40)));
        Assert.Equal(goods, line.Signs.Select(sign => sign.Good));
        Assert.Equal("0 of 40", line.Signs[3].Number);
    }

    [Fact]
    public void A_home_shows_its_food_and_its_wood_with_the_limit_of_the_season()
    {
        var hut = _town.Building(BuildingType.Hut, 20, 20, 0, (Good.Wood, 2), (Good.Bread, 3));
        Assert.Equal((": Bread 3", ": Wood 2 | Nobody needs a fire here"), (Read(GoodLines.Home(World, English, hut).Food), Read(GoodLines.Home(World, English, hut).Wood)));
        World.Set(hut, new Terra.Sim.Homes.Household(2, false, 0, false, false));
        Assert.Matches("^: Bread 3 of [0-9]+", Read(GoodLines.Home(World, English, hut).Food));
        World.Set(hut, Stock.Empty);
        Assert.StartsWith(": Wood 0", Read(GoodLines.Home(World, English, hut).Wood), StringComparison.Ordinal);
        Assert.EndsWith("The pantry is empty", Read(GoodLines.Home(World, English, hut).Food), StringComparison.Ordinal);
    }

    [Fact]
    public void A_cart_shows_its_load_and_its_room()
    {
        var cart = World.Create();
        World.Set(cart, new Carrier(CarrierType.HandCart, 0, 0, Good.Wood, 3, SmallTown.At(5, 5)));
        Assert.Equal($": Wood 3 of {CarrierKinds.Of(CarrierType.HandCart).Capacity(Good.Wood)}", Read(GoodLines.Cart(World, English, cart)));
        World.Set(cart, new Carrier(CarrierType.HandCart, 0, 0, Good.None, 0, SmallTown.At(5, 5)));
        Assert.Equal(":  | Empty", Read(GoodLines.Cart(World, English, cart)));
        Assert.Equal("Empty", GoodLines.Cart(World, English, cart).Name);
    }

    [Fact]
    public void A_trade_shows_both_sides()
    {
        Assert.Equal(
            ["Each carrier brings: Bread 3", "Each carrier takes: Wood 1"],
            GoodLines.Trade(English, new(Good.Bread, 3), new(Good.Wood, 1)).Select(Read));
        Assert.Equal(["Each carrier brings: Bread 3"], GoodLines.Trade(English, new(Good.Bread, 3), Load.None).Select(Read));
    }
}
