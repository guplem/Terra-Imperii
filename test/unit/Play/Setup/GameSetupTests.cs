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

    private static GameSetup After(Dictionary<string, string> last, params Civilization[] offered) => new(offered, key => last.GetValueOrDefault(key, ""));

    // Without the place, which has its own tests.
    private static NeighborChoice[] NeighborsOf(GameSetup setup) => [.. setup.Choose(12, 0).Neighbors.Select(neighbor => neighbor with { Luck = 0, IsSecret = false })];

    private static Civilization[] PeoplesOf(GameSetup setup) => [.. setup.Choose(12, 0).Neighbors.Select(neighbor => neighbor.People)];

    [Fact]
    public void A_player_who_chooses_nothing_gets_a_new_land_with_a_neighbor()
    {
        Assert.Equal(GameChoices.Land(12) with { Scale = LandScale.Large, Vision = Usual }, New(Rome).Choose(12, 0) with { Neighbors = [] });
        Assert.Equal([new(Rome)], NeighborsOf(New(Rome)));
        Assert.Equal([new(Egypt)], NeighborsOf(New(Rome, Egypt)));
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
        Assert.Equal([Egypt, Rome, Rome], PeoplesOf(setup));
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
        Assert.Equal([(GameSetup.Sight, "all")], setup.Memory.Where(memory => memory.Option.Length > 0));
    }

    [Fact]
    public void Each_neighbor_has_its_own_skill_and_behind_an_arrow_its_own_character()
    {
        var setup = New(Rome);
        (setup[GameSetup.Neighbors], setup[GameSetup.SkillOf(1)], setup[GameSetup.TraitOf(0)]) = ("3", "VeryHard", "Greedy");
        Assert.Equal([new(Rome, Trait: Trait.Greedy), new(Rome, RivalSkill.VeryHard), Rome], NeighborsOf(setup));
        Assert.Equal((SetupPart.Neighbor, 1, SetupPart.BehindNeighbor, 0), (Row(GameSetup.SkillOf(1)).Part, Row(GameSetup.SkillOf(1)).Neighbor, Row(GameSetup.TraitOf(0)).Part, Row(GameSetup.TraitOf(0)).Neighbor));
        SetupChoice Row(string key) => setup.Choices.Single(choice => choice.Key == key);
    }

    [Fact]
    public void The_others_keep_their_choices_when_a_neighbor_goes_and_a_new_one_begins_as_usual()
    {
        var setup = New(Rome, Egypt);
        setup[GameSetup.Neighbors] = "3";
        (string, string, string)[] three = [("Rome", "Easy", "Patient"), ("Egypt", "Hard", "Hot"), ("Egypt", "VeryHard", "Proud")];
        foreach (var (place, (people, skill, trait)) in three.Index())
        {
            (setup[GameSetup.NeighborAt(place)], setup[GameSetup.SkillOf(place)], setup[GameSetup.TraitOf(place)]) = (people, skill, trait);
        }
        setup.Remove(1);
        NeighborChoice[] others = [new(Rome, RivalSkill.Easy, Trait.Patient), new(Egypt, RivalSkill.VeryHard, Trait.Proud)];
        Assert.Equal(others, NeighborsOf(setup));
        setup.Add();
        Assert.Equal((3, "surprise", "Normal", "surprise"), (setup.NeighborCount, setup[GameSetup.NeighborAt(2)], setup[GameSetup.SkillOf(2)], setup[GameSetup.TraitOf(2)]));
        setup.Remove(0);
        setup.Remove(0);
        setup.Remove(0);
        Assert.Equal(0, setup.NeighborCount);
    }

    [Theory]
    [InlineData(1, null, "")]
    [InlineData(1, 5, "")]
    [InlineData(5, null, "There can be 5 neighbors at most")]
    [InlineData(5, 5, "There can be 5 neighbors at most")]
    [InlineData(3, 3, "Only 3 neighbors fit here")]
    [InlineData(4, 1, "Only one neighbor fits here")]
    [InlineData(0, 0, "No neighbor fits here")]
    public void The_page_says_why_there_can_be_no_more_neighbors(int count, int? room, string words)
    {
        var setup = New(Rome);
        setup[GameSetup.Neighbors] = $"{count}";
        Assert.Equal(words, setup.WhyFull(room, Texts.Load("en")));
        setup.Add();
        Assert.Equal(Math.Min(count + 1, GameChoices.MostNeighbors), setup.NeighborCount);
    }

    // A screen reader reads only one button at a time, so each one names its neighbor.
    [Fact]
    public void The_words_of_a_card_name_its_neighbor()
    {
        var (setup, english, spanish) = (New(Rome), Texts.Load("en"), Texts.Load("es"));
        string[] Said(int place) => [setup.TitleOf(place, english), setup.SayOf(place, "setup.neighbor-remove", english), setup.SayOf(place, "setup.neighbor-remove", spanish), setup.SayOf(place, "setup.neighbor-more", english)];
        Assert.Equal(["Neighbor", "Remove the neighbor", "Quitar el vecino", "More about the neighbor"], Said(0));
        Assert.Equal("The computer leads this neighbor. You can trade, help and argue.", setup.HelpOfAdd(english));
        setup.Add();
        Assert.Equal(["Neighbor 2", "Remove neighbor 2", "Quitar el vecino 2", "More about neighbor 2"], Said(1));
        setup[GameSetup.Neighbors] = "0";
        Assert.StartsWith("You are alone on this land.", setup.HelpOfAdd(english), StringComparison.Ordinal);
    }

    // Before, one skill and one character counted for all neighbors.
    [Fact]
    public void The_skill_of_an_older_version_counts_for_each_neighbor_and_only_once()
    {
        Dictionary<string, string> last = new() { ["neighbors"] = "2", ["skill"] = "Hard", ["trait"] = "Open" };
        var setup = After(last, Rome);
        Assert.Equal([new(Rome, RivalSkill.Hard, Trait.Open), new(Rome, RivalSkill.Hard, Trait.Open)], NeighborsOf(setup));
        setup[GameSetup.SkillOf(1)] = "Normal";
        foreach (var (key, option) in setup.Memory)
        {
            last[key] = option;
        }
        setup = After(last, Rome);
        Assert.Equal(("Hard", "Normal"), (setup[GameSetup.SkillOf(0)], setup[GameSetup.SkillOf(1)]));
        setup.Add();
        Assert.Equal("Normal", setup[GameSetup.SkillOf(2)]);
    }

    [Fact]
    public void The_surprise_comes_from_the_number_of_a_new_land_and_from_the_luck_on_a_real_place()
    {
        var setup = New(Rome, Egypt);
        setup[GameSetup.People] = "surprise";
        Assert.Equal((Rome, Egypt), (setup.Choose(2, 1).People, setup.Choose(3, 0).People));
        Assert.All(Enumerable.Range(0, 4), number => Assert.NotEqual(setup.Choose((ulong)number, 0).People, setup.Choose((ulong)number, 0).Neighbors.Single().People));
        setup[GameSetup.Place] = "athens";
        Assert.Equal((Rome, Egypt), (setup.Choose(3, 0).People, setup.Choose(2, 1).People));
    }

    [Fact]
    public void With_one_civilization_nothing_is_left_to_the_surprise() =>
        Assert.All(New(Rome).Choices.Where(choice => choice.Words == "civilization"), choice => Assert.Equal(["Rome"], choice.Options));

    [Fact]
    public void A_new_player_meets_one_neighbor_and_five_by_surprise_are_a_mix()
    {
        var setup = New(Rome, Egypt);
        Assert.Equal(1, setup.NeighborCount);
        setup[GameSetup.Neighbors] = "5";
        var five = PeoplesOf(setup);
        Assert.Equal((5, Egypt, 2), (five.Length, five[0], five.Count(people => people == Rome)));
    }

    [Fact]
    public void It_begins_with_the_last_game_and_a_strange_memory_gives_the_first_option()
    {
        var last = new Dictionary<string, string> { [GameSetup.Place] = "naples", [GameSetup.People] = "Atlantis", [GameSetup.Neighbors] = "0", [GameSetup.Amount] = "endless" };
        Assert.Equal(GameChoices.At("naples") with { Materials = Materials.Endless, Vision = Usual }, After(last, Rome).Choose(1, 1));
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
            // The cards show the number of the neighbors, so nobody reads it.
            foreach (var choice in setup.Choices.Where(choice => choice.Part != SetupPart.Count))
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

    [Fact, Trait("Time", "Long")]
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
