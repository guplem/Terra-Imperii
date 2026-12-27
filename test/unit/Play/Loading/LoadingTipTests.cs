using Terra.Play.Loading;
using Terra.Play.Words;
using Xunit;

namespace Terra.Play.Tests.Loading;

/// <summary>The curtain shows one short fact, and never the same one two times in a row.</summary>
public sealed class LoadingTipTests
{
    [Fact]
    public void No_tip_comes_two_times_in_a_row_and_each_one_comes()
    {
        HashSet<string> seen = [];
        var last = "";
        for (var i = 0; i < 2000; i++)
        {
            var next = LoadingTips.Next(last, Random.Shared.Next());
            Assert.NotEqual(last, next);
            seen.Add(last = next);
        }
        Assert.Equal(LoadingTips.All.Order(), seen.Order());
        Assert.InRange(LoadingTips.All.Count, 20, 60);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("es")]
    public void Each_tip_is_short_enough_for_two_lines(string language)
    {
        var texts = Texts.Load(language);
        foreach (var tip in LoadingTips.All)
        {
            var words = texts[LoadingTips.Key(tip)];
            Assert.InRange(words.Length, 20, 150);
            Assert.DoesNotContain("[", words, StringComparison.Ordinal);
        }
    }
}
