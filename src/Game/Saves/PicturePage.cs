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
            Group("picture.quality", $"quality.{now.Shown}.help", [.. Enum.GetValues<Quality>().Select(quality => Pick($"quality.{quality}", now.Choose(quality), now.Shown == quality, Texts[$"quality.{quality}.help"]))]),
            Group("picture.screen", "picture.screen.help", Pick("screen.window", now with { IsFullScreen = false }, !now.IsFullScreen, Texts["picture.screen.help"]), Pick("screen.full", now with { IsFullScreen = true }, now.IsFullScreen, Texts["picture.screen.help"])),
            Group("picture.limit", "picture.limit.help", [.. PictureChoice.Limits.Select(limit => Pick($"limit.{limit}", now with { Limit = limit }, now.Limit == limit, Texts["picture.limit.help"]))]),
            Test(),
        ]);
    }

    // The open page must show what the key changed.
    private void ShowSwitch()
    {
        if (IsOpen && _middle.FindChildren("*", owned: false).OfType<Button>().Any(button => RobotName(button) == "screen.full"))
        {
            Go(_page);
        }
    }

    private StoneButton Test()
    {
        var test = Choice("menu.benchmark", TestSpeed, Style.Name);
        test.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return ChoiceStrip.Explain(test, () => new(test.Text, Texts["menu.benchmark.help"]));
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

    private StoneButton Pick(string key, PictureChoice choice, bool isNow, string help = "") => Pick(key, Texts[key], () => Take(key, choice), isNow, help: help);

    private void Take(string key, PictureChoice choice)
    {
        Picture.Change(choice);
        Go(ShowPicture);
        Stay(key);
    }
}
