using System.ComponentModel;
using System.Diagnostics;
using Godot;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Updates;

namespace Terra.Game.Updates;

/// <summary>
/// Looks for a new version at the start, every few hours, and when the player asks. The new version goes in its own folder,
/// and the launcher opens it the next time. The game that runs now never changes. <see cref="Desk"/> decides what comes alone.
/// </summary>
public sealed partial class UpdateChecker : Node
{
    private const double HoursBetweenChecks = 4;
    private const double HealthySeconds = 45;

    // The install test signs its releases with its own key.
    private static string? TestKey => System.Environment.GetEnvironmentVariable("TERRA_UPDATE_TEST_KEY");

    private const string Section = "updates";
    private const string AutomaticKey = "automatic";

    // A download goes on when the player opens another city, so all of this outlives the scene.
    private static readonly CancellationTokenSource _closing = new();
    private static bool _hasBegun;
    private InstalledVersions? _versions;

    /// <summary>Null in a copy that nobody installed, such as the one of a developer.</summary>
    public static UpdateDesk? Desk { get; } = DeskOf();

    /// <summary>What the game downloads by itself.</summary>
    public static AutomaticUpdates Automatic
    {
        get => Enum.TryParse<AutomaticUpdates>(Settings.Text(Section, AutomaticKey), out var choice) ? choice : AutomaticUpdates.All;
        set
        {
            Settings.Set(Section, AutomaticKey, value.ToString());
            if (Desk is not null)
            {
                Desk.Automatic = value;
            }
        }
    }

    public static void Check() => _ = Task.Run(() => CheckOnce(_closing.Token));

    /// <summary>The player wants the new version now. <see cref="UpdateDesk.State"/> says how far it is.</summary>
    public static void Install() => _ = Desk?.Install(_closing.Token);

    /// <summary>Starts the launcher, which opens the newest version with the same options. Call it when this game ends.</summary>
    public static void OpenNewVersion()
    {
        if (Root is not { } root)
        {
            return;
        }
        var start = new ProcessStartInfo(Path.Combine(root, ReleaseFeed.LauncherProgram)) { UseShellExecute = false };
        foreach (var argument in System.Environment.GetCommandLineArgs().Skip(1))
        {
            start.ArgumentList.Add(argument);
        }
        try
        {
            using var launcher = Process.Start(start);
            GD.Print("UPDATE restart");
        }
        catch (Win32Exception error)
        {
            // The new version is there, and the next start by hand opens it.
            GD.PushError($"The new version did not open: {error.Message}");
        }
    }

    // Only an installed copy updates itself. The launcher sets this variable.
    private static string? Root => System.Environment.GetEnvironmentVariable("TERRA_INSTALL_ROOT") is { Length: > 0 } root ? root : null;

    private static UpdateDesk? DeskOf()
    {
        if (Arguments.Value("update") is { } version)
        {
            return new(new PretendReleases(version, Arguments.Value("update-fails") is not null), Hud.Version) { Automatic = AutomaticUpdates.Off };
        }
        return Root is { } root ? new(new ReleaseFeed(root, TestKey ?? ReleaseKey.Public, Hud.Version), Hud.Version) { Automatic = Automatic } : null;
    }

    // Each city is a new scene, but the game is the same.
    private static double _played;

    public override void _Ready()
    {
        GuideTaskBar();
        _versions = Root is { } root ? new(root) : null;
        SetProcess(_versions is not null);
        if (Desk is not null && !_hasBegun)
        {
            _hasBegun = true;
            _ = Task.Run(() => CheckForever(_closing.Token));
        }
    }

    private static nint Window => (nint)DisplayServer.WindowGetNativeHandle(DisplayServer.HandleType.WindowHandle);

    // An old pin starts the game with no launcher, so its folder can tell the install too.
    private static void GuideTaskBar()
    {
        if (!OperatingSystem.IsWindows()
            || (Root ?? TaskBar.RootOf(System.Environment.ProcessPath ?? "")) is not { } install)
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
            _closing.Cancel();
        }
    }

    private static async Task CheckForever(CancellationToken closing)
    {
        if (Root is { } root)
        {
            new InstalledVersions(root).RemoveOld(Hud.Version);
            RepairShortcut(root);
        }
        while (!closing.IsCancellationRequested)
        {
            await CheckOnce(closing);
            if (Arguments.Value("quit-after-update-check") is { } how)
            {
                await QuitAfterCheck(how, closing);
                return;
            }
            await Task.Delay(TimeSpan.FromHours(HoursBetweenChecks), closing).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    // The test of the install. With `install`, it does what a click of the player does.
    private static async Task QuitAfterCheck(string how, CancellationToken closing)
    {
        Action? last = null;
        if (how == "install" && Desk is { State.Step: not UpdateStep.None } desk)
        {
            await desk.Install(closing);
            last = desk.IsWanted ? OpenNewVersion : null;
        }
        Callable.From(() => Closing.Quit((SceneTree)Engine.GetMainLoop(), last: last)).CallDeferred();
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

    private static async Task CheckOnce(CancellationToken closing)
    {
        try
        {
            await Desk!.Check(closing);
            if (Desk.HasFailed)
            {
                // No network, or a bad release. The game works without the update, and tries again later.
                GD.PushWarning($"The update failed: {Desk.Problem}");
                return;
            }
            GD.Print(Desk.State is { Step: not UpdateStep.None } state ? $"UPDATE {(state.Step == UpdateStep.Ready ? "installed" : "waits")} {state.Version}" : "UPDATE none");
        }
        catch (OperationCanceledException)
        {
            // The game closes. The next start continues the download.
        }
    }
}
