using Terra.Play.Setup;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class LandFactTests
{
    private static string FactsOf(string place, string language = "en")
    {
        var world = NewGame.Create(GameChoices.At(place), []);
        var texts = Texts.Load(language);
        return string.Join(" · ", LandFact.Of(world).Select(fact => texts[fact.Words]));
    }

    // Measured in the real lands, in a circle of 200 m around the first huts.
    [Theory]
    [InlineData("latium", "Wide fields · Some wood near you · The river is near · Stone is far")]
    [InlineData("alexandria", "Some good fields · Little wood near you · The river is near · Stone is some way off")]
    [InlineData("athens", "Some good fields · Much wood near you · The river is near · Stone is far")]
    [InlineData("naples", "Few fields · Some wood near you · The river is near · Stone is near")]
    public void The_facts_come_from_the_land(string place, string facts) => Assert.Equal(facts, FactsOf(place));

    [Fact]
    public void Each_level_has_its_words_in_both_languages()
    {
        foreach (var language in (string[])["en", "es"])
        {
            var texts = Texts.Load(language);
            Assert.All(LandFact.All, fact => Assert.True(texts.Has(fact.Words), fact.Words));
        }
    }
}
