using Terra.Play.Maps;
using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class LandSizeTests
{
    public static TheoryData<string> Places => [GameSetup.NewLand, .. RealPlaces.Names];

    [Theory]
    [MemberData(nameof(Places))]
    public void The_size_is_the_one_of_the_map(string place)
    {
        foreach (var scale in (LandScale[])(place == GameSetup.NewLand ? [LandScale.Small, LandScale.Large] : [LandScale.Small]))
        {
            var choices = (place == GameSetup.NewLand ? GameChoices.Land(7) : GameChoices.At(place)) with { Scale = scale };
            Assert.Equal(NewGame.Create(choices, []).All<Land>()[0].Component.Columns * Land.CellSize / 1000, LandSize.Of(choices).Metres);
        }
    }

    // A normal adult with free hands goes 2.3 m in a second.
    [Theory]
    [InlineData("large", "en", "Large, 11 min on foot")]
    [InlineData("large", "es", "Grande, 11 min a pie")]
    [InlineData("new", "en", "Small, 6 min on foot")]
    [InlineData("latium", "en", "Large, 11 min on foot")]
    [InlineData("new", "es", "Pequeña, 6 min a pie")]
    [InlineData("latium", "es", "Grande, 11 min a pie")]
    public void The_player_reads_the_size_in_plain_words(string place, string language, string words) =>
        Assert.Equal(words, LandSize.Of(place switch { GameSetup.NewLand => GameChoices.Land(7), "large" => GameChoices.Land(7) with { Scale = LandScale.Large }, _ => GameChoices.At(place) }).Say(Texts.Load(language)));
}
