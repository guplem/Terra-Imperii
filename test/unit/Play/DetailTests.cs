using System.Numerics;
using Terra.Play.Details;
using Xunit;

namespace Terra.Play.Tests;

public sealed class DetailTests
{
    private static readonly float[] Limits = [50, 100];

    // Copies on a line. The camera is at the start of the line, `away` metres before the first copy.
    private static DetailGroup Line(params float[] places) => new([.. places.Select(place => new Vector3(place, 0, 0))], Limits);

    private static Vector3 Eye(float away) => new(-away, 0, 0);

    [Fact]
    public void TheFirstLookShowsTheRightDetailWithNoChange()
    {
        var group = Line(0, 60, 200);

        Assert.True(group.Follow(Eye(10), 0));

        Assert.Equal([new(0), new(1), new(2)], group.Shown.ToArray());
    }

    [Fact]
    public void ANewGroupGoesOnWithTheChangesOfTheOldOne()
    {
        var old = Line(0, 5);
        old.Follow(Eye(10), 0);
        old.Follow(Eye(70), 1);
        var group = Line(5, 9);
        group.Keep(old);

        Assert.True(group.Follow(Eye(70), 1.1f));

        Assert.Equal([new(1, 0, 1), new(1)], group.Shown.ToArray());
    }

    [Fact]
    public void AChangeShowsBothDetailsForAMoment()
    {
        var group = Line(0);
        group.Follow(Eye(10), 0);

        Assert.True(group.Follow(Eye(70), 1));
        Assert.Equal(new Detail(1, 0, 1), group.Shown[0]);

        Assert.False(group.Follow(Eye(70), 1 + (DetailGroup.Seconds * 0.9f)));
        Assert.True(group.Follow(Eye(70), 1 + (DetailGroup.Seconds * 1.1f)));
        Assert.Equal(new Detail(1), group.Shown[0]);
    }

    [Fact]
    public void ACopyNearALimitSaysTheDetailThatItShows()
    {
        var group = Line(0, 200);
        Assert.Null(group.At(Vector3.Zero));
        group.Follow(Eye(49), 0);
        group.Follow(Eye(51), 1);

        Assert.Equal(0, group.At(Vector3.Zero));
        Assert.Equal(2, group.At(new(200, 0, 0)));
        Assert.Null(group.At(new(1, 0, 0)));

        group.Follow(Eye(52), 2);
        Assert.Equal(1, group.At(Vector3.Zero));
    }

    [Fact]
    public void AShorterReachChangesEachDetailNearer()
    {
        var group = Line(0);
        group.Follow(Eye(10), 0);
        Assert.False(group.Follow(Eye(40), 1));

        Assert.True(group.Follow(Eye(40), 2, 0.5f));
        Assert.Equal(new Detail(1, 0, 2), group.Shown[0]);

        Assert.True(group.Follow(Eye(40), 3, 0.5f));
        Assert.False(group.Follow(Eye(27), 4, 0.5f));
    }

    [Fact]
    public void ACameraThatShakesAtTheLimitChangesNothing()
    {
        var group = Line(0);
        group.Follow(Eye(49.5f), 0);

        for (var i = 1; i < 20; i++)
        {
            Assert.False(group.Follow(Eye(i % 2 == 0 ? 49.5f : 50.5f), i));
        }
    }

    [Fact]
    public void EachCopyChangesAtItsOwnDistance()
    {
        var group = Line(0, 20);
        group.Follow(Eye(25), 0);

        group.Follow(Eye(35), 1);

        Assert.Equal([new(0), new(1, 0, 1)], group.Shown.ToArray());
    }

    [Fact]
    public void ANewChangeWaitsForTheEndOfTheOldOne()
    {
        var group = Line(0);
        group.Follow(Eye(10), 0);
        group.Follow(Eye(70), 1);

        Assert.False(group.Follow(Eye(10), 1 + (DetailGroup.Seconds / 2)));

        var end = 1 + (DetailGroup.Seconds * 1.1f);
        group.Follow(Eye(10), end);
        Assert.Equal(new Detail(0, 1, end), group.Shown[0]);
    }

    [Fact]
    public void AFastCameraGoesOverADetail()
    {
        var group = Line(0);
        group.Follow(Eye(10), 0);

        group.Follow(Eye(500), 1);

        Assert.Equal(new Detail(2, 0, 1), group.Shown[0]);
    }

    [Fact]
    public void ACopyOverTheGroupIsAsFarAsItsHeight()
    {
        var group = Line(0);

        group.Follow(new(0, 70, 0), 0);

        Assert.Equal(new Detail(1), group.Shown[0]);
    }

    [Fact]
    public void AThingComesSoftlyAndHasAMarginToo()
    {
        var thing = new Appearance(95);

        Assert.Equal(1, thing.Follow(90, 0.1f)); // The first look has no change.
        Assert.Equal(1, thing.Follow(96, 0.1f));
        var half = thing.Follow(110, DetailGroup.Seconds / 2);
        Assert.Equal(0.5f, half, 3);
        Assert.Equal(0, thing.Follow(110, 1));
        Assert.Equal(0, thing.Follow(94, 1));
        Assert.Equal(1, thing.Follow(80, 1));
    }

    [Fact]
    public void AMovingThingShowsBothLevelsForAMoment()
    {
        var level = new LevelChange();
        level.Follow(2, 0.1f); // It was out of sight, so nobody sees a change.
        Assert.Equal((2, -1), (level.Now, level.Before));

        level.Follow(1, 0.1f);
        Assert.Equal((1, 2, 0f), (level.Now, level.Before, level.Part));

        level.Follow(0, DetailGroup.Seconds / 2); // It ends the first change before the next one.
        Assert.Equal((1, 2), (level.Now, level.Before));
        Assert.Equal(0.5f, level.Part, 3);

        level.Follow(0, DetailGroup.Seconds);
        Assert.Equal((1, -1), (level.Now, level.Before));
        level.Follow(0, 0.1f);
        Assert.Equal((0, 1), (level.Now, level.Before));

        level.Follow(-1, 0.1f);
        Assert.Equal((-1, -1), (level.Now, level.Before));
    }
}
