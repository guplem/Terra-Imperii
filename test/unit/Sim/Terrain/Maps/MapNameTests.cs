using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Sim.Tests.Terrain.Maps;

public sealed class MapNameTests
{
    [Fact, Trait("Time", "Long")]
    public void A_land_still_knows_which_real_place_it_is()
    {
        Assert.All(NewGame.Maps, name => Assert.Equal(name, NewGame.MapOf(NewGame.Create(GameChoices.At(name), []).All<Land>().Single().Component)));
        Assert.All(Enumerable.Range(1, 20), seed => Assert.Null(NewGame.MapOf(Lands.Of((ulong)seed))));
    }
}
