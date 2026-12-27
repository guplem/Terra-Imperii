using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class MusicOrderTests
{
    private const double Noon = 12;
    private static readonly string[] Pieces = ["theme", "morning", "work", "evening"];

    private static MusicOrder Order(int seed) => new(Pieces, new Random(seed).NextDouble);

    [Fact]
    public void Each_piece_plays_once_before_one_comes_again_and_never_two_times_in_a_row()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var order = Order(seed);
            var played = Enumerable.Range(0, 40).Select(piece => order.Next(piece * 5 % 24)).ToList();
            Assert.All(played.Chunk(Pieces.Length), bag => Assert.Equal(Pieces.Order(), bag.Order()));
            Assert.All(played.Zip(played.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        }
    }

    [Fact]
    public void Two_hours_of_play_do_not_have_the_same_order()
    {
        // About 20 pieces fit in an hour, also with no rest.
        var hours = Enumerable.Range(0, 100).Select(seed => Order(seed)).Select(order => string.Join(' ', Enumerable.Range(0, 20).Select(_ => order.Next(Noon))));
        Assert.Equal(100, hours.Distinct().Count());
    }

    [Theory]
    [InlineData("morning", 8, 20)]
    [InlineData("evening", 20, 8)]
    public void A_piece_prefers_its_time_of_the_day(string piece, double itsHour, double otherHour)
    {
        int First(double hour) => Enumerable.Range(0, 400).Count(seed => Order(seed).Next(hour) == piece);
        Assert.InRange(First(itsHour), 160, 360);
        Assert.InRange(First(otherHour), 1, 60);
    }

    [Fact]
    public void The_theme_opens_the_start_menu_and_never_a_city()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            Assert.Equal("theme", Order(seed).Open(Noon, isMenu: true));
            for (var before = 0; before < 9; before++)
            {
                var order = Order(seed);
                var last = Enumerable.Range(0, before).Select(_ => order.Next(Noon)).LastOrDefault();
                var first = order.Open(Noon, isMenu: false);
                Assert.NotEqual("theme", first);
                Assert.NotEqual(last, first);
                Assert.NotEqual(first, order.Next(Noon));
            }
        }
    }

    [Fact]
    public void The_theme_of_the_menu_counts_as_a_piece_of_the_bag()
    {
        for (var seed = 0; seed < 200; seed++)
        {
            var order = Order(seed);
            string[] bag = [order.Open(Noon, isMenu: true), order.Next(Noon), order.Next(Noon), order.Next(Noon)];
            Assert.Equal(Pieces.Order(), bag.Order());
        }
    }

    [Fact]
    public void A_piece_that_nobody_heard_goes_back_in_the_bag()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var order = Order(seed);
            order.Next(Noon);
            order.Next(Noon);
            order.TakeBack();
            string[] rest = [order.Next(Noon), order.Next(Noon), order.Next(Noon)];
            Assert.Equal(3, rest.Distinct().Count());
        }
    }

    [Fact]
    public void The_menu_does_not_play_the_theme_two_times_in_a_row()
    {
        var order = Order(1);
        order.Open(Noon, isMenu: true);
        Assert.NotEqual("theme", order.Open(Noon, isMenu: true));
    }
}
