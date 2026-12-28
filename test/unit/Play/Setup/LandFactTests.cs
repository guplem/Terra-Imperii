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
    [Theory, Trait("Time", "Long")]
    [InlineData("latium", "Wide fields · Some wood · River near · Stone near")]
    [InlineData("alexandria", "Good fields · Little wood · River near · Stone near")]
    [InlineData("athens", "Good fields · Much wood · River near · Stone near")]
    [InlineData("barcelona", "Few fields · Some wood · River near · Stone near")]
    [InlineData("naples", "Good fields · Some wood · River near · Stone near")]
    public void The_facts_come_from_the_land(string place, string facts) => Assert.Equal(facts, FactsOf(place));

    // Each real land has a small zone of stone near the start, so only an empty land shows the other levels.
    [Theory]
    [InlineData(140, 2)]
    [InlineData(240, 1)]
    [InlineData(260, 0)]
    public void The_way_to_the_stone_decides_its_level(int metres, int level)
    {
        const int columns = 300, rows = 4, corners = (columns + 1) * (rows + 1);
        var ground = Enumerable.Range(0, corners).Select(at => at % (columns + 1) * Land.CellSize >= metres * 1000 ? Ground.Stone : Ground.Grass).ToArray();
        var world = new World(1, []);
        world.Set(world.Create(), new Land(columns, rows, new Position(0, 0), new int[corners], new int[corners], ground, new int[corners]));
        Assert.Contains(new LandFact(LandTopic.Stone, level), LandFact.Of(world));
    }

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
