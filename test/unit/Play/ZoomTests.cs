using Terra.Play.Sight;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ZoomTests
{
    [Fact]
    public void Small_parts_of_a_trackpad_go_as_far_as_one_step_of_the_wheel()
    {
        var zoom = 100f;
        for (var i = 0; i < 10; i++)
        {
            zoom = Zoom.Scroll(zoom, -0.1f);
        }
        Assert.Equal(88, zoom, 0.01f);
        Assert.Equal(zoom, Zoom.Scroll(100, -1), 0.01f);
        Assert.Equal(100, Zoom.Scroll(zoom, 1), 0.01f);
    }

    [Fact]
    public void Two_fingers_that_move_apart_go_nearer() => Assert.Equal(50, Zoom.Pinch(100, 2), 0.01f);

    [Fact]
    public void No_gesture_leaves_the_limits_or_breaks_the_view()
    {
        Assert.Equal(Zoom.Nearest, Zoom.Scroll(5, -100));
        Assert.Equal(Zoom.Farthest, Zoom.Scroll(800, 100));
        Assert.Equal(Zoom.Farthest, Zoom.Pinch(800, 0.01f));
        Assert.Equal(100, Zoom.Pinch(100, 0));
    }
}
