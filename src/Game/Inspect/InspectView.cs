using Godot;
using Terra.Game.Shell;
using Terra.Play.Inspect;
using Terra.Play.Panels;

namespace Terra.Game.Inspect;

/// <summary>
/// The text of F3, at the right edge. It is no panel of the game: agents read it in a screenshot of the player. While it is
/// off, only its key works. `--f3=1` opens it for a picture, and `--f3=2` also draws the shapes in the world.
/// </summary>
internal sealed partial class InspectView(InspectProbe probe) : CanvasLayer
{
    private const double Between = 0.25;
    private const float Edge = 8;

    // Below the bar at the top.
    private const float Top = 64;

    private InspectShapesView? _shapes;
    private PanelContainer _box = null!;
    private Label _text = null!;
    private double _wait;

    public InspectView()
        : this(null!)
    {
    }

    /// <summary>What F3 shows now.</summary>
    public InspectStep Step { get; private set; }

    public override void _Ready()
    {
        // It works while the game waits.
        ProcessMode = ProcessModeEnum.Always;
        Layer = 40;
        var ground = new StyleBoxFlat { BgColor = new Color(0.05f, 0.05f, 0.06f, 0.82f) };
        ground.SetContentMarginAll(8);
        _box = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _box.AddThemeStyleboxOverride("panel", ground);
        _text = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        _text.AddThemeFontSizeOverride("font_size", 14);
        _text.AddThemeColorOverride("font_color", Colors.White);
        _text.AddThemeConstantOverride("line_spacing", 0);
        _box.AddChild(_text);
        AddChild(_box);
        Turn(InspectSteps.Of(Arguments.Value("f3")));
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F3 })
        {
            Turn(InspectSteps.Next(Step));
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        probe.Count();
        _wait -= delta;
        if (_wait <= 0)
        {
            _wait = Between;
            _shapes?.Draw();
            _text.Text = string.Join('\n', probe.Read().Concat(_shapes?.Legend ?? []));
        }
        Place();
    }

    private void Turn(InspectStep step)
    {
        Step = step;
        var isOn = step != InspectStep.Off;
        _box.Visible = isOn;
        SetProcess(isOn);
        probe.Watch(isOn);
        _shapes?.Free();
        _shapes = step == InspectStep.Shapes ? probe.Shapes() : null;
        if (_shapes is not null)
        {
            AddChild(_shapes);
        }
        _wait = 0;
    }

    // All of it stays on the screen and above the panels: it gets smaller when the room is too small.
    private void Place()
    {
        var screen = _box.GetViewportRect().Size;
        _box.ResetSize();
        var size = _box.Size;
        var scale = Mathf.Min(1, (screen.Y - Top - Edge) / size.Y);
        var below = WordPlace.Below(screen.Y, screen.X - Edge - (size.X * scale), screen.X - Edge, Hud.Panels);
        scale = Mathf.Min(scale, Mathf.Min((screen.Y - Top - Edge - below) / size.Y, (screen.X - (2 * Edge)) / size.X));
        _box.Scale = new(scale, scale);
        _box.Position = new(screen.X - Edge - (size.X * scale), Top);
    }
}
