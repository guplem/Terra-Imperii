using Terra.Play.Orders;
using Xunit;

namespace Terra.Play.Tests;

public sealed class PreviewTests
{
    private readonly Preview<string> _preview = new();
    private int _asked;

    private string? Look(double now, int target = 7, int c = 1) => _preview.Look(new Question(target, new(c, 1), 1, 0), now, () => $"{++_asked}");

    [Fact]
    public void The_words_come_when_the_pointer_rests_and_go_with_the_target()
    {
        Assert.Null(Look(10));
        Assert.Null(Look(10.1));
        Assert.Equal("1", Look(10.16));
        Assert.Equal("1", Look(10.9));
        Assert.Null(Look(11, 8));
        Assert.Equal("2", Look(11.2, 8));
        Assert.Null(_preview.Look(null, 11.3, () => "never"));
    }

    [Fact]
    public void A_moving_pointer_asks_at_most_five_times_in_a_second()
    {
        for (var i = 0; i <= 200; i++)
        {
            Look(10 + (i / 100.0), 0, i);
        }
        Assert.InRange(_asked, 8, 10);
        _asked = 0;
        for (var i = 0; i < 300; i++)
        {
            Look(13 + (i / 100.0), 0, 200);
        }
        Assert.InRange(_asked, 2, 4);
    }

    [Fact]
    public void In_a_crowd_the_words_wait_until_one_thing_stays()
    {
        // Somebody else walks below the pointer each 0.3 seconds.
        for (var i = 0; i < 60; i++)
        {
            Assert.True(Look(10 + (i / 20.0), 1 + (i / 6)) is null || i < 12, $"Words at {i}");
        }
        Assert.Null(Look(13, 10));
        Assert.NotNull(Look(13.2, 10));

        // After a calm moment, the next thing has its words at once.
        Look(15, 10);
        Look(15.1, 11);
        Assert.NotNull(Look(15.3, 11));
    }

    [Fact]
    public void After_a_click_the_words_wait_for_another_thing()
    {
        Look(10);
        Assert.NotNull(Look(10.5));
        _preview.Use();
        Assert.Null(Look(12));
        Look(13, 8);
        Assert.NotNull(Look(13.5, 8));

        // Another place on bare ground is enough.
        Look(14, 0);
        Assert.NotNull(Look(14.5, 0));
        _preview.Use();
        Assert.Null(Look(15, 0));
        Assert.Null(Look(15.1, 0, 2));
        Assert.NotNull(Look(15.4, 0, 2));
    }
}
