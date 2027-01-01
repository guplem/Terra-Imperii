using Godot;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Shell;
using Terra.Game.Updates;
using Terra.Updates;

namespace Terra.Game.Saves;

/// <summary>The new version: the small page that installs it, and the topic of the settings.</summary>
internal abstract partial class MenuLayer
{
    /// <summary>The game saves the city, closes and opens the new version.</summary>
    protected virtual void Restart() => Closing.Quit(GetTree(), last: UpdateChecker.OpenNewVersion);

    /// <summary>A click on the version: the new one, or the settings when there is none.</summary>
    protected void ShowVersion()
    {
        if (UpdateChecker.Desk is { State.Step: not UpdateStep.None })
        {
            ShowNewVersion();
            return;
        }
        ShowUpdates();
    }

    private void ShowNewVersion()
    {
        if (UpdateChecker.Desk is not { } desk || UpdateSight.Of(desk) is not { Step: not UpdateStep.None } state)
        {
            ShowUpdates();
            return;
        }
        var isReady = state.Step == UpdateStep.Ready;
        if (state.IsWanted && isReady)
        {
            // The page stays on the screen while the city goes to the disk.
            desk.Stop();
            Page(Texts["update.installs", state.Version], Words("update.opens"));
            Callable.From(Restart).CallDeferred();
            return;
        }
        var watch = new UpdateWatch(desk, state, state.IsWanted, () => Go(ShowNewVersion));
        if (state.IsWanted)
        {
            var stop = new StoneButton("menu.update.stop", Texts["update.stop"], desk.Stop, Style.Part, ButtonKind.Quiet) { IsFlush = true, IsAside = true };
            stop.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            // The last moment is short, and nobody can stop it.
            stop.Visible = state.Step != UpdateStep.Unpacks;
            Page(Texts["update.installs", state.Version], Words("update.wait"), watch, stop);
            return;
        }
        var install = Choice(isReady ? "menu.update.restart" : state.HasFailed ? "menu.try-again" : "menu.update.install", UpdateChecker.Install, Style.Head, true);
        install.Disabled = Together.IsOn;
        Page(
            Texts["update.title"],
            Style.Sentence(Texts["update.versions", state.Version, Hud.Version], PageWidth, Style.Lead),
            Words(Together.IsOn ? "update.together" : state.HasFailed ? "update.failed" : isReady ? "update.ready" : "update.help", state.HasFailed && !Together.IsOn),
            install,
            watch,
            Footer());
    }

    private static Label Words(string key, bool isBad = false) => Style.Sentence(Texts[key], PageWidth, Style.Body, isBad ? Style.Bad : Style.SoftInk);

    protected void ShowUpdates()
    {
        List<Control> parts =
        [
            Group(
                "update.automatic",
                $"update.{UpdateChecker.Automatic}.help",
                [.. Enum.GetValues<AutomaticUpdates>().Select(choice => Pick($"menu.update.{choice}", Texts[$"update.{choice}"], () => TakeAutomatic(choice), UpdateChecker.Automatic == choice, help: Texts[$"update.{choice}.help"]))]),
            Help($"update.{UpdateChecker.Automatic}.help"),
        ];
        if (UpdateChecker.Desk is { } desk)
        {
            var state = UpdateSight.Of(desk);
            var isNew = state.Step != UpdateStep.None;
            var news = isNew ? Texts["update.versions", state.Version, Hud.Version]
                : state.IsChecking ? Texts["update.looks"]
                : state.HasNoAnswer ? Texts["update.no-answer"]
                : state.HasChecked ? Texts["update.newest", Hud.Version] : Hud.NameWithVersion;
            var act = isNew ? Choice("menu.update.see", () => Go(ShowNewVersion), Style.Name) : Choice("menu.update.check", UpdateChecker.Check, Style.Name);
            act.Disabled = state.IsChecking;
            act.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            parts.AddRange([Style.Sentence(news, SettingsWidth, Style.Lead), act, new UpdateWatch(desk, state, false, () => Go(ShowUpdates))]);
        }
        SettingsPage("menu.updates", [.. parts]);
    }

    private void TakeAutomatic(AutomaticUpdates choice)
    {
        UpdateChecker.Automatic = choice;
        Go(ShowUpdates);
        Stay($"menu.update.{choice}");
    }
}
