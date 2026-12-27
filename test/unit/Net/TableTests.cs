using Xunit;
using Xunit.Sdk;

namespace Terra.Net.Tests;

// The table gives every other test its time. When a busy computer changes that time, a good test fails.
public sealed class TableTests
{
    [Fact]
    public void A_city_arrives_at_the_same_time_on_a_fast_and_on_a_busy_computer()
    {
        static double Arrival(int millisecondsMore)
        {
            using var table = new Table();
            table.Work.MillisecondsMore = millisecondsMore;
            table.Join();
            table.Until(() => table.Guests[0].Clock is not null);
            return table.Time.Seconds;
        }
        Assert.Equal(Arrival(0), Arrival(400));
    }

    [Fact]
    public void A_table_that_stands_still_says_what_it_waits_for()
    {
        using var table = new Table();
        table.Sit().IsStuck = true;
        var error = Assert.ThrowsAny<XunitException>(() => table.Until(() => table.Guests[0].World.Now > 500, 5));
        Assert.Contains("table.Guests[0].World.Now > 500", error.Message, StringComparison.Ordinal);
        Assert.Contains("Marcus is at tick", error.Message, StringComparison.Ordinal);
    }
}
