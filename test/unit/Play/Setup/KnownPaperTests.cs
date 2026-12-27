using Terra.Play.Setup;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests.Setup;

public class KnownPaperTests
{
    private static readonly Spot Huts = new(0.4, 0.6);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_map_to_explore_shows_only_the_land_around_the_first_huts(bool hasFog)
    {
        var paper = KnownPaper.Of(new(IsMapKnown: false, HasFog: hasFog), Huts);
        Assert.Equal(Huts, paper.Middle);
        Assert.InRange(paper.Radius, 0.01, 0.1);
    }

    [Fact]
    public void A_map_to_explore_is_empty_while_nobody_knows_the_huts() =>
        Assert.Equal(0, KnownPaper.Of(new(IsMapKnown: false, HasFog: true), null).Radius);

    [Fact]
    public void A_known_map_shows_the_whole_land()
    {
        Assert.True(KnownPaper.Of(new(IsMapKnown: true, HasFog: true), Huts).Radius < 0);
        Assert.True(KnownPaper.Of(Vision.Absolute, Huts).Radius < 0);
    }

    // The curtain has only the world, and the page only the choices.
    [Fact]
    public void The_world_and_the_page_put_the_first_huts_on_the_same_place()
    {
        var choices = GameChoices.Land(12) with { Vision = new(IsMapKnown: false, HasFog: true) };
        var world = NewGame.Create(choices, []);
        Assert.Equal(LandPreview.Of(choices).Mine, LandPreview.StartOf(world.All<Land>()[0].Component));
        Assert.False(Vision.Of(world).IsMapKnown);
    }
}
