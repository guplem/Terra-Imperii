using System.Text.RegularExpressions;
using Terra.Play.Civilizations;
using Terra.Play.Diplomacy;
using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Diplomacy;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>The player leads an imperium. "City" is only a stage, or a real place.</summary>
public sealed partial class ImperiumWordTests
{
    // A new line here needs a reason: the text means the third stage, or a real city as a place. For all else, the sentence
    // speaks of the people, of "you" or of the neighbor. "Imperium" is only for a sentence that needs a name for the whole.
    private static readonly string[] MeansTheStage =
    [
        "achievement.CityOfBrick", "achievement.CityOfBrick.done", "achievement.CityOfBrick.done@Egypt", "achievement.CityOfBrick@Egypt",
        "achievement.Town", "life.mark.Stage.City", "notice.NewStage.City", "short.NewStage.City", "stage.City",

        // The way through the menu names the stage of the temple.
        "wish.Temple.words", "wish.Temple.words.one",
    ];

    [GeneratedRegex(@"\b(city|cities|ciudad|ciudades)\b", RegexOptions.IgnoreCase)]
    private static partial Regex City();

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Only_a_stage_or_a_real_place_is_a_city(string language)
    {
        var texts = Texts.Load(language);
        Assert.Equal(MeansTheStage, texts.Keys.Where(key => City().IsMatch(texts[key])).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_save_says_the_name_that_the_player_wrote_or_the_one_of_its_number()
    {
        var header = new SaveHeader { City = 81, Civilization = $"{Civilization.Rome}" };
        Assert.Equal("Our Home", SaveWords.Name(header with { Imperium = "Our Home" }));
        Assert.Equal(SaveWords.Name(header), SaveWords.Name(header with { Imperium = "" }));
        Assert.StartsWith("Imperium ", SaveWords.Name(header), StringComparison.Ordinal);

        // A people from a later version of the game, or a save from before the choices.
        Assert.StartsWith("Imperium ", SaveWords.Name(header with { Civilization = "Mars" }), StringComparison.Ordinal);
        Assert.StartsWith("Imperium ", SaveWords.Name(new()), StringComparison.Ordinal);
    }

    // The same journey goes to a neighbor or comes to the player, and the player reads both.
    [Theory]
    [InlineData(Purpose.Settle, "Goes to live with the neighbors, with the whole family", "Comes to live with you, with the whole family")]
    [InlineData(Purpose.Teach, "Goes to teach the neighbors", "Comes to teach your people")]
    [InlineData(Purpose.BringGift, "Takes a present to a neighbor", "Brings you a present")]
    [InlineData(Purpose.Propose, "Takes a deal to a neighbor", "Brings you a deal")]
    [InlineData(Purpose.Greet, "Takes a message to a neighbor", "Brings you a message")]
    public void Who_travels_goes_to_a_neighbor_or_comes_to_the_player(Purpose purpose, string away, string toUs)
    {
        string To(int host) => MessengerWords.Doing(Texts.Load("en"), new Journey(host, purpose, 0, Stage.Go, 0, Load.None, Load.None));
        Assert.Equal((away, toUs), (To(Ownership.FirstCity + 1), To(Ownership.FirstCity)));
    }

    [Fact]
    public void Each_name_fits_in_the_field()
    {
        var names = CivilizationKinds.Filled(Civilization.Rome).Cities!;
        var all = Enumerable.Range(0, names.First.Count * names.Second.Count).Select(number => names.Of(number)).ToArray();
        Assert.Distinct(all);
        Assert.True(all.Length >= 50, "Two games must seldom have the same name.");
        Assert.All(all, name => Assert.Equal(name, CleanName.Of(name, SaveHeader.LongestName)));
    }
}
