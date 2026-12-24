using Godot;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Shell;
using Terra.Play.Pictures;

namespace Terra.Game.Saves;

/// <summary>The page of the picture settings. Each choice shows at once in the city behind it.</summary>
internal abstract partial class MenuLayer
{
    protected void ShowPicture()
    {
        var now = Picture.Choice;
        SettingsPage("menu.picture",
        [
            Group("picture.quality", Helps(now.Shown), [.. Enum.GetValues<Quality>().Select(quality => Pick($"quality.{quality}", now.Choose(quality), now.Shown == quality))]),
            Group("picture.screen", Help("picture.screen.help"), Pick("screen.window", now with { IsFullScreen = false }, !now.IsFullScreen), Pick("screen.full", now with { IsFullScreen = true }, now.IsFullScreen)),
            Group("picture.limit", Help("picture.limit.help"), [.. PictureChoice.Limits.Select(limit => Pick($"limit.{limit}", now with { Limit = limit }, now.Limit == limit))]),
            Style.Column(5, Test(), Help("menu.benchmark.help")),
        ]);
    }

    private StoneButton Test()
    {
        var test = Choice("menu.benchmark", TestSpeed, Style.Name);
        test.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return test;
    }

    private void TestSpeed()
    {
        if (Together.IsOn)
        {
            // The test needs another city, and that would close this one for the other players.
            Say(Texts["together.no-trip"]);
            return;
        }
        Leave(Session.ForTrip);
    }

    private StoneButton Pick(string key, PictureChoice choice, bool isNow) => Pick(key, Texts[key], () => Take(key, choice), isNow);

    private void Take(string key, PictureChoice choice)
    {
        Picture.Change(choice);
        Go(ShowPicture);
        Stay(key);
    }

    // All helps are in the same place and only one is visible, so the page never changes its height under the mouse.
    private MarginContainer Helps(Quality shown)
    {
        var place = Style.Quiet(new MarginContainer());
        foreach (var quality in Enum.GetValues<Quality>())
        {
            var help = Help($"quality.{quality}.help");
            help.SelfModulate = quality == shown ? Colors.White : Colors.Transparent;
            help.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            place.AddChild(help);
        }
        return place;
    }
}
