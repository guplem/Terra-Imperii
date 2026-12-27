using Godot;
using Terra.Play.Pictures;

namespace Terra.Game.Shell;

/// <summary>
/// The picture settings of the player, and the details that they give. It also keeps the picture fast on a large screen:
/// the world has a limit of pixels, and FSR makes it as large as the screen. The text and the buttons always use every
/// pixel. `--quality=low` chooses for a picture, a test or a measure.
/// </summary>
/// <param name="say">Tells the player a text, by its key and the name of the quality.</param>
public sealed partial class Picture(Action<string, Quality> say) : Node
{
    private const string Section = "picture";
    private static Picture? _current;
    private static bool _isHeld;
    private static bool _isOpen;
    private readonly SpeedWatch _watch = new();
    private ulong _last;

    public Picture()
        : this((_, _) => { })
    {
    }

    /// <summary>A key changed between full screen and a window.</summary>
    public static event Action? ScreenSwitched;

    public static PictureChoice Choice { get; private set; } = Start();

    /// <summary>What the quality means now. The parts of the world read it in each frame, so a change shows at once.</summary>
    public static PictureDetails Details { get; private set; } = PictureDetails.Of(Choice.Shown);

    /// <summary>Shows the choice at once, and keeps it for the next start.</summary>
    public static void Change(PictureChoice choice)
    {
        var isOtherScreen = choice.IsFullScreen != Choice.IsFullScreen;
        (Choice, Details) = (choice, PictureDetails.Of(choice.Shown));
        Keep(choice);
        _current?.Apply();
        if (isOtherScreen)
        {
            ShowScreen();
        }
    }

    /// <summary>
    /// The engine opens in full screen, because most players have it and see no other window before. Call this as the first
    /// act of the game for a player with a window. A new city must not change a window that the player made smaller.
    /// </summary>
    public static void Open()
    {
        if (!_isOpen && !Choice.IsFullScreen)
        {
            ShowScreen();
        }
        _isOpen = true;
    }

    /// <summary>A measure needs all pictures that the computer can make.</summary>
    public static void HoldLimit(bool isHeld)
    {
        _isHeld = isHeld;
        Engine.MaxFps = isHeld ? 0 : Choice.Limit;
    }

    public override void _Ready()
    {
        _current = this;
        GetViewport().SizeChanged += Fit;
        Apply();
    }

    // Before all menus and texts, or a page would take the key for itself.
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false } key && Keyboard.IsScreen(key))
        {
            GetViewport().SetInputAsHandled();
            SwitchScreen();
        }
    }

    /// <summary>The key of the full screen. The way between two cities also hears it.</summary>
    public static void SwitchScreen()
    {
        Change(Choice with { IsFullScreen = !Choice.IsFullScreen });
        ScreenSwitched?.Invoke();
    }

    // The first start has the high quality. A computer that is too slow for it gets a lower one after some seconds.
    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        var seconds = (now - _last) / 1e6;
        _last = now;
        if (!Settings.HasFile || _isHeld || !GetWindow().HasFocus())
        {
            // The system slows a window down that the player does not use.
            _watch.Forget();
            return;
        }
        if (_watch.Add(seconds, Choice) is { } lower)
        {
            Change(Choice.Lower(lower));
            say("picture.lowered", lower);
        }
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= Fit;
        _current = _current == this ? null : _current;
    }

    private static void Keep(PictureChoice choice) => choice.Write((key, value) => Settings.Set(Section, key, value));

    private static PictureChoice Start()
    {
        var choice = PictureChoice.Read(key => Settings.Text(Section, key));
        if (choice.LoweredBefore is not null)
        {
            // This start is not slow until now, so the file must say so.
            Keep(choice);
        }
        return PictureChoice.QualityOf(Arguments.Value("quality")) is { } quality ? choice with { Quality = quality } : choice;
    }

    private static void ShowScreen()
    {
        // A robot and a picture have a window of a fixed size.
        var mode = Choice.IsFullScreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Maximized;
        if (Settings.IsOfPlayer && DisplayServer.WindowGetMode() != mode)
        {
            DisplayServer.WindowSetMode(mode);
        }
    }

    private void Apply()
    {
        HoldLimit(_isHeld);
        Fit();
    }

    private void Fit()
    {
        var size = DisplayServer.WindowGetSize();
        var scale = Mathf.Clamp(Mathf.Sqrt((float)Details.Pixels / Mathf.Max(1, size.X * size.Y)), 0.5f, 1);
        var view = GetViewport();
        view.Scaling3DMode = scale < 0.99f ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        view.Scaling3DScale = scale;
    }
}
