using System.Numerics;
using Terra.Play.Fights;
using Xunit;

namespace Terra.Play.Tests.Fights;

// The bar of a hurt person is drawn over the picture. Over the face of somebody else, it looks like a mark on the skin.
public sealed class BarSightTests
{
    private static readonly Vector3 Eye = new(0, 1.6f, 0);

    [Theory]
    [InlineData(0.0f, 2, true)]
    [InlineData(0.2f, 2, true)]
    [InlineData(0.8f, 2, false)]
    [InlineData(0.0f, 9, false)]
    [InlineData(0.0f, -2, false)]
    public void Somebody_who_stands_nearer_hides_the_bar_behind(float aside, float far, bool isHidden)
    {
        // Another person, 1.7 m high, between the eyes and the bar at 6 metres.
        var bar = new Vector3(0, 1.75f, 6);
        Assert.Equal(isHidden, BarSight.IsBehind(Eye, bar, new(aside, 0, far), 1.8f));
    }

    [Fact]
    public void From_above_the_bar_over_the_head_shows()
    {
        var bar = new Vector3(0, 1.9f, 6);
        Assert.False(BarSight.IsBehind(new(0, 30, -20), bar, new(0, 0, 4.5f), 1.7f));

        // The own body never hides the own bar.
        Assert.False(BarSight.IsBehind(Eye, bar, new(0, 0, 6), 1.7f));
    }
}
