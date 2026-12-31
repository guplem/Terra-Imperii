using Terra.Play.Achievements;
using Terra.Play.Build;
using Terra.Play.History;
using Terra.Play.Selections;
using Terra.Play.Tutorial;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Tests;
using Terra.Sim.Tests.Civilizations;
using Xunit;

namespace Terra.Play.Tests.Civilizations;

// What the player of a people reads, when that people lacks some buildings.
public sealed class PeopleMenuTests
{
    private readonly SmallTown _town = new();

    public PeopleMenuTests() => MaizePeople.Settle(_town);

    private World World => _town.World;

    // The menu shows these in a pale color, with one line about the red ground.
    [Fact]
    public void An_oven_waits_for_the_first_clay_and_never_for_stone()
    {
        var town = new SmallTown();
        town.Deposit(1, 100, Good.Clay);
        var store = town.Building(BuildingType.Store, 10, 10);
        Good? Lacks(BuildingType type) => BuildMenu.LacksMaterial(town.World, new(type));
        Assert.Equal((Good.Clay, Good.Clay, null, null), (Lacks(BuildingType.Oven), Lacks(BuildingType.Potter), Lacks(BuildingType.ClayPit), Lacks(BuildingType.DugWell)));

        // A trade can bring it too.
        town.World.Set(store, new Stock(Amounts.Of((Good.Clay, 1))));
        Assert.Null(Lacks(BuildingType.Oven));
        town.World.Set(store, Stock.Empty);
        town.Building(BuildingType.ClayPit, 30, 30);
        Assert.Null(Lacks(BuildingType.Oven));
    }

    // A people can learn the house of another one, and make none of its bricks. A kiln is no answer for it.
    [Fact]
    public void A_material_that_the_people_never_make_has_true_words()
    {
        var design = new Design(BuildingType.BrickHouse, Civilization.Rome);
        var egypt = NewGame.Create(GameChoices.Land(12) with { People = Civilization.Egypt }, []);
        Assert.Equal("Needs bricks and tiles: only a neighbor can sell them", BuildMenu.LackWords(egypt, Texts.Load("en"), design));
        Assert.Equal("Needs bricks: build a kiln", BuildMenu.LackWords(new SmallTown().World, Texts.Load("en"), BuildingType.BrickHouse));
    }

    // The save is older than the clay, and its land stays as it is. So the menu never sends the player to look for it.
    [Fact]
    public void A_land_with_no_clay_keeps_the_way_to_bread_of_stone()
    {
        var world = new SmallTown().World;
        BuildingType[] closed = [BuildingType.Oven, BuildingType.Potter, BuildingType.ClayPit];
        Assert.Empty(BuildMenu.All(world).Select(design => design.Type).Intersect(closed));
        Assert.Equal(BuildingType.Bakery, BuildMenu.First(world, Role.Kitchen));
    }

    [Fact]
    public void A_kitchen_with_no_cook_is_a_problem_of_the_food()
    {
        var market = Construction.Found(World, Culture.Plan(World, BuildingType.Market, 20, 20, 0), true);
        World.Set(market, new Stock(Amounts.Of((Good.Grain, 1), (Good.Water, 1))));
        Assert.Contains(LifeWords.Problems(World, Texts.Load("en"), LifePage.Food), row => row.Text.StartsWith("Market: nobody works here", StringComparison.Ordinal));
    }

    [Fact]
    public void The_plan_of_a_building_that_the_people_never_build_says_why() =>
        Assert.Equal(Refusal.NotOfThisPeople, Draft.At(World, BuildingType.Mill, SmallTown.At(30, 30), 0).Reason);

    [Fact]
    public void The_price_the_recipe_and_the_jobs_are_those_of_the_people()
    {
        Assert.Equal(Amounts.Of((Good.Wood, 6)), BuildMenu.Missing(World, BuildingType.Hut));
        Assert.Equal("1 sack of grain and 1 jar of water → 5 loaves", BuildingWords.Recipe(World, Texts.Load("en"), MaizePeople.Kind.Of(BuildingType.Market)));
        Assert.Equal("Makes bread", BuildingWords.Recipe(World, Texts.Load("en"), MaizePeople.Kind.Of(BuildingType.Farm) with { Gathers = Good.Bread }));
        var market = Construction.Found(World, Culture.Plan(World, BuildingType.Market, 20, 20, 0), true);
        var roman = _town.Building(BuildingType.Market, 40, 40);
        Assert.Equal((true, false), (Kind.Of(World, market.Id).HasJobs, Kind.Of(World, roman.Id).HasJobs));
    }

    // In each language, the menu, the lessons and the achievements name only what these people build.
    [Fact]
    public void No_text_names_a_building_that_the_people_lack()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            string[] all =
            [
                .. MaizePeople.Kind.Buildings.Select(type => $"{texts[$"building.{type}"]}: {texts[$"about.{type}"]}"),
                // A lesson about a building needs this building.
                .. LessonRows.All.Where(row => row.Place is null).Select(row => $"{LessonRows.Title(texts, row)}: {LessonRows.Again(texts, row)}"),
                .. Enum.GetValues<Branch>().SelectMany(branch => AchievementWords.City(World, texts, branch)).Select(line => $"{line.Name}: {line.Text}"),
            ];
            Assert.True(all.Length > 30);
            foreach (var type in MaizePeople.Lacks)
            {
                Assert.DoesNotContain(all, text => text.Contains(texts[$"building.{type}"], StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void The_achievement_of_the_bread_names_the_workplaces_of_the_people()
    {
        static string Bread(World world, Texts texts) => AchievementWords.City(world, texts, Branch.Crafts)[1].Text;
        Assert.EndsWith(": farm, market.", Bread(World, Texts.Load("en")), StringComparison.Ordinal);
        Assert.EndsWith(": campo pequeño, molino, horno de barro.", Bread(new SmallTown(8).World, Texts.Load("es")), StringComparison.Ordinal);
        Assert.EndsWith(": small field, mill, clay oven.", AchievementWords.All(Profile.Empty, Texts.Load("en"), Branch.Crafts)[1].Text, StringComparison.Ordinal);
    }
}
