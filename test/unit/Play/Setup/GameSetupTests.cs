using Terra.Play.Maps.Drawing;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Diplomacy;
using Terra.Sim.Deposits;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class GameSetupTests
{
    private const Civilization Rome = Civilization.Rome;
    private const Civilization Egypt = Civilization.Egypt;

    // The person chose it: a known map with fog of war.
    private static readonly Vision Usual = new(IsMapKnown: true, HasFog: true);

    private static GameSetup New(params Civilization[] offered) => new(offered, _ => "");

    [Fact]
    public void A_player_who_chooses_nothing_gets_a_new_land_with_a_neighbor()
    {
        Assert.Equal(GameChoices.Land(12) with { Scale = LandScale.Large, Neighbors = [Rome], Vision = Usual }, New(Rome).Choose(12, 0));
        Assert.Equal(GameChoices.Land(12) with { Scale = LandScale.Large, Neighbors = [Egypt], Vision = Usual }, New(Rome, Egypt).Choose(12, 0));
    }

    [Fact]
    public void Each_choice_reaches_the_game()
    {
        var setup = New(Rome, Egypt);
        (setup[GameSetup.Place], setup[GameSetup.People], setup[GameSetup.Neighbors]) = ("latium", "Egypt", "0");

        // The number is only for a new land.
        Assert.Equal(GameChoices.At("latium") with { People = Egypt, Vision = Usual }, setup.Choose(12, 3));
        Assert.Equal(Materials.Plenty, setup.Choose(12, 3).Materials);
        (setup[GameSetup.Neighbors], setup[GameSetup.NeighborAt(0)], setup[GameSetup.NeighborAt(2)]) = ("3", "Egypt", "Rome");
        Assert.Equal([Egypt, Rome, Rome], setup.Choose(12, 3).Neighbors);
        Assert.Equal(3, setup.NeighborCount);
        setup[GameSetup.Amount] = "scarce";
        Assert.Equal(Materials.Scarce, setup.Choose(12, 3).Materials);
        Assert.Throws<ArgumentException>(() => setup[GameSetup.People] = "Atlantis");
    }

    [Theory]
    [InlineData("known", "all", true, false)]
    [InlineData("known", "fog", true, true)]
    [InlineData("explore", "all", false, false)]
    [InlineData("explore", "fog", false, true)]
    public void The_map_and_the_view_reach_the_game_together(string map, string sight, bool isMapKnown, bool hasFog)
    {
        var setup = New(Rome);
        (setup[GameSetup.Map], setup[GameSetup.Sight]) = (map, sight);
        Assert.Equal(new Vision(isMapKnown, hasFog), setup.Choose(12, 0).Vision);
    }

    // A large land is the first choice of the person. A real place has its own size.
    [Fact]
    public void The_player_chooses_the_size_of_a_new_land_only()
    {
        var setup = New(Rome);
        Assert.Equal(LandScale.Large, setup.Choose(12, 0).Scale);
        setup[GameSetup.Size] = "small";
        Assert.Equal(LandScale.Small, setup.Choose(12, 0).Scale);
        (setup[GameSetup.Size], setup[GameSetup.Place]) = ("large", "latium");
        Assert.Equal(LandScale.Small, setup.Choose(12, 0).Scale);
    }

    [Fact]
    public void Only_a_real_choice_stays_in_the_memory()
    {
        var setup = New(Rome);
        setup[GameSetup.Sight] = "all";
        Assert.Equal(["all"], setup.Choices.Select(setup.MemoryOf).Where(memory => memory.Length > 0));
    }

    [Fact]
    public void The_player_can_choose_how_well_the_neighbor_plans_and_behind_More_its_character()
    {
        var setup = New(Rome);
        Assert.Equal((SetupPart.City, SetupPart.More), (Part("skill"), Part("trait")));
        Assert.Equal(GameSetup.Neighbors, setup.Choices.Single(choice => choice.Key == "skill").Below);
        setup["skill"] = "VeryHard";
        setup["trait"] = "Greedy";
        Assert.Equal(GameChoices.Land(12) with { Scale = LandScale.Large, Neighbors = [Rome], NeighborSkill = RivalSkill.VeryHard, NeighborTrait = Trait.Greedy, Vision = Usual }, setup.Choose(12, 0));
        SetupPart Part(string key) => setup.Choices.Single(choice => choice.Key == key).Part;
    }

    [Fact]
    public void The_surprise_comes_from_the_number_of_a_new_land_and_from_the_luck_on_a_real_place()
    {
        var setup = New(Rome, Egypt);
        setup[GameSetup.People] = "surprise";
        Assert.Equal((Rome, Egypt), (setup.Choose(2, 1).People, setup.Choose(3, 0).People));
        Assert.All(Enumerable.Range(0, 4), number => Assert.NotEqual(setup.Choose((ulong)number, 0).People, setup.Choose((ulong)number, 0).Neighbors.Single()));
        setup[GameSetup.Place] = "athens";
        Assert.Equal((Rome, Egypt), (setup.Choose(3, 0).People, setup.Choose(2, 1).People));
    }

    [Fact]
    public void With_one_civilization_nothing_is_left_to_the_surprise() =>
        Assert.Equal(["Rome", "0", "1", "2", "3", "4", "5"], New(Rome).Choices.Where(choice => choice is { Part: SetupPart.City, Below: null }).SelectMany(choice => choice.Options));

    [Fact]
    public void A_new_player_meets_one_neighbor_and_five_by_surprise_are_a_mix()
    {
        var setup = New(Rome, Egypt);
        Assert.Equal(1, setup.NeighborCount);
        setup[GameSetup.Neighbors] = "5";
        var five = setup.Choose(12, 0).Neighbors;
        Assert.Equal((5, Egypt, 2), (five.Count, five[0], five.Count(people => people == Rome)));
    }

    [Fact]
    public void It_begins_with_the_last_game_and_a_strange_memory_gives_the_first_option()
    {
        var last = new Dictionary<string, string> { [GameSetup.Place] = "naples", [GameSetup.People] = "Atlantis", [GameSetup.Neighbors] = "0", [GameSetup.Amount] = "endless" };
        Assert.Equal(GameChoices.At("naples") with { Materials = Materials.Endless, Vision = Usual }, new GameSetup([Rome], key => last.GetValueOrDefault(key, "")).Choose(1, 1));
    }

    [Fact]
    public void A_player_who_wanted_no_neighbor_in_an_older_version_still_gets_none() =>
        Assert.Equal(0, new GameSetup([Rome, Egypt], key => key == GameSetup.NeighborAt(0) ? "none" : "").NeighborCount);

    [Fact]
    public void An_arrow_goes_around_all_options()
    {
        var setup = New(Rome, Egypt);
        var choice = setup.Choices.Single(choice => choice.Key == GameSetup.NeighborAt(0));
        setup.Turn(choice, -1);
        Assert.Equal("Egypt", setup[choice.Key]);
        setup.Turn(choice, 1);
        setup.Turn(choice, 1);
        Assert.Equal("Rome", setup[choice.Key]);
    }

    [Fact]
    public void Each_option_has_a_name_and_a_sentence_in_each_language()
    {
        var setup = New(Rome, Egypt);
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            foreach (var choice in setup.Choices)
            {
                Assert.True(texts.Has($"setup.{choice.Topic}"), choice.Key);
                foreach (var option in choice.Options)
                {
                    setup[choice.Key] = option;
                    Assert.All((string[])[setup.NameOf(choice, texts), setup.HelpOf(choice, texts)], text => Assert.False(texts.Has(text) || text.Contains("setup.", StringComparison.Ordinal) || text.StartsWith($"{choice.Words}.", StringComparison.Ordinal), text));
                }
            }
        }
    }

    [Fact]
    public void The_preview_shows_where_both_cities_really_start()
    {
        var choices = GameChoices.Land(12) with { Neighbors = [Egypt] };
        var world = NewGame.Create(choices, []);
        var preview = LandPreview.Of(choices with { Neighbors = [] });
        var land = world.All<Land>()[0].Component;
        var (mine, other) = (land.Start, world.All<Terra.Sim.Cities.City>().Single().Component.Middle);

        // The land lies inside the rim of the sheet.
        double OnLand(double share) => (share - LandDrawing.Rim) / (1 - (2 * LandDrawing.Rim)) * land.Columns * Land.CellSize;
        Assert.Equal(mine.X, OnLand(preview.Mine.East), 1.0);
        Assert.Equal(other.Z, OnLand(preview.Neighbors[0].South), 1.0);
    }
}
