using Terra.Play.Pictures;
using Xunit;

namespace Terra.Play.Tests.Pictures;

public sealed class PhotoOrderTests
{
    private readonly PhotoOrder<string> _queue = new();

    private string All()
    {
        var all = new List<string>();
        while (_queue.TryPeek(out var next))
        {
            _queue.Take(next);
            all.Add(next);
        }
        return string.Join(' ', all);
    }

    [Fact]
    public void The_photos_of_one_menu_come_in_its_order()
    {
        _queue.Ask("hut", 7);
        _queue.Ask("store", 7);
        _queue.Ask("well", 7);
        Assert.Equal("hut store well", All());
    }

    [Fact]
    public void The_newest_menu_comes_first_and_the_prepared_photos_last()
    {
        _queue.Ask("temple", PhotoOrder<string>.Never);
        _queue.Ask("hut", 7);
        _queue.Ask("person", 9);
        Assert.Equal("person hut temple", All());
    }

    [Fact]
    public void A_prepared_photo_goes_ahead_when_the_player_needs_it()
    {
        _queue.Ask("temple", PhotoOrder<string>.Never);
        _queue.Ask("market", PhotoOrder<string>.Never);
        _queue.Ask("market", 3);
        _queue.Ask("market", PhotoOrder<string>.Never);
        Assert.Equal("market temple", All());
    }

    [Fact]
    public void A_photo_waits_only_once()
    {
        _queue.Ask("hut", 7);
        _queue.Ask("hut", 8);
        Assert.Equal(1, _queue.Count);
        Assert.Equal("hut", All());
        Assert.False(_queue.TryPeek(out _));
    }

    [Fact]
    public void Only_a_photo_that_the_screen_shows_is_asked()
    {
        var order = new PhotoOrder<string>();
        order.Ask("hut", PhotoOrder<string>.Never);
        Assert.False(order.IsAsked);

        order.Ask("wood", 1);
        Assert.True(order.IsAsked);

        order.Take("wood");
        Assert.False(order.IsAsked);
    }
}
