using Terra.Play.Reports;
using Terra.Play.Saves;
using Terra.Sim.Buildings;
using Terra.Sim.Cheats;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Xunit;

namespace Terra.Play.Tests;

public sealed class ReportTests
{
    private static readonly Report Bug = new(true, "The well is dry", "Nobody gets water & food", "Build a well");

    private static Dictionary<string, string> Fields(string link) => link.Split('?')[1].Split('&')
        .Select(field => field.Split('=')).ToDictionary(field => field[0], field => Uri.UnescapeDataString(field[1]));

    [Fact]
    public void A_fault_opens_its_form_with_all_answers_and_a_closed_part()
    {
        var link = ReportLink.Of(Bug, [new("Last actions", ["00:01 CancelSite 7"]), new("Errors", [])]);
        var fields = Fields(link);
        Assert.StartsWith("https://github.com/guplem/Terra-Imperii/issues/new?", link, StringComparison.Ordinal);
        Assert.Equal("bug.yml", fields["template"]);
        Assert.Equal("Bug: The well is dry", fields["title"]);
        Assert.Equal("Nobody gets water & food", fields["what"]);
        Assert.Equal("Build a well", fields["steps"]);
        Assert.StartsWith("<details>", fields["details"], StringComparison.Ordinal);
        Assert.EndsWith("</details>", fields["details"], StringComparison.Ordinal);
        Assert.Contains("Last actions:\n00:01 CancelSite 7", fields["details"], StringComparison.Ordinal);
        Assert.DoesNotContain("Errors", fields["details"], StringComparison.Ordinal);
    }

    [Fact]
    public void An_idea_has_its_own_form_and_no_steps()
    {
        var fields = Fields(ReportLink.Of(Bug with { IsBug = false }, []));
        Assert.Equal("idea.yml", fields["template"]);
        Assert.Equal("Improvement: The well is dry", fields["title"]);
        Assert.False(fields.ContainsKey("steps"));
        Assert.False(fields.ContainsKey("details"));
    }

    [Fact]
    public void A_long_report_keeps_the_words_of_the_player_and_the_newest_lines()
    {
        var words = new string('ñ', Report.LongestText);
        var link = ReportLink.Of(
            new(true, "x", words),
            [
                new("Game", ["v1.2.3", .. Enumerable.Range(0, 500).Select(number => $"fact {number}.")]),
                new("Last actions", [.. Enumerable.Range(0, 500).Select(number => $"line {number}.")], true),
            ]);
        Assert.InRange(link.Length, ReportLink.Longest - 100, ReportLink.Longest);
        var fields = Fields(link);
        Assert.Equal(words, fields["what"]);
        Assert.Contains("v1.2.3", fields["details"], StringComparison.Ordinal);
        Assert.Contains("line 499.", fields["details"], StringComparison.Ordinal);
        Assert.DoesNotContain("line 0.", fields["details"], StringComparison.Ordinal);
        Assert.Contains("fact 0.", fields["details"], StringComparison.Ordinal);
        Assert.DoesNotContain("fact 499.", fields["details"], StringComparison.Ordinal);
    }

    [Fact]
    public void The_details_have_no_path_and_cannot_open_the_closed_part()
    {
        var details = Fields(ReportLink.Of(Bug, [new("Errors", ["in /home/livia/game.cs", @"in C:\Users\Livia\game.cs", "in C:/Users/Livia Drusa/game.cs", "access to '/home/livia/x y' denied", "(/Users/livia/a)", "path=/home/livia/x", "see https://godotengine.org, people 6/6", "```"])]))["details"];
        Assert.DoesNotContain("livia", details, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Drusa", details, StringComparison.Ordinal);
        Assert.Contains("https://godotengine.org, people 6/6", details, StringComparison.Ordinal);
        Assert.Equal(3, details.Split("```").Length);
    }

    [Fact]
    public void An_alphabet_with_long_signs_still_fits()
    {
        var words = new string('水', Report.LongestText);
        Assert.InRange(ReportLink.Of(new(true, words[..Report.LongestTitle], words, words), []).Length, 4000, ReportLink.Longest);
    }

    [Fact]
    public void A_small_page_leads_to_a_long_address()
    {
        var door = ReportLink.Door("https://x.org/?a=1&b=%22");
        Assert.Contains("content=\"0;url=https://x.org/?a=1&amp;b=%22\"", door, StringComparison.Ordinal);
    }

    [Fact]
    public void A_report_needs_a_title_and_some_words()
    {
        Assert.True(Bug.IsReady);
        Assert.False((Bug with { Title = " " }).IsReady);
        Assert.False((Bug with { What = "" }).IsReady);
    }

    [Fact]
    public void The_log_joins_what_repeats_and_forgets_the_oldest()
    {
        var now = 0d;
        var log = new ActionLog(() => now, 3);
        log.Add("Perform");
        now = 63;
        log.Add("Perform");
        Assert.Equal(["01:03 Perform (2 times)"], log.Lines);
        log.Add("menu.save");
        log.Add("menu.load");
        log.Add("menu.back");
        Assert.Equal(["01:03 menu.save", "01:03 menu.load", "01:03 menu.back"], log.Lines);
    }

    [Fact]
    public void An_order_says_its_numbers_and_never_a_name()
    {
        Assert.Equal(("PlaceBuilding", "Well, 20, 31, 1"), OrderLine.Of(new PlaceBuilding(BuildingType.Well, 20, 31, 1)));
        Assert.DoesNotContain("Livia", OrderLine.Of(new Cheat(default(CheatKind), "Livia")).Text, StringComparison.Ordinal);
        Assert.Equal(("AddStep", "CancelSite(7)"), OrderLine.Of(new AddStep(new CancelSite(7))));
    }

    [Fact]
    public void The_saves_say_their_state_and_no_name()
    {
        var header = new SaveHeader { Format = 4, Version = "0.9.1", Imperium = "Livia", People = 34, Played = 3600, Land = "4711", Civilization = "Rome" };
        var lines = SaveLines.Of([new("/home/livia/own-1.terra", SaveKind.Own, header, [], null), new("x", SaveKind.Auto, null, [], SaveProblem.Damaged)]);
        Assert.Equal("2 saves, 1 with a problem", lines[0]);
        Assert.Equal("Own: v0.9.1, format 4, 34 people, 60 min played, land 4711, Rome, 1970-01-01 00:00 UTC", lines[1]);
        Assert.Equal("Auto, Damaged", lines[2]);
        Assert.DoesNotContain(lines, line => line.Contains("ivia", StringComparison.Ordinal));
    }
}
