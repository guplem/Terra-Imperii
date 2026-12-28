using Terra.Play.Maps;
using Terra.Play.Maps.Drawing;
using Terra.Play.Words;
using Terra.Sim.Terrain;
using Xunit;

namespace Terra.Play.Tests;

public sealed class MapTests
{
    [Fact]
    public void The_home_of_rome_is_the_first_real_place()
    {
        Assert.Equal("latium", RealPlaces.Names[0]);
        Assert.Equal(NewGame.Maps.Order(), RealPlaces.Names.Order());
    }

    // A new map needs its two texts, and `bun run maps` makes its pictures.
    [Fact]
    public void Each_real_place_has_its_pictures_and_its_words()
    {
        foreach (var name in RealPlaces.Names)
        {
            Assert.All(RealPlaces.Styles.SelectMany(style => (byte[][])[RealPlaces.MapOf(name, style), RealPlaces.PictureOf(name, style)]), file => Assert.True(file.AsSpan().StartsWith("RIFF"u8), $"{name} has no picture. Run: bun run maps --pictures"));
            Assert.All(Texts.Languages, language => Assert.All((string[])[$"place.{name}", $"place.{name}.help"], key => Assert.True(Texts.Load(language).Has(key), key)));
        }
        Assert.Empty(RealPlaces.PictureOf("atlantis", MapStyle.Atlas));
        Assert.Empty(RealPlaces.MapOf("atlantis", MapStyle.Atlas));
    }

    // It stands on one row, also with very large letters on the smallest page.
    [Fact]
    public void Each_real_place_says_in_one_short_line_why_it_is_famous()
    {
        const int Longest = 45;
        foreach (var texts in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(RealPlaces.Names, name =>
            {
                Assert.True(texts.Has($"place.{name}.famous"), $"{name} needs place.{name}.famous");
                var line = texts[$"place.{name}.famous"];
                Assert.InRange(line.Split(' ').Length, 4, 8);
                Assert.InRange(line.Length, 1, Longest);
                Assert.False(line.EndsWith('.'), line);
            });
            Assert.Contains("Rom", texts["place.latium.famous"], StringComparison.Ordinal);
            // A new land has no story.
            Assert.False(texts.Has("place.new.famous"));
        }
    }

    [Fact, Trait("Time", "Long")]
    public void Each_real_place_has_its_own_ground_and_a_new_land_has_the_usual_one()
    {
        LandCharacter Of(string name) => LandCharacter.Of(NewGame.Create(GameChoices.At(name), []).All<Land>()[0].Component);
        var all = RealPlaces.Names.Select(Of).ToList();
        Assert.Equal(all.Count, all.Append(LandCharacter.New).Distinct().Count() - 1);
        Assert.Same(LandCharacter.New, LandCharacter.Of(NewGame.Create(GameChoices.Land(12), []).All<Land>()[0].Component));
        // Behind the green beside the Nile, the land is dry.
        var (nile, tiber) = (all[RealPlaces.Names.ToList().IndexOf("alexandria")], all[0]);
        Assert.Equal(1, nile.Growth(1));
        Assert.True(nile.Growth(0.5f) < tiber.Growth(0.5f) - 0.2f);
    }

    // Calm colors: the ground carries the picture, and does not shout. The old green had 72 percent.
    [Fact, Trait("Time", "Long")]
    public void No_ground_has_a_loud_color()
    {
        foreach (var look in RealPlaces.Names.Select(name => LandCharacter.Of(NewGame.Create(GameChoices.At(name), []).All<Land>()[0].Component)))
        {
            Assert.All((Tint[])[look.Lush, look.Meadow, look.Dry, look.Earth, look.Rock], color =>
            {
                var (high, low) = (Math.Max(color.Red, Math.Max(color.Green, color.Blue)), Math.Min(color.Red, Math.Min(color.Green, color.Blue)));
                Assert.InRange((high - low) / (double)high, 0, 0.55);
            });
        }
    }
}
