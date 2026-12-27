using Godot;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Updates;

namespace Terra.Game.Updates;

/// <summary>
/// Looks for a new version at the start and every few hours. The new version goes in its own folder,
/// and the launcher opens it the next time. The game that runs now never changes.
/// </summary>
public sealed partial class UpdateChecker : Node
{
    private const double HoursBetweenChecks = 4;
    private const double HealthySeconds = 45;

    // The install test signs its releases with its own key.
    private static string? TestKey => System.Environment.GetEnvironmentVariable("TERRA_UPDATE_TEST_KEY");

    private readonly CancellationTokenSource _closing = new();
    private InstalledVersions? _versions;

    // Each city is a new scene, but the game is the same.
    private static double _played;

    public override void _Ready()
    {
        GuideTaskBar();
        // Only an installed copy updates itself. The launcher sets this variable.
        if (System.Environment.GetEnvironmentVariable("TERRA_INSTALL_ROOT") is not { Length: > 0 } root)
        {
            SetProcess(false);
            return;
        }
        _versions = new InstalledVersions(root);
        _ = Task.Run(() => CheckForever(root, _versions, _closing.Token));
    }

    private static nint Window => (nint)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle);

    // An old pin starts the game with no launcher, so its folder can tell the install too.
    private static void GuideTaskBar()
    {
        if (!OperatingSystem.IsWindows()
            || (System.Environment.GetEnvironmentVariable("TERRA_INSTALL_ROOT") is { Length: > 0 } root ? root : TaskBar.RootOf(System.Environment.ProcessPath ?? "")) is not { } install)
        {
            return;
        }
        if (TaskBar.Guide(Window, install))
        {
            GD.Print("TASKBAR a pin opens the launcher");
        }
        _ = Task.Run(() => RepairPins(install));
    }

    private static void RepairPins(string install)
    {
        if (OperatingSystem.IsWindows() && TaskBar.RepairPins(install, TaskBar.PinFolder) > 0)
        {
            GD.Print("TASKBAR repaired");
        }
    }

    // A crash in the first seconds never reaches this line, so the launcher sees a bad start.
    public override void _Process(double delta)
    {
        _played += delta;
        if (_played >= HealthySeconds)
        {
            _versions?.MarkHealthy(Hud.Version);
            SetProcess(false);
        }
    }

    public override void _ExitTree()
    {
        // When only the city changes, nobody knows yet if this version can show it.
        if (!Session.IsChanging || Closing.HasBegun)
        {
            _versions?.MarkHealthy(Hud.Version);
            if (OperatingSystem.IsWindows() && Window != 0)
            {
                TaskBar.Forget(Window);
            }
        }
        _closing.Cancel();
    }

    private async Task CheckForever(string root, InstalledVersions versions, CancellationToken closing)
    {
        versions.RemoveOld(Hud.Version);
        RepairShortcut(root);
        while (!closing.IsCancellationRequested)
        {
            await CheckOnce(root, closing);
            if (Arguments.Value("quit-after-update-check") is not null)
            {
                Callable.From(() => Closing.Quit(GetTree())).CallDeferred();
                return;
            }
            await Task.Delay(TimeSpan.FromHours(HoursBetweenChecks), closing).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private static void RepairShortcut(string root)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }
        if (StartShortcut.Repair(root, StartShortcut.File))
        {
            GD.Print("SHORTCUT repaired");
        }
        // With the id of the window, the game and a pin from the Start menu are one button.
        TaskBar.Repair(root, StartShortcut.File);
    }

    private static async Task CheckOnce(string root, CancellationToken closing)
    {
        try
        {
            var found = await new ReleaseFeed(root, TestKey ?? ReleaseKey.Public).InstallNewest(Hud.Version, closing);
            GD.Print(found is null ? "UPDATE none" : $"UPDATE installed {found}");
        }
        catch (Exception error) when (!closing.IsCancellationRequested)
        {
            // No network, or a bad release. The game works without the update, and tries again later.
            GD.PushWarning($"The update failed: {error.Message}");
        }
        catch (OperationCanceledException)
        {
            // The game closes. The next start continues the download.
        }
    }
}
