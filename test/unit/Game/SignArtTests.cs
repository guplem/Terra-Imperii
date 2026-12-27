using System.Xml.Linq;
using Terra.Game.Interface;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The drawings of the signs. A sign with no drawing would stop its panel.</summary>
public sealed class SignArtTests
{
    [Fact]
    public void Each_sign_has_a_drawing() =>
        Assert.Equal(Enum.GetValues<Sign>().Where(sign => sign != Sign.None).Order(), SignArt.All.Keys.Order());

    [Fact]
    public void Each_drawing_is_a_whole_picture_in_the_tones_of_its_sign()
    {
        foreach (var (sign, art) in SignArt.All)
        {
            var parts = XElement.Parse($"<svg>{art}</svg>").Descendants().ToList();
            var paints = parts.SelectMany(part => part.Attributes()).Where(paint => paint.Name.LocalName is "fill" or "stroke").Select(paint => paint.Value);

            // White and black belong to a mask.
            Assert.True(paints.All(paint => paint is "{a}" or "{b}" or "{c}" or "none" or "white" or "black"), $"{sign} has a color of its own");
            Assert.Contains("{a}", art, StringComparison.Ordinal);
        }
    }
}
