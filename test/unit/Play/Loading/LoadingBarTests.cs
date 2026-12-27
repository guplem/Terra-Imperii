using Terra.Play.Loading;
using Xunit;

namespace Terra.Play.Tests.Loading;

/// <summary>The bar tells the truth: it learns from the last time, it never goes back, and it is full only at the end.</summary>
public sealed class LoadingBarTests
{
    [Fact]
    public void It_never_goes_back_and_is_full_only_at_the_end()
    {
        var bar = new LoadingBar("");
        var last = 0.0;
        foreach (var part in LoadingBar.Parts)
        {
            bar.Enter(part);
            for (var i = 0; i < 400; i++)
            {
                bar.Pass(0.05);
                Assert.InRange(bar.Share, last, 0.999);
                last = bar.Share;
            }
        }
        bar.End();
        Assert.Equal(1, bar.Share);
    }

    [Fact]
    public void The_next_time_it_moves_evenly()
    {
        // The rules take nearly all the time on this computer.
        var first = new LoadingBar("");
        Play(first, part => part == LoadingBar.Parts[0] ? 9 : 0.25);
        var second = new LoadingBar(first.Memory);
        second.Enter(LoadingBar.Parts[0]);
        second.Pass(4.5);

        var whole = 9 + (0.25 * (LoadingBar.Parts.Count - 1));
        Assert.InRange(second.Share, (4.5 / whole) - 0.05, (4.5 / whole) + 0.05);
    }

    [Fact]
    public void A_damaged_memory_is_the_same_as_none()
    {
        foreach (var memory in (string[])["rules", "rules=x", "rules=-4 land=NaN", "=;", "rules=1e300"])
        {
            var bar = new LoadingBar(memory);
            bar.Enter(LoadingBar.Parts[0]);
            bar.Pass(1);
            var none = new LoadingBar("");
            none.Enter(LoadingBar.Parts[0]);
            none.Pass(1);
            Assert.Equal(none.Share, bar.Share);
        }
    }

    [Fact]
    public void An_earlier_part_or_a_missing_one_does_not_disturb_it()
    {
        var bar = new LoadingBar("");
        bar.Enter(LoadingBar.Parts[2]);
        var share = bar.Share;
        bar.Enter(LoadingBar.Parts[0]);
        Assert.Equal(share, bar.Share);
        bar.Enter("nothing");
        Assert.Equal(share, bar.Share);
    }

    [Fact]
    public void A_part_that_did_not_come_keeps_its_time()
    {
        var bar = new LoadingBar("rules=2.00 old=0.50 land=2.00 city=2.00 picture=2.00");
        bar.Enter(LoadingBar.Rules);
        bar.Pass(2);
        bar.Enter(LoadingBar.Land);
        bar.Pass(2);
        Assert.Contains("old=0.50", bar.Memory);
    }

    private static void Play(LoadingBar bar, Func<string, double> seconds)
    {
        foreach (var part in LoadingBar.Parts)
        {
            bar.Enter(part);
            bar.Pass(seconds(part));
        }
        bar.End();
    }
}
