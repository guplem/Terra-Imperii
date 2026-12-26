using Terra.Play.Build;
using Xunit;

namespace Terra.Play.Tests.Build;

public sealed class SteadyShareTests
{
    private const float Frame = 1 / 60f;

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void The_builders_keep_an_even_speed_between_the_ticks_of_the_rules(int speed)
    {
        const float workInTick = 1 / 900f;
        var share = new SteadyShare(0);
        List<float> made = [];
        for (var frame = 0; frame < 240; frame++)
        {
            var before = share.Value;
            share.Follow((int)(frame * Frame * 10 * speed) * workInTick, Frame * speed);
            made.Add(share.Value - before);
        }
        var later = made.Skip(120).ToArray();
        Assert.True(later.Min() > 0.85f * later.Max(), $"{later.Min() / later.Max():F2}");
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void It_ends_exactly_where_the_rules_are(float from, float to)
    {
        var share = new SteadyShare(from);
        for (var i = 0; i < 180; i++)
        {
            share.Follow(to, Frame);
        }
        Assert.Equal(to, share.Value);
    }
}
