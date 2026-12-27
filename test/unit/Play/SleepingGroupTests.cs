using System.Numerics;
using Terra.Play.Details;
using Xunit;

namespace Terra.Play.Tests;

/// <summary>Most groups are far away and show nothing. Nobody must look at them in each picture.</summary>
public sealed class SleepingGroupTests
{
    private static readonly Vector3[] Places = [new(0, 0, 0), new(10, 0, 0), new(20, 0, 0)];

    private static DetailGroup Seen(float x)
    {
        var group = new DetailGroup(Places, [100]);
        group.Follow(new(x, 0, 0), 0);
        return group;
    }

    [Fact]
    public void NoCopyChangesBeforeTheEyeMovedSoFar()
    {
        var group = Seen(500);
        Assert.Equal(1, group.Only);
        var still = group.Still;

        Assert.InRange(still, 300, 400);
        Assert.False(group.Follow(new(500 - still + 0.1f, 0, 0), 1));
        Assert.True(group.Follow(new(100, 0, 0), 2));
    }

    [Fact]
    public void WithAShorterReachTheEyeIsStillInMetres()
    {
        var group = new DetailGroup(Places, [100]);
        group.Follow(new(500, 0, 0), 0, 0.5f);

        Assert.InRange(group.Still, 400, 450);
        Assert.False(group.Follow(new(500 - group.Still + 0.1f, 0, 0), 1, 0.5f));
    }

    [Theory]
    [InlineData(110)]
    [InlineData(103)]
    public void AGroupNearALimitNeedsALookEachTime(float x) => Assert.InRange(Seen(x).Still, 0, 10);

    [Fact]
    public void AGroupThatChangesHasNoOneDetail()
    {
        var group = Seen(500);
        group.Follow(new(50, 0, 0), 1);

        Assert.Null(group.Only);
        Assert.Equal(0, group.Still);
    }
}
