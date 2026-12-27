using Terra.Play.Details;
using Xunit;

namespace Terra.Play.Tests;

public sealed class LowGroundTests
{
    // A plain at 60 m with one deep valley around x = 500.
    private static readonly LowGround Land = new((x, _) => Math.Abs(x - 500) < 20 ? 8 : 60, 0, 1000);

    [Fact]
    public void OnAHillAShadowEndsAtTheGroundAndNotAtTheSea() =>
        Assert.InRange(Land.Near(100, 100, 150), 55, 60);

    [Fact]
    public void AValleyInReachCounts() => Assert.InRange(Land.Near(300, 100, 190), 3, 8);

    [Fact]
    public void OutsideTheKnownLandTheNearestEdgeCounts() => Assert.InRange(Land.Near(-400, 2000, 100), 55, 60);
}
