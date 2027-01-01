using Terra.Play.Setup;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class LandPressTests
{
    // Nothing that a player does on a land starts a game.
    [Theory]
    [InlineData(false, true, true, LandPress.Choose)]
    [InlineData(true, false, false, LandPress.GoToStart)]
    [InlineData(false, true, false, LandPress.Stray)]
    [InlineData(false, false, false, LandPress.Choose)]
    public void A_land_is_chosen_and_only_Enter_goes_on_to_the_button(bool isEnter, bool isDouble, bool wasPressed, LandPress does) =>
        Assert.Equal(does, LandPresses.Of(isEnter, isDouble, wasPressed));
}
