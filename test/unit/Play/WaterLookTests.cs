using Terra.Play.Maps;
using Xunit;

namespace Terra.Play.Tests;

public sealed class WaterLookTests
{
    private static readonly WaterLook[] All = [WaterLook.Of(null), .. RealPlaces.Names.Select(WaterLook.Of)];

    private static (int Red, int Green, int Blue) Parts(string code)
    {
        var parts = Convert.FromHexString(code);
        return (parts[0], parts[1], parts[2]);
    }

    private static double Light(string code) => Parts(code) is var (red, green, blue) ? (0.3 * red) + (0.55 * green) + (0.15 * blue) : 0;

    [Fact]
    public void All_water_is_light_at_its_edge_and_dark_where_it_is_deep() => Assert.All(All, look =>
    {
        Assert.True(Light(look.RiverEdge) > Light(look.RiverDeep) + 30);
        Assert.True(Light(look.SeaEdge) > Light(look.SeaMiddle) + 20 && Light(look.SeaMiddle) > Light(look.SeaDeep) + 20);
    });

    // A strong green or blue with no red looks like paint.
    [Fact]
    public void No_water_is_neon() => Assert.All(All.SelectMany(look => (string[])[look.RiverEdge, look.RiverDeep, look.SeaEdge, look.SeaMiddle, look.SeaDeep]), code =>
    {
        var (red, green, blue) = Parts(code);
        Assert.True(Math.Max(green, blue) - red < 115, code);
    });

    [Fact]
    public void The_nile_and_the_llobregat_carry_more_earth_than_the_tiber()
    {
        static int Earth(WaterLook look) => Parts(look.RiverDeep) is var (red, _, blue) ? red - blue : 0;
        Assert.True(Earth(WaterLook.Of("alexandria")) > Earth(WaterLook.Of("latium")) + 20);
        Assert.True(Earth(WaterLook.Of("barcelona")) > Earth(WaterLook.Of("latium")) + 20);
        Assert.Equal(WaterLook.Of(null), WaterLook.Of("atlantis"));
    }
}
