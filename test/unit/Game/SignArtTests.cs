using System.Xml.Linq;
using Terra.Game.History;
using Terra.Game.Interface;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>The drawings of the signs. A sign with no drawing would stop its panel.</summary>
public sealed class SignArtTests
{
    [Fact]
    public void Each_sign_has_a_drawing() =>
        Assert.Equal(Enum.GetValues<Sign>().Where(sign => sign != Sign.None).Order(), SignArt.All.Keys.Order());

    [Fact]
    public void Each_statistic_has_one_picture_of_its_own()
    {
        var pictures = StatisticKinds.All.Select(statistic => (StatisticSigns.GoodOf(statistic), StatisticSigns.Of(statistic))).ToArray();
        Assert.All(pictures, picture => Assert.True(picture.Item1 == Good.None != (picture.Item2 == Sign.None)));
        Assert.Equal(pictures.Length, pictures.Distinct().Count());
    }

    [Fact]
    public void Each_drawing_is_a_whole_picture_in_the_tones_of_its_sign()
    {
        // Money is a thing that is owned, so the coin alone is painted.
        foreach (var (sign, art) in SignArt.All.Where(drawing => drawing.Key != Sign.Coin))
        {
            var parts = XElement.Parse($"<svg>{art}</svg>").Descendants().ToList();
            var paints = parts.SelectMany(part => part.Attributes()).Where(paint => paint.Name.LocalName is "fill" or "stroke").Select(paint => paint.Value);

            // White and black belong to a mask.
            Assert.True(paints.All(paint => paint is "{a}" or "{b}" or "{c}" or "none" or "white" or "black"), $"{sign} has a color of its own");
            Assert.Contains("{a}", art, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_coin_has_its_own_colors_and_takes_no_tone_of_a_state()
    {
        var art = SignArt.All[Sign.Coin];
        XElement.Parse($"<svg>{art}</svg>");
        Assert.DoesNotContain("{", art, StringComparison.Ordinal);
    }
}
