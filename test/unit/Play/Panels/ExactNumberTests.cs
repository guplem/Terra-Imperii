using Terra.Play.Panels;
using Xunit;

namespace Terra.Play.Tests.Panels;

public sealed class ExactNumberTests
{
    [Theory]
    [InlineData("12", 12)]
    [InlineData("0", 0)]
    [InlineData(" 1x2 ", 12)]
    [InlineData("-5", 5)]
    [InlineData("4000", 35)]
    [InlineData("99999999999999", 35)]
    [InlineData("", null)]
    [InlineData("many", null)]
    public void A_written_number_is_never_wrong(string text, int? number) => Assert.Equal(number, ExactNumber.Of(text, 35));
}
