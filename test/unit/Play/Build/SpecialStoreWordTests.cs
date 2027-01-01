using Terra.Play.Build;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests.Build;

// Before the click, the player knows what a special store keeps. When the general stores are too small, somebody says so.
public sealed class SpecialStoreWordTests
{
    private const int Autumn = 2 * Calendar.TicksPerSeason;

    private static readonly Texts English = Texts.Load("en");
    private static readonly Texts Spanish = Texts.Load("es");
    private readonly SmallTown _town = new();

    private World World => _town.World;

    private string Row(BuildingType type, CardPart part, Texts texts) =>
        string.Join(" | ", BuildingCards.Of(World, texts, new(type)).Rows.Single(row => row.Part == part).Items.Select(item => item.Text));

    [Theory]
    [InlineData(BuildingType.Granary, "room: 200 of each dry food", "sitio: 200 de cada comida seca")]
    [InlineData(BuildingType.Yard, "room: 150 of each building good", "sitio: 150 de cada material de obra")]
    [InlineData(BuildingType.Armory, "room: 40 of each tool and weapon", "sitio: 40 de cada herramienta y arma")]
    public void The_card_says_what_it_keeps_and_how_much(BuildingType type, string english, string spanish) =>
        Assert.Equal((english, spanish), (Row(type, CardPart.Gives, English), Row(type, CardPart.Gives, Spanish)));

    // The other store is the general one that the player can build at the same time.
    [Theory]
    [InlineData(BuildingType.Granary, "room for 120 more of each dry food than the store", "sitio para 120 más de cada comida seca que el almacén")]
    [InlineData(BuildingType.Yard, "room for at least 70 more of each building good than the shelter", "sitio para al menos 70 más de cada material que el cobertizo")]
    [InlineData(BuildingType.Armory, "room for 24 more of each tool than the store", "sitio para 24 más de cada herramienta que el almacén")]
    public void The_card_compares_it_with_the_general_store_of_its_stage(BuildingType type, string english, string spanish) =>
        Assert.Equal((english, spanish), (Row(type, CardPart.Better, English), Row(type, CardPart.Better, Spanish)));

    [Fact]
    public void Its_sign_is_a_good_and_not_the_sign_of_the_general_store() =>
        Assert.Equal((Good.Wood, Good.Grain, Good.Shield), (MenuSigns.Of(World, BuildingType.Yard).Good, MenuSigns.Of(World, BuildingType.Granary).Good, MenuSigns.Of(World, BuildingType.Armory).Good));

    [Fact]
    public void Its_panel_has_a_row_only_for_what_it_keeps()
    {
        var yard = _town.Building(BuildingType.Yard, 20, 20);
        Assert.Equal([Good.Wood, Good.Stone, Good.Straw, Good.Clay, Good.Block, Good.Bricks, Good.Ore, Good.Charcoal, Good.Metal], ShelfRows.Of(World, English, [], yard).Select(row => row.Good).Order());
    }

    private Entity CarelessTown(int homes, int logs, int day = Autumn)
    {
        _town.Run(1);
        var store = _town.Building(BuildingType.Shelter, 2, 2, 0, (Good.Wood, logs));
        _town.WaitUntil(day);
        for (var i = 0; i < homes; i++)
        {
            World.Set(_town.Building(BuildingType.Hut, 14 + (i % 6 * 6), 2 + (i / 6 * 8)), new Household(4, true, 0, false, false));
        }
        return store;
    }

    private Notice? Advice(string key) => CityWords.AllNotices(World, English).SingleOrDefault(notice => notice.Key == key);

    [Fact]
    public void In_autumn_a_town_with_too_little_room_for_wood_hears_of_the_yard()
    {
        var store = CarelessTown(12, 60);
        var advice = Advice("notice.wood-room")!;
        Assert.Equal((BuildingType.Yard, store.Id, true), (advice.Build, advice.Target, advice.IsRemark));
        Assert.Equal("The winter fires and the next buildings need 220 logs in the stores, and there is room for 80. Build a builders' yard", advice.Text);

        // Somebody builds it, so nobody has to say it again. The ready yard has room enough.
        _town.Site(BuildingType.Yard, 2, 30);
        Assert.Null(Advice("notice.wood-room"));
    }

    [Theory]
    [InlineData(2, 60, Autumn)]
    [InlineData(12, 10, Autumn)]
    [InlineData(12, 60, Autumn - Calendar.TicksPerSeason)]
    [InlineData(12, 60, Autumn + Calendar.TicksPerSeason)]
    public void There_is_no_advice_when_the_room_is_enough_the_stores_are_empty_or_it_is_not_autumn(int homes, int logs, int day)
    {
        CarelessTown(homes, logs, day);
        Assert.Null(Advice("notice.wood-room"));
    }

    [Fact]
    public void A_ready_yard_ends_the_advice()
    {
        CarelessTown(12, 60);
        _town.Building(BuildingType.Yard, 2, 30);
        Assert.Null(Advice("notice.wood-room"));
    }

    // The number of the card is the one of the panel, also for the clay, and no store gets the praise of another one.
    [Theory]
    [InlineData(BuildingType.Yard, 150)]
    [InlineData(BuildingType.Armory, 40)]
    public void The_room_of_the_card_is_the_room_of_the_panel(BuildingType type, int room)
    {
        var store = _town.Building(type, 20, 20);
        Assert.All(ShelfRows.Of(World, English, [], store), row => Assert.Equal((row.Good, room), (row.Good, Storage.Limit(World, store, row.Good))));
    }

    [Fact]
    public void The_granary_has_its_large_room_for_the_dry_food_only()
    {
        var granary = _town.Building(BuildingType.Granary, 20, 20);
        Assert.Equal((200, 200, ShelfRules.MostFlour, ShelfRules.MostPots), (Storage.Limit(World, granary, Good.Grain), Storage.Limit(World, granary, Good.Bread), Storage.Limit(World, granary, Good.Flour), Storage.Limit(World, granary, Good.Pot)));
        Assert.Equal("Keeps much food, and some flour and pots.", English["about.Granary"]);
    }

    [Theory]
    [InlineData(Good.Grain, BuildingType.Granary)]
    [InlineData(Good.Clay, BuildingType.Yard)]
    [InlineData(Good.Flour, BuildingType.Shelter)]
    [InlineData(Good.Pot, BuildingType.Shelter)]
    public void The_advice_is_the_store_that_truly_has_more_room(Good good, BuildingType type)
    {
        StageRules.Open(World, 1);
        KnowledgeRules.Teach(World, [Piece.Carpentry]);
        Assert.Equal(type, StoreChoice.For(World, good));
    }

    // The pit is full although the shelf is free, so somebody has to carry.
    [Fact]
    public void A_full_place_needs_people_and_not_a_store_as_long_as_a_store_has_room()
    {
        var pit = _town.Building(BuildingType.ClayPit, 20, 20, 0, (Good.Clay, 10));
        World.Set(World.Create(), new Terra.Sim.Notices.Notice(Terra.Sim.Notices.NoticeKind.GoodsWait, Terra.Sim.Notices.Severity.Info, SmallTown.At(20, 20), pit.Id, 1, World.Now, 0));
        var store = _town.Building(BuildingType.Shelter, 40, 20);
        Assert.Equal((null, true), (Advice("notice.GoodsWait")!.Build, Advice("notice.GoodsWait")!.Text.EndsWith(English["notice.help.carry"], StringComparison.Ordinal)));
        World.Set(store, new Stock(Amounts.Of((Good.Clay, 40))));
        Assert.Equal(BuildingType.Yard, Advice("notice.GoodsWait")!.Build);
    }

    // Before, a store with no shelf for a good was full of it.
    [Fact]
    public void A_store_is_full_only_of_what_it_keeps_and_the_answer_is_the_best_open_store()
    {
        _town.Building(BuildingType.Yard, 2, 2);
        Assert.Null(Advice("notice.store-full"));
        _town.Building(BuildingType.Store, 20, 2, 0, (Good.Clothes, 80), (Good.Grain, 80));
        _town.Building(BuildingType.Farm, 40, 2);
        StageRules.Open(World, 1);
        KnowledgeRules.Teach(World, [Piece.Carpentry]);
        Assert.Contains("Build a granary", Advice("notice.store-full")!.Text, StringComparison.Ordinal);
    }
}
