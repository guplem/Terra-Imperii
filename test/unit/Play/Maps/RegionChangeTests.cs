using Terra.Play.Maps;
using Terra.Play.Setup;
using Xunit;

namespace Terra.Play.Tests.Maps;

/// <summary>How the small map of one land becomes the one of the next.</summary>
public sealed class RegionChangeTests
{
    private static readonly Box Below = new(0, 0.8, 0.4, 1);
    private static readonly Box Above = new(0, 0, 0.4, 0.2);

    private static RegionChange<string> Shown(string key, Box room)
    {
        var change = new RegionChange<string>();
        change.Follow(key, room, 1);
        return change;
    }

    [Fact]
    public void The_first_one_comes_softly()
    {
        var change = new RegionChange<string>();
        change.Follow("latium", Below, 0.25f);
        Assert.Equal([new("latium", Below, 0.25f)], change.Layers);
        Assert.Null(change.Clear);
        change.Follow("latium", Below, 0.75f);
        Assert.Equal("latium", change.Clear);
    }

    // Only the mark or the paint is another one, so the paper stays.
    [Fact]
    public void In_the_same_corner_the_new_one_comes_over_the_old_one()
    {
        var change = Shown("latium", Below);
        change.Follow("athens", Below, 0.25f);
        Assert.Equal([new("latium", Below, 1), new("athens", Below, 0.25f)], change.Layers);
    }

    [Fact]
    public void In_another_corner_the_old_one_goes_while_the_new_one_comes()
    {
        var change = Shown("naples", Below);
        change.Follow("carthage", Above, 0.25f);
        Assert.Equal([new("naples", Below, 0.75f), new("carthage", Above, 0.25f)], change.Layers);
    }

    [Fact]
    public void A_land_that_is_not_on_the_Earth_has_none()
    {
        var change = Shown("latium", Below);
        change.Follow(null, default, 0.25f);
        Assert.Equal([new("latium", Below, 0.75f)], change.Layers);
        change.Follow(null, default, 0.75f);
        Assert.Empty(change.Layers);
        Assert.Null(change.Clear);
    }

    // The picture of another style comes some frames later. The old one stays so long, and does not blink.
    [Fact]
    public void The_old_one_stays_while_the_next_one_is_not_ready()
    {
        var change = new RegionChange<string>();
        change.Follow("latium", Below, 0.5f);
        Assert.True(change.Wait(0.5f));
        Assert.False(change.Wait(0.5f));
        Assert.Equal([new("latium", Below, 1)], change.Layers);
    }

    // A quick player waits for the end of the last change, so nothing jumps.
    [Fact]
    public void A_change_goes_to_its_end_before_the_next_one()
    {
        var change = Shown("latium", Below);
        change.Follow("athens", Below, 0.5f);
        change.Follow("naples", Below, 0.25f);
        Assert.Equal([new("latium", Below, 1), new("athens", Below, 0.75f)], change.Layers);
        change.Follow("naples", Below, 0.25f);
        change.Follow("naples", Below, 0.25f);
        Assert.Equal([new("athens", Below, 1), new("naples", Below, 0.25f)], change.Layers);
    }
}
