using Terra.Play.Setup;
using Xunit;

namespace Terra.Play.Tests.Setup;

public sealed class MapCodeTests
{
    [Theory]
    [InlineData("4711", "4711")]
    [InlineData(" 4a7-1.1", "4711")]
    [InlineData("map", "")]
    public void A_code_has_only_digits(string written, string code) => Assert.Equal(code, MapCode.Digits(written));

    [Theory]
    [InlineData("4711", 4711ul)]
    [InlineData("", 12ul)]
    public void A_code_gives_its_map_and_an_empty_one_the_first_map(string code, ulong map) => Assert.Equal(map, MapCode.Of(code, 12));

    // A narrow range hits the same number often, so a repeat would show at once.
    [Fact]
    public void Another_map_is_never_the_one_of_now()
    {
        var chance = new Random(1);
        var map = 0ul;
        for (var i = 0; i < 2_000; i++)
        {
            var next = MapCode.Other(map, chance, 3);
            Assert.NotEqual(map, next);
            Assert.InRange(next, 1ul, 3ul);
            map = next;
        }
    }
}
