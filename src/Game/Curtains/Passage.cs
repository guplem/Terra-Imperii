using Godot;
using Terra.Game.Audio;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Loading;

namespace Terra.Game.Curtains;

/// <summary>
/// The way from one city to another. It lives outside of the scene, with the curtain, because a new city is a
/// new scene. The curtain comes in, the new city opens in another thread, the old one goes away in small steps, the new one
/// is built in small steps, and the curtain leaves. So no picture waits for the whole work.
/// <para>
/// A picture, a robot, a measure and a video have no curtain. They do the same steps, all at once. `--curtain=yes` gives a
/// robot the curtain.
/// </para>
/// </summary>
internal sealed partial class Passage : Node
{
    // The work of one picture, in seconds. One step more can come over it. While the cloth or the logo moves, each picture counts more.
    private const double Turn = 0.022;
    private const double TurnInWay = 0.008;

    private const string Section = "loading";
    private static Passage _current = null!;

    private Curtain _curtain = null!;
    private LoadingBar _bar = new("");
    private double _entered;
    private bool _wantsToQuit;

    // Nothing of the next city is lost when the game closes now.
    private bool _isOnDisk = true;
    private Task _opening = Task.CompletedTask;

    /// <summary>The player sees a curtain between two cities.</summary>
    public static bool HasCurtain { get; } = (Settings.IsOfPlayer || Arguments.Value("curtain") == "yes") && Engine.GetWriteMoviePath().Length == 0;

    /// <summary>A city goes or comes, and the player cannot act.</summary>
    public static bool IsBusy { get; private set; }

    /// <summary>How many cities came. A robot asks it.</summary>
    public static int Count { get; private set; }

    /// <summary>How many times a curtain opened, also over an old city that stays.</summary>
    public static int Curtains { get; private set; }

    private static double Now => Time.GetTicksUsec() / 1e6;

    public override void _Ready()
    {
        _current = this;
        Shell.Picture.Open();
        ProcessMode = ProcessModeEnum.Always;
        GetTree().AutoAcceptQuit = false;
        if (Film.Of() is { } film)
        {
            AddChild(film);
        }
        AddChild(new Letters());
        if (HasCurtain)
        {
            // The cloth comes before the first city, so it has the colors of Rome.
            Style.Take(CityLook.Kind.Palette!);
            AudioBuses.Prepare();
            SoundSwitch.Restore();
            AddChild(_curtain = new());
            _curtain.CloseAtOnce();
            IsBusy = true;
            if (Arguments.Value("robot") is not null)
            {
                Capture.SetSize();
            }
        }
    }

    // While a city goes or comes, no key and no click may reach the menu that the player leaves.
    public override void _Input(InputEvent @event)
    {
        if (IsBusy)
        {
            // The picture of the city sleeps or is gone, but the window must hear its key.
            if (@event is InputEventKey { Pressed: true, Echo: false } key && Keyboard.IsScreen(key))
            {
                Shell.Picture.SwitchScreen();
            }
            else if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape or Key.Space or Key.Enter or Key.KpEnter } or InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right })
            {
                _curtain.SkipStudio();
            }
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && IsBusy)
        {
            _wantsToQuit = true;
            _curtain?.SkipStudio();
        }
    }

    /// <summary>
    /// Begins to leave a city: the curtain comes in while the next city opens in another thread. An error of it, such as a bad
    /// save, opens the curtain again and reaches the caller.
    /// </summary>
    /// <param name="open">The next city, or null for the start menu. It runs in another thread.</param>
    /// <param name="canLeave">Asks if the city of now may go away, such as after its save. False ends the way.</param>
    public static async Task Go(SceneTree tree, Func<Start?> open, Func<Start?, Task<bool>>? canLeave = null)
    {
        if (Closing.HasBegun || IsBusy)
        {
            return;
        }
        if (!HasCurtain)
        {
            var now = open();
            if (canLeave is null || await canLeave(now))
            {
                Session.Prepare(now ?? Session.Menu());
                tree.ReloadCurrentScene();
            }
            return;
        }
        try
        {
            await _current.Leave(open, canLeave);
        }
        catch (Exception error) when (!Session.IsChanging)
        {
            // The old city is still there, so the player goes back to it.
            GD.Print($"The next city did not come: {error.Message}");
            Stay();
            throw;
        }
        catch (Exception error)
        {
            // The old city is half gone. The next one can still come.
            GD.PushError($"The old city did not go away: {error}");
            tree.ReloadCurrentScene();
        }
    }

    /// <summary>The new city does not come. The curtain goes away from the old one.</summary>
    private static void Stay()
    {
        if (IsBusy)
        {
            _ = _current.Open(null);
        }
    }

    /// <summary>Builds the city of a new scene.</summary>
    public static void Build(Main main)
    {
        if (HasCurtain)
        {
            _ = _current.Come(main);
            return;
        }
        using var run = new StepRun(main.Build(), () => Now);
        run.Finish(RenderingServer.ForceSync);
        World.WarmUp.Begin();
        main.Release();
        Count++;
    }

    private async Task Leave(Func<Start?> open, Func<Start?, Task<bool>>? canLeave)
    {
        IsBusy = true;
        Film.Mark("click");

        // A quick player leaves again while the curtain still goes away.
        await _opening;
        _bar = new(Settings.Text(Section, "times"));
        Enter(LoadingBar.Rules);
        _curtain.Begin();
        var closing = _curtain.Close();

        // The new city opens while the old one still lives behind the curtain.
        var opening = Task.Run(open);
        await Until(opening);
        var start = opening.Result;
        if (canLeave is not null && !await canLeave(start))
        {
            Stay();
            return;
        }
        if (start is null)
        {
            // Only now, because the last save of this city can be the one that the menu shows.
            var menu = Task.Run(Session.Menu);
            await Until(menu);
            start = menu.Result;
        }
        await Until(closing);
        Film.Mark("covered");
        Session.Prepare(start);
        _isOnDisk = start.IsMenu || (start.File is not null && (start.SavedChoices is not { } saved || saved == start.Header.Choices));
        if (await HasQuit())
        {
            return;
        }
        GetViewport().Disable3D = true;
        Enter(LoadingBar.Old);
        if (GetTree().CurrentScene is { } old)
        {
            old.ProcessMode = ProcessModeEnum.Disabled;
            await Picture();
            await Do(TakeDown(old, 2));
        }
        if (await HasQuit())
        {
            return;
        }
        GetTree().ReloadCurrentScene();
    }

    // The first scene comes here too, with the curtain already closed.
    private async Task Come(Main main)
    {
        try
        {
            main.ProcessMode = ProcessModeEnum.Disabled;
            main.Visible = false;
            GetViewport().Disable3D = true;
            if (Count == 0)
            {
                _bar = new(Settings.Text(Section, "times"));
                Enter(LoadingBar.Rules);
                _curtain.Begin();
                _curtain.ShowStudio();
            }
            await Do(main.Build(_curtain.Tell));
            if (await HasQuit())
            {
                return;
            }
            Film.Mark("built");
            Enter(LoadingBar.Picture);
            await Waking.Wake(main, Picture);
        }
        catch (Exception error)
        {
            // A dark curtain for ever would be worse than a broken city.
            GD.PushError($"The city was not built: {error}");
            World.WarmUp.Begin();
            GetViewport().Disable3D = false;
            (main.Visible, main.ProcessMode) = (true, ProcessModeEnum.Inherit);
        }
        Film.Mark("warm");
        Count++;
        _bar.Pass(Now - _entered);
        _bar.End();
        if (Settings.IsOfPlayer)
        {
            Settings.Set(Section, "times", _bar.Memory);
        }
        await Open(main);
    }

    // The curtain goes away. From its first moment on, the player can act.
    private async Task Open(Main? main)
    {
        if (main is not null)
        {
            await _curtain.Fill();
            await _curtain.Studio;
        }
        IsBusy = false;
        Curtains++;
        main?.Release();
        Film.Mark("opens");
        await (_opening = _curtain.Open());
        Film.Mark("open");
        if (_wantsToQuit)
        {
            _wantsToQuit = false;
            GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest);
        }
    }

    private async Task<bool> HasQuit()
    {
        // A city that only another language brings again can have hours that no file has. It comes first, and then it saves itself.
        var canQuit = _wantsToQuit && _isOnDisk;
        if (canQuit)
        {
            await Picture();
            Closing.Quit(GetTree());
        }
        return canQuit;
    }

    private async Task Do(IEnumerable<WorkStep> steps)
    {
        using var run = new StepRun(steps, () => Now);
        run.Ended += (step, seconds) =>
        {
            Enter(step.Part);
            Film.Step(step, seconds);
        };
        double Most() => _curtain.IsMoving || !_curtain.Studio.IsCompleted ? TurnInWay : Turn;
        for (var from = Now; !run.Go(Most()); from = Now)
        {
            // Another thread can need the engine, which answers only in this thread.
            while (run.IsWaiting && Now - from < Most())
            {
                RenderingServer.ForceSync();
                Thread.Sleep(1);
            }
            await Picture();
        }
    }

    private async Task Until(Task work)
    {
        while (!work.IsCompleted)
        {
            await Picture();
        }
        await work;
    }

    private async Task Picture()
    {
        _curtain.Share = (float)_bar.Share;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var now = Now;
        _bar.Pass(now - _entered);
        _entered = now;
    }

    private void Enter(string part)
    {
        _bar.Enter(part);
        _entered = _entered == 0 ? Now : _entered;
    }

    // A whole city at once would stop the picture. The last thing that came goes first, as when the engine does it.
    private static IEnumerable<WorkStep> TakeDown(Node node, int depth)
    {
        for (var i = node.GetChildCount() - 1; i >= 0; i--)
        {
            var child = node.GetChild(i);
            if (depth > 0 && child is not CanvasLayer)
            {
                foreach (var step in TakeDown(child, depth - 1))
                {
                    yield return step;
                }
            }
            child.Free();
            yield return LoadingBar.Old;
        }
    }
}
