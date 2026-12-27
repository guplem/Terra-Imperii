using Terra.Play.Benchmark;
using Terra.Play.Pictures;
using Terra.Play.Words;
using Xunit;

namespace Terra.Play.Tests;

public sealed class PictureTests
{
    [Fact]
    public void A_choice_is_the_same_after_a_restart()
    {
        Dictionary<string, string> file = [];
        foreach (var quality in Enum.GetValues<Quality>())
        {
            foreach (var limit in PictureChoice.Limits)
            {
                var choice = new PictureChoice(quality, limit == 30, limit, limit == 60);
                choice.Write((key, value) => file[key] = value);
                Assert.Equal(choice, PictureChoice.Read(key => file.GetValueOrDefault(key, "")));
            }
        }
    }

    [Theory]
    [InlineData("", "", "")]
    [InlineData("Ultra", "maybe", "45")]
    [InlineData("7", "1", "-30")]
    [InlineData("0,1", "yes", "99999999999")]
    public void A_broken_or_old_file_gives_the_defaults(string quality, string screen, string limit)
    {
        Dictionary<string, string> file = new() { ["quality"] = quality, ["screen"] = screen, ["limit"] = limit };
        Assert.Equal(new PictureChoice(), PictureChoice.Read(key => file.GetValueOrDefault(key, "")));
    }

    [Fact]
    public void One_bad_value_does_not_take_the_good_ones_away()
    {
        Dictionary<string, string> file = new() { ["quality"] = "low", ["screen"] = "?", ["limit"] = "30" };
        Assert.Equal(new PictureChoice(Quality.Low, true, 30), PictureChoice.Read(key => file.GetValueOrDefault(key, "")));
    }

    // Until version 0.57 the game wrote "off" also for a player who never chose a window.
    [Theory]
    [InlineData("on")]
    [InlineData("off")]
    public void The_first_start_after_an_old_version_is_in_full_screen(string old)
    {
        Dictionary<string, string> file = new() { ["full_screen"] = old };
        Assert.True(PictureChoice.Read(key => file.GetValueOrDefault(key, "")).IsFullScreen);
    }

    [Fact]
    public void Only_a_window_that_the_player_chose_is_in_the_file()
    {
        Assert.Equal("", Written(new PictureChoice().Lower(Quality.Medium)));
        Assert.Equal("window", Written(new PictureChoice(IsFullScreen: false)));

        static string Written(PictureChoice choice)
        {
            Dictionary<string, string> file = [];
            choice.Write((key, value) => file[key] = value);
            return file["screen"];
        }
    }

    [Theory]
    [InlineData(new string[0], true)]
    [InlineData(new[] { "--language=es", "--saves=C:/games" }, true)]
    [InlineData(new[] { "--robot=a.txt" }, false)]
    [InlineData(new[] { "--capture=a.png", "--language=es" }, false)]
    [InlineData(new[] { "--benchmark=1" }, false)]
    [InlineData(new[] { "--menu=1", "--robot=a.txt" }, false)]
    public void Only_the_game_of_the_player_reads_what_the_player_chose(string[] options, bool reads) =>
        Assert.Equal(reads, PictureChoice.IsOfPlayer(options));

    [Fact]
    public void Each_quality_costs_less_than_the_one_before()
    {
        var all = Enum.GetValues<Quality>().Select(PictureDetails.Of).ToList();
        foreach (var (more, less) in all.Zip(all.Skip(1)))
        {
            Assert.True(less.Pixels < more.Pixels);
            Assert.True(less.ShadowReach <= more.ShadowReach);
            Assert.True(less.PlantReach < more.PlantReach && less.Grass < more.Grass);
        }
        // The mirror of the bank and the lines of the flow read many pictures for each pixel.
        Assert.Equal([true, true, false], all.Select(details => details.HasLivingWater));
        Assert.Equal((1, 1, 1), (all[0].ShadowReach, all[0].PlantReach, all[0].Grass));
    }

    [Theory]
    [InlineData(29.4, Quality.High, Quality.Medium)]
    [InlineData(12, Quality.Medium, Quality.Low)]
    [InlineData(12, Quality.Low, null)]
    [InlineData(29.6, Quality.High, null)]
    [InlineData(80, Quality.Medium, null)]
    public void A_slow_result_offers_the_next_lower_quality(double fps, Quality quality, Quality? offer) =>
        Assert.Equal(offer, FrameLog.LowerFor(fps, quality));

    private static Quality? Watch(double fps, double seconds, PictureChoice choice)
    {
        var watch = new SpeedWatch();
        for (var passed = 0.0; passed < seconds; passed += 1 / fps)
        {
            if (watch.Add(1 / fps, choice) is { } lower)
            {
                return lower;
            }
        }
        return null;
    }

    [Theory]
    [InlineData(20, Quality.High, Quality.Medium)]
    [InlineData(26, Quality.Medium, Quality.Low)]
    [InlineData(29.97, Quality.High, null)]
    [InlineData(28, Quality.High, null)]
    [InlineData(12, Quality.Low, null)]
    [InlineData(33, Quality.High, null)]
    public void The_game_lowers_the_quality_by_itself_when_it_is_slow(double fps, Quality quality, Quality? lower) =>
        Assert.Equal(lower, Watch(fps, 60, new(quality)));

    [Fact]
    public void The_game_never_changes_a_quality_that_the_player_chose() =>
        Assert.Null(Watch(12, 60, new(Quality.High, IsChosen: true)));

    [Fact]
    public void A_limit_of_30_is_not_a_slow_computer() => Assert.Null(Watch(29.5, 60, new(Limit: 30)));

    private static PictureChoice Restart(PictureChoice choice)
    {
        Dictionary<string, string> file = [];
        choice.Write((key, value) => file[key] = value);
        return PictureChoice.Read(key => file.GetValueOrDefault(key, ""));
    }

    [Fact]
    public void One_slow_start_lowers_the_quality_only_until_the_game_closes()
    {
        var slow = new PictureChoice().Lower(Quality.Medium);
        Assert.Equal(Quality.Medium, slow.Shown);

        // Another choice of the player must not save the lower quality.
        var next = Restart(slow with { Limit = 60 });
        Assert.Equal((Quality.High, 60), (next.Shown, next.Limit));

        // A good start between two slow ones begins the count again.
        var later = Restart(Restart(next).Lower(Quality.Medium));
        Assert.Equal(Quality.High, later.Shown);
    }

    [Fact]
    public void Two_slow_starts_one_after_another_keep_the_quality_that_both_needed()
    {
        var second = Restart(new PictureChoice().Lower(Quality.Medium)).Lower(Quality.Medium);
        Assert.Equal(Quality.Medium, Restart(second).Shown);

        // Only the second start needed the lowest one.
        Assert.Equal(Quality.Medium, Restart(second.Lower(Quality.Low)).Shown);
        Assert.Equal(Quality.Low, Restart(Restart(second.Lower(Quality.Low)).Lower(Quality.Low)).Shown);
    }

    [Fact]
    public void The_choice_of_the_player_wins_over_a_slow_start()
    {
        var choice = new PictureChoice().Lower(Quality.Low).Choose(Quality.High);
        Assert.Equal((Quality.High, true), (choice.Shown, choice.IsChosen));
        Assert.Equal(choice, Restart(choice));
    }

    [Fact]
    public void A_short_slow_time_is_no_reason_to_change()
    {
        var watch = new SpeedWatch();
        var choice = new PictureChoice();
        for (var i = 0; i < 100_000; i++)
        {
            // Each minute, the computer is slow for some seconds. Once it stops for a long moment, as when a city opens.
            var isSlow = i % 3600 < 200;
            Assert.Null(watch.Add(i % 3600 == 300 ? 9 : isSlow ? 1 / 15.0 : 1 / 60.0, choice));
        }
    }

    [Fact]
    public void Each_choice_has_its_words()
    {
        foreach (var language in Texts.Languages.Select(Texts.Load))
        {
            Assert.All(Enum.GetValues<Quality>(), quality => Assert.True(language.Has($"quality.{quality}") && language.Has($"quality.{quality}.help")));
            Assert.All(PictureChoice.Limits, limit => Assert.True(language.Has($"limit.{limit}")));
        }
    }
}
