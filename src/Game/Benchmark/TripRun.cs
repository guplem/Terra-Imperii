using System.Globalization;
using Godot;
using Terra.Game.Curtains;
using Terra.Game.Camera;
using Terra.Game.Play;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Game.World;
using Terra.Play.Benchmark;

namespace Terra.Game.Benchmark;

/// <summary>
/// Takes the camera through the trip and measures it. The player starts it in the menu. `--benchmark=1` prints the result as
/// JSON and closes the game. During `--write-movie` it only shows the trip.
/// </summary>
internal sealed partial class TripRun(StrategyCamera camera, GameView game, Vector2 middle) : Node
{
    // The first pictures load the shaders, so they stay behind a dark screen and do not count.
    private const double SecondsToWait = 3;
    private const double FadeSeconds = 1.2;
    private const double SecondsForMoment = 1;
    private const int FramesBetweenMemory = 30;

    private readonly FrameLog _log = new();
    private readonly ColorRect _dark = new() { Color = new Color(0.05f, 0.03f, 0.02f) };
    private readonly bool _isAlone = Arguments.Value("benchmark") is not null;
    private readonly bool _isMovie = Engine.GetWriteMoviePath().Length > 0;
    private readonly DisplayServer.VSyncMode _vsync = DisplayServer.WindowGetVsyncMode();
    private Task<Dictionary<int, (string Name, TimeSpan Used)>>? _before;
    private double _at = -SecondsToWait;
    private ulong _last;
    private double _memory;
    private int _frames;
    private bool _isLeaving;

    /// <summary>The trip is over, and the screen is dark until the result comes.</summary>
    public bool IsEnding => _at >= Trip.Seconds && !_isLeaving;

    public TripRun()
        : this(null!, null!, default)
    {
    }

    public override void _Ready()
    {
        if (_isAlone)
        {
            Capture.SetSize("2560x1600");
        }
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Picture.HoldLimit(true);
        Input.MouseMode = Input.MouseModeEnum.Hidden;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        var layer = new CanvasLayer { Layer = 15 };
        _dark.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(layer);
        layer.AddChild(_dark);
        Show(0);
        camera.ShowAtOnce(View(0));
    }

    public override void _ExitTree()
    {
        DisplayServer.WindowSetVsyncMode(_vsync);
        Picture.HoldLimit(false);
        Input.MouseMode = Input.MouseModeEnum.Visible;
        WorldClock.Shown = null;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), false);
    }

    public override void _Input(InputEvent @event)
    {
        if (Passage.IsBusy || _isAlone || _isMovie || _isLeaving || !IsEnd(@event))
        {
            return;
        }
        GetViewport().SetInputAsHandled();
        _isLeaving = true;
        _ = Passage.Go(GetTree(), Session.TakeWaiting);
    }

    /// <summary>The player wants to go on: Esc, Enter, Space or a click.</summary>
    public static bool IsEnd(InputEvent @event) => @event switch
    {
        InputEventKey key when Keyboard.IsScreen(key) => false,
        InputEventKey { Pressed: true, Echo: false } key => Trip.IsEndedBy(key.Keycode.ToString(), key.AltPressed || key.CtrlPressed || key.MetaPressed),
        InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } => true,
        _ => false,
    };

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        if (Passage.IsBusy)
        {
            // The curtain still covers the first pictures, so the wait before the trip begins later.
            _last = now;
            return;
        }
        var length = (now - _last) / 1e6;
        _last = now;
        var isFirst = _at < 0;
        _at += delta;
        if (_at < 0)
        {
            return;
        }
        if (isFirst)
        {
            // The first picture of the trip begins here. The time before it is not a part of it.
            _at = 0;
            game.Clock.TakeTimes();
            _before = Task.Run(OtherPrograms.Look);
        }
        else if (_at <= Trip.Seconds)
        {
            Measure(length);
        }
        Show(Math.Min(_at, Trip.Seconds));
        var light = Math.Min(_at, Trip.Seconds - _at) / FadeSeconds;
        _dark.Color = _dark.Color with { A = 1 - Mathf.SmoothStep(0, 1, (float)light) };
        if (_at >= Trip.Seconds)
        {
            SetProcess(false);
            _ = Finish();
        }
    }

    private void Measure(double length)
    {
        var view = GetViewport().GetViewportRid();
        if (_frames++ % FramesBetweenMemory == 0)
        {
            _memory = System.Environment.WorkingSet / (1024.0 * 1024);
        }
        _log.Add(new(
            _at,
            Trip.PartAt(_at),
            length,
            (RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu()) / 1000,
            RenderingServer.ViewportGetMeasuredRenderTimeGpu(view) / 1000,
            (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
            (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
            _memory));
    }

    private void Show(double at)
    {
        var pose = Trip.At(at);
        camera.Lead(View(at));
        WorldClock.Shown = new((float)(pose.Hour % 24 / 24), (float)pose.Year, pose.Hour / 24 / 2);

        // From the street, the houses are whole. From above, the near ones open as in the game.
        game.City.OnlyOpen = pose.Tilt < Trip.LeastTiltToOpen ? 0 : null;
    }

    private CameraView View(double at)
    {
        var pose = Trip.At(at);
        return new(middle.X + (float)pose.X, middle.Y + (float)pose.Z, (float)pose.Zoom, Mathf.DegToRad((float)pose.Turn), Mathf.DegToRad((float)pose.Tilt));
    }

    // A click can leave in each wait of the end. Then the scene goes away, and nothing here may touch it.
    private bool HasGone => _isLeaving || !IsInstanceValid(this) || !IsInsideTree();

    private async Task Finish()
    {
        if (_isMovie)
        {
            GetTree().Quit();
            return;
        }
        var rules = game.Clock.TakeTimes();
        var before = await _before!;
        var after = await Task.Run(OtherPrograms.Look);
        if (HasGone)
        {
            return;
        }
        var size = DisplayServer.WindowGetSize();
        var result = _log.Finish(rules, OtherPrograms.Between(before, after, Trip.Seconds, System.Environment.ProcessId)) with
        {
            Computer = $"{RenderingServer.GetVideoAdapterName()}, {OS.GetProcessorName().Trim()}",
            Size = string.Create(CultureInfo.InvariantCulture, $"{size.X}x{size.Y}, scale {GetViewport().Scaling3DScale:F2}"),
            Quality = Picture.Choice.Shown,
        };
        if (_isAlone)
        {
            GD.Print($"BENCHMARK {result.ToJson()}");
            Closing.Quit(GetTree());
            return;
        }

        // The trip is the same each time, so the slowest moment can come back for its picture. The screen is dark meanwhile.
        Show(result.Moment.At);
        camera.ShowAtOnce(View(result.Moment.At));
        await ToSignal(GetTree().CreateTimer(SecondsForMoment), SceneTreeTimer.SignalName.Timeout);
        if (HasGone)
        {
            return;
        }
        _dark.Visible = false;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (HasGone)
        {
            return;
        }
        var picture = SmallPicture.OfScreen(GetViewport());
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _isLeaving = true;
        AddChild(new ResultPage(result, picture));
    }
}
