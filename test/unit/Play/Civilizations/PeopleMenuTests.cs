using Terra.Play.Achievements;
using Terra.Play.Build;
using Terra.Play.History;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Achievements;
using Terra.Sim.Buildings;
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

    [Fact]
    public void The_menu_leaves_out_what_the_people_never_build_and_the_keys_stay()
    {
        var pages = Enumerable.Range(0, BuildMenu.Pages.Count).Select(page => BuildMenu.PageOf(World, page)).ToArray();
        Assert.Equal(MaizePeople.Kind.Buildings, pages.SelectMany(page => page.Entries).Select(entry => entry.Design.Type).Order());
        Assert.Equal((null, BuildingType.Market), (pages[1].Of('Z')?.Type, pages[2].Of('E')?.Type));
        var town = new SmallTown(8);
        town.Deposit(1, 100, Good.Clay);
        var roman = town.World;
        Assert.Equal(BuildMenu.Pages.Take(3).Select(page => page.Entries), Enumerable.Range(0, 3).Select(page => BuildMenu.PageOf(roman, page).Entries));
    }

    // The menu shows these in a pale color, with one line about the red ground.
    [Fact]
    public void An_oven_waits_for_the_first_clay_and_never_for_stone()
    {
        var town = new SmallTown();
        town.Deposit(1, 100, Good.Clay);
        var store = town.Building(BuildingType.Store, 10, 10);
        Good? Lacks(BuildingType type) => BuildMenu.LacksMaterial(town.World, new(type));
        Assert.Equal((Good.Clay, Good.Clay, null, null), (Lacks(BuildingType.Oven), Lacks(BuildingType.Potter), Lacks(BuildingType.ClayPit), Lacks(BuildingType.Well)));

        // A trade can bring it too.
        town.World.Set(store, new Stock(Amounts.Of((Good.Clay, 1))));
        Assert.Null(Lacks(BuildingType.Oven));
        town.World.Set(store, Stock.Empty);
        town.Building(BuildingType.ClayPit, 30, 30);
        Assert.Null(Lacks(BuildingType.Oven));
    }

    // The save is older than the clay, and its land stays as it is. So the menu and the goals never send the player to look for it.
    [Fact]
    public void A_land_with_no_clay_keeps_the_way_to_bread_of_stone()
    {
        var world = new SmallTown().World;
        BuildingType[] closed = [BuildingType.Oven, BuildingType.Potter, BuildingType.ClayPit];
        Assert.Empty(BuildMenu.Pages.Index().SelectMany(page => BuildMenu.PageOf(world, page.Index).Entries).Select(entry => entry.Design.Type).Intersect(closed));
        Assert.Contains(BuildMenu.PageOf(world, BuildMenu.PageWith(BuildingType.Bakery)).Entries, entry => entry.Design.Type == BuildingType.Bakery);
        var steps = Goals.Steps(world);
        Assert.Empty(steps.SelectMany(goal => goal.Types).Intersect(closed));
        Assert.Contains("Bakery", steps.Select(goal => goal.Name));
        Assert.DoesNotContain("ClayPit", steps.Select(goal => goal.Name));
        Assert.Equal(BuildingType.Bakery, BuildMenu.First(world, Role.Kitchen));
    }

    [Fact]
    public void The_menu_has_no_empty_page()
    {
        Assert.Equal((1, 2, 0), (BuildMenu.Next(World, 1), BuildMenu.Next(World, 2), BuildMenu.Next(World, 3)));
        var other = new SmallTown(8).World;
        Culture.Settle(other, MaizePeople.GrainEaters);
        Assert.Equal((0, 1, 0), (BuildMenu.Next(other, 0), BuildMenu.Next(other, 1), BuildMenu.Next(other, 2)));
    }

    [Fact]
    public void A_kitchen_with_no_cook_is_a_problem_of_the_food()
    {
        Construction.Found(World, Culture.Plan(World, BuildingType.Market, 20, 20, 0), true);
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

    [Fact]
    public void The_goals_ask_for_stone_after_the_well_and_then_for_the_place_where_these_people_cook()
    {
        Assert.Equal(["Well", "Quarry", "Market", "Homes", "Store", "Winter"], Goals.Steps(World).Select(goal => goal.Name));
        var roman = new SmallTown(8);
        roman.Deposit(1, 100, Good.Clay);
        Assert.Equal(["Straw", "Tools", "NewHome", "Well", "Shrine", "ClayPit", "Mill", "Oven", "FirstBread", "Quarry", "Homes", "Store", "Winter", "School", "GoodLife"], Goals.Steps(roman.World).Select(goal => goal.Name));
        var english = Texts.Load("en");
        Assert.Equal("Your city needs this too: Market (B, twice Tab, then E).", Goals.Words(World, english, 2));
        Assert.Equal(("Market", "More homes"), (Goals.Name(World, english, 2), Goals.Name(World, english, 3)));
        Assert.False(Goals.IsDone(World, 2));
        _town.Building(BuildingType.Market, 20, 20);
        Assert.True(Goals.IsDone(World, 2));
    }

    // In each language, the menu, the goals and the achievements name only what these people build.
    [Fact]
    public void No_text_names_a_building_that_the_people_lack()
    {
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            string[] all =
            [
                .. MaizePeople.Kind.Buildings.Select(type => $"{texts[$"building.{type}"]}: {texts[$"about.{type}"]}"),
                .. Enumerable.Range(0, Goals.Steps(World).Count).SelectMany(step => (string[])[Goals.Words(World, texts, step), Goals.Name(World, texts, step)]),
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
