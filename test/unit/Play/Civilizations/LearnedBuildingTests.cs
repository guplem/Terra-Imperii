using Terra.Play.Build;
using Terra.Play.History;
using Terra.Play.Keys;
using Terra.Play.Knowledge;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Living;
using Xunit;

namespace Terra.Play.Tests.Civilizations;

/// <summary>What the player of a city sees, when the city learned something from another people.</summary>
public sealed class LearnedBuildingTests
{
    private static readonly Texts English = Texts.Load("en");
    private static readonly Design Villa = new(BuildingType.BrickHouse, Civilization.Egypt);
    private readonly SmallTown _town = new();

    public LearnedBuildingTests() => _town.Run(1);

    private World World => _town.World;

    private void Teach(params Piece[] pieces) => KnowledgeRules.Change(World, 0, known => pieces.Aggregate(known, (all, piece) =>
        all.With(new(piece, Learning.Full, Way.Trade, 0, null, Holders.None))));

    private PieceCard Card(Piece piece) => KnowledgeWords.Page(World, English).Single(card => card.Piece == piece);

    [Fact]
    public void The_menu_gets_one_more_page_after_the_first_building_of_others()
    {
        Assert.Empty(BuildMenu.PageOf(World, 3).Entries);
        Assert.Equal("menu.page.help", BuildMenu.PagesHelp(World));
        Assert.Equal(0, BuildMenu.Next(World, 3));
        Teach(Piece.WalledGarden, Piece.Bricks);

        Assert.True(English.Has(BuildMenu.PagesHelp(World)) && BuildMenu.PagesHelp(World) != "menu.page.help");

        // The bricks are Roman, so they stay on the page of the city.
        Assert.Equal([Villa], BuildMenu.PageOf(World, 3).Entries.Select(entry => entry.Design));
        Assert.Equal(3, BuildMenu.Next(World, 3));
        Assert.Equal(KeyTime.FourthPage, KeyActions.Of(Villa)!.At);

        // One page has 11 places. With more buildings, the menu needs another page.
        Assert.Equal(PieceKinds.All.SelectMany(kind => kind.Opens).Where(design => design.People is not null), BuildMenu.Pages[3].Entries.Select(entry => entry.Design));
        Assert.DoesNotContain(BuildMenu.Pages[3].Entries, entry => entry.Key == BuildMenu.Keys[^1]);
    }

    [Fact]
    public void An_open_menu_sees_that_the_city_learned_or_forgot_a_building_of_others()
    {
        var before = BuildMenu.Learned(World);
        Teach(Piece.Bricks);
        Assert.Equal(before, BuildMenu.Learned(World));
        Teach(Piece.WalledGarden);
        var villa = BuildMenu.Learned(World);
        Assert.NotEqual(before, villa);
        Teach(Piece.GreatStoneTemples);
        Assert.NotEqual(villa, BuildMenu.Learned(World));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void The_text_of_a_better_home_is_true_in_a_city_of_each_people(string language)
    {
        // Each people has another word for its small home, and the text of a learned house comes from its own people.
        var texts = Texts.Load(language);
        string[] small = [.. PeopleKinds.Known.Select((_, people) => texts.In((Civilization)people)["building.Hut"]).Distinct()];
        Assert.All((Civilization[])[Civilization.Rome, Civilization.Egypt], people => Assert.All(small, word =>
            Assert.DoesNotContain($" {word}.", texts.In(people)["about.BrickHouse"], StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public void The_page_of_the_keys_leaves_out_what_the_own_people_never_learns_from_others()
    {
        KeyAction villa = KeyActions.Of(Villa)!, house = KeyActions.Of(new Design(BuildingType.BrickHouse, Civilization.Rome))!;
        Assert.True(KeyActions.IsFor(villa, Civilization.Rome) && KeyActions.IsFor(house, Civilization.Egypt));
        Assert.False(KeyActions.IsFor(villa, Civilization.Egypt) || KeyActions.IsFor(house, Civilization.Rome));
        Assert.All(KeyActions.All.Where(action => action.At != KeyTime.FourthPage), action => Assert.True(KeyActions.IsFor(action, Civilization.Rome)));
    }

    [Fact]
    public void The_plan_the_order_and_the_change_keep_the_Egyptian_way()
    {
        Teach(Piece.WalledGarden);
        var draft = Draft.At(World, Villa, SmallTown.At(30, 30), 0);
        Assert.True(draft.Fits);
        Assert.Equal((Civilization.Egypt, 7, 9), (draft.Building.Builders, draft.Building.Columns, draft.Building.Rows));
        Assert.Equal(draft.Building, Assert.Single(Waiting.Drafts(World, [draft.Order])).Building);
        Assert.Equal("egypt/villa", ModelNames.Of(draft.Building.Type, draft.Building.Builders));
        Assert.Equal(PeopleKinds.Of(Civilization.Egypt).Of(BuildingType.BrickHouse).Cost, BuildMenu.KindOf(World, Villa).Cost);
        var hut = _town.Building(BuildingType.Hut, 10, 10);
        Assert.Equal([new Replace(hut.Id, BuildingType.BrickHouse, Civilization.Egypt)], Replacing.Of(World, [hut.Id], Villa).Response.Orders);
    }

    [Fact]
    public void The_name_says_whose_building_it_is()
    {
        var villa = Culture.Plan(World, Villa, 30, 30, 0);
        Assert.Equal("Egyptian villa", BuildingWords.Name(World, English, villa));
        Assert.Equal("Brick house", BuildingWords.Name(World, English, Culture.Plan(World, BuildingType.BrickHouse, 30, 30, 0)));

        // In the middle of a sentence, only the name of a people keeps its capital letter.
        Assert.Equal("Egyptian villa", BuildingWords.NameInside(World, English, villa));
        Assert.Equal("villa egipcia", BuildingWords.NameInside(World, Texts.Load("es"), villa));
        Assert.Equal("brick house", BuildingWords.NameInside(World, English, villa with { Builders = Civilization.Rome }));

        // Nobody can learn a hut, so an old Egyptian house has only its own name.
        Assert.Equal("House", BuildingWords.Name(World, English, Culture.Plan(World, new(BuildingType.Hut, Civilization.Egypt), 30, 30, 0)));
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(BuildMenu.Pages[3].Entries, entry => Assert.True(texts.Has(BuildingWords.KeyOf(entry.Design)), BuildingWords.KeyOf(entry.Design)));
            Assert.All(BuildMenu.Pages[3].Entries, entry => Assert.Equal(
                texts[BuildingWords.KeyOf(entry.Design)], texts[$"{BuildingWords.KeyOf(entry.Design)}.inside"], ignoreCase: true));
        }
    }

    [Fact]
    public void A_group_and_the_history_name_the_villa_and_not_the_own_house()
    {
        var villa = Construction.Found(World, Culture.Plan(World, Villa, 30, 30, 0), true);
        var house = _town.Building(BuildingType.BrickHouse, 10, 10);
        Assert.NotEqual(Kind.Of(World, villa.Id), Kind.Of(World, house.Id));
        Assert.DoesNotContain(Command.BuildAnother, Commands.Shared(World, [villa.Id, house.Id]));
        _town.Run(2 * CityHistory.Interval);
        CityHistory.Built(World, 0, World.Get<Building>(villa));
        CityHistory.Built(World, 0, World.Get<Building>(house));
        _town.Run(3 * CityHistory.Interval);
        string[] marks = [.. LifeWords.Of(World, English, LifePage.People, LifeTime.Day).Marks.Select(mark => mark.Text)];
        Assert.Contains(marks, text => text.Contains("Egyptian villa", StringComparison.Ordinal));
        Assert.Contains(marks, text => text.Contains("Brick house", StringComparison.Ordinal));
    }

    [Fact]
    public void The_goal_of_a_site_names_the_villa()
    {
        Construction.Found(World, Culture.Plan(World, Villa, 30, 30, 0), false);
        var step = Enumerable.Range(0, Goals.Steps(World).Count).First(number => Goals.Steps(World)[number].Types.Contains(BuildingType.BrickHouse));
        Assert.StartsWith("Egyptian villa", Goals.Words(World, English, step));
    }

    [Fact]
    public void The_villa_of_others_does_not_open_the_own_house_for_a_full_family()
    {
        _town.Building(BuildingType.Hut, 20, 28);
        _town.Building(BuildingType.Store, 34, 28, 0, (Good.Bread, 80), (Good.Wood, 20));
        var couple = _town.Couple(24, 35);
        for (var i = 0; i < 3; i++)
        {
            _town.Child(26 + i, 36, 5 + i, couple);
        }
        _town.Until(() => World.All<Resident>().Count == 5, Calendar.TicksPerDay);
        const string learn = "No young couple has a free bed at home. A brick house has one more bed. First the city must learn: Fired bricks";
        Assert.Equal((learn, BuildingType.BrickHouse), Beds());

        // The villa of others does not open the own house, so the words do not change.
        Teach(Piece.WalledGarden);
        Assert.Equal((learn, BuildingType.BrickHouse), Beds());
        Teach(Piece.Bricks);
        Assert.Equal(("No young couple has a free bed at home. A brick house has one more bed", BuildingType.BrickHouse), Beds());

        (string, BuildingType?) Beds() => GrowthWords.Births(World, English).Single(line => line.Part == GrowthPart.Beds) is var line ? (line.Text, line.Help!.Build) : default;
    }

    [Fact]
    public void A_forgotten_piece_of_others_comes_back_only_by_trade()
    {
        string Say(Piece piece) => KnowledgeWords.Say(World, English, new(NoticeKind.Forgotten, Severity.Warning, new(0, 0), (int)piece, 1, 0, 1));
        Assert.Contains("learn it again", Say(Piece.Mortar));
        Assert.Contains("trade", Say(Piece.Shaduf));
    }

    [Fact]
    public void The_page_shows_the_price_of_the_own_people_and_a_piece_of_others_only_with_its_trade()
    {
        Assert.StartsWith("School: 10 lessons", Card(Piece.Writing).Ways[0]);
        Assert.DoesNotContain(KnowledgeWords.Page(World, English), card => card.Piece == Piece.WalledGarden);
        KnowledgeRules.Change(World, 0, known => known.With(new(Piece.WalledGarden, Learning.Full / 2, Way.Trade, -1, null, Holders.None)));
        var card = Card(Piece.WalledGarden);
        Assert.StartsWith("Trade: 3 days", Assert.Single(card.Ways));
        Assert.Equal(["The shaduf"], card.Needs);
        Assert.Equal("It opens: Egyptian villa", card.Gives);
        Assert.StartsWith("The city does not know this yet: The walled garden.", KnowledgeWords.Missing(World, English, Villa));

        var egypt = new SmallTown();
        Culture.Settle(egypt.World, Civilization.Egypt);
        egypt.Run(1);
        var pages = KnowledgeWords.Page(egypt.World, English.In(Civilization.Egypt));
        Assert.StartsWith("School: 6 lessons", pages.Single(item => item.Piece == Piece.Writing).Ways[0]);
        Assert.Equal("It opens: Villa", pages.Single(item => item.Piece == Piece.WalledGarden).Gives);
        Assert.DoesNotContain(pages, item => item.Piece == Piece.Bricks);
    }
}
