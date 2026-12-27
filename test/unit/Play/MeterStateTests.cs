using Terra.Play.Panels;
using Terra.Play.Words;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>An amount with a limit says the same in each panel.</summary>
public class MeterStateTests
{
    [Fact]
    public void AMeterSaysWhatIsThereAndTheLimit()
    {
        var logs = new MeterState(31, 80);
        Assert.Equal("31/80", logs.Text);
        Assert.Equal(31 / 80f, logs.Share);
    }

    [Theory]
    [InlineData(90, 80, 1)]
    [InlineData(-3, 80, 0)]
    [InlineData(0, 0, 0)]
    public void TheBarNeverLeavesItsGround(int held, int most, float share) => Assert.Equal(share, new MeterState(held, most).Share);

    [Fact]
    public void OwnWordsTakeThePlaceOfTheNumbers() => Assert.Equal("4.5 days", new MeterState(0, 100, Words: "4.5 days").Text);

    [Fact]
    public void OnlyANeedHasAStateColor()
    {
        Assert.Null(new MeterState(1, 8, IsShort: true).Need);
        Assert.Equal(Level.Low, new MeterState(40, 100, Need: Level.Low).Need);
    }
}
