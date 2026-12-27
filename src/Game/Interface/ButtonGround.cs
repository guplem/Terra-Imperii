using Godot;

namespace Terra.Game.Interface;

/// <summary>How much a button asks for the eye of the player.</summary>
internal enum ButtonKind
{
    /// <summary>One of a few choices: a pale plate with a thin line.</summary>
    Plain,

    /// <summary>The most probable choice of a page has the color of the clay. A page has one.</summary>
    Main,

    /// <summary>It takes something away, so it has a red line and red words. It never looks like the way ahead.</summary>
    Danger,

    /// <summary>Only words, until the mouse comes: a way back, or more of the page.</summary>
    Quiet,

    /// <summary>One line of a list. It looks quiet too, but its words begin at the left and have the color of a text.</summary>
    Row,

    /// <summary>One step of a strip. The strip has the line, and only the chosen step has a ground.</summary>
    Step,
}

/// <summary>
/// The ground below the words of a button. It shows each state of it: usual, below the mouse, down, with the keyboard, on
/// and not possible. The light comes and goes softly.
/// </summary>
internal sealed partial class ButtonGround : Control
{
    private const float LightSeconds = 0.12f;
    private readonly BaseButton _button;
    private readonly ButtonKind _kind;
    private readonly float _radius;
    private float _light;

    public ButtonGround()
        : this(new Button(), ButtonKind.Plain)
    {
    }

    public ButtonGround(BaseButton button, ButtonKind kind, float radius = Style.Round)
    {
        (_button, _kind, _radius) = (button, kind, radius);
        Style.Quiet(this);
        ShowBehindParent = true;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.Draw += QueueRedraw;
        button.AddChild(this, false, InternalMode.Front);
    }

    /// <summary>It is the chosen one of a few buttons.</summary>
    public bool IsActive
    {
        get;
        set
        {
            field = value;
            QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        var light = Mathf.MoveToward(_light, _button.IsHovered() && !_button.Disabled ? 1 : 0, (float)delta / LightSeconds);
        if (light != _light)
        {
            _light = light;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var at = new Rect2(Vector2.Zero, Size);
        var isDown = !_button.Disabled && _button.GetDrawMode() is BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed;
        switch (_kind)
        {
            case ButtonKind.Main:
                DrawMain(at, isDown);
                break;
            case ButtonKind.Plain or ButtonKind.Danger:
                DrawPlain(at, isDown);
                break;
            case ButtonKind.Step when IsActive:
                DrawPlain(at, isDown);
                break;
            default:
                DrawQuiet(at, isDown);
                break;
        }
        if (_button.HasFocus(true))
        {
            // The player used a key, so the ring shows where the keyboard is. After the mouse, the engine hides it.
            // Around a plate, the ring has a gap. A row of a list has its ring inside, because the list cuts the outside.
            var gap = _kind is ButtonKind.Quiet or ButtonKind.Row or ButtonKind.Step ? 0 : 3;
            var ring = Style.Box(Colors.Transparent, Style.BronzeDark, _radius + gap, 2);
            ring.DrawCenter = false;
            DrawStyleBox(ring, at.Grow(gap));
        }
    }

    private void DrawMain(Rect2 at, bool isDown)
    {
        var fill = isDown ? Style.TerracottaDark : Style.Terracotta.Lerp(Style.TerracottaDark, _light * 0.35f);
        var box = Style.Box(new Color(fill, _button.Disabled ? 0.4f : 1), new Color(Style.TerracottaDark, _button.Disabled ? 0.2f : 1), _radius);
        if (!_button.Disabled && !isDown)
        {
            (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(Style.Shadow, 0.24f + (0.12f * _light)), 7, new(0, 4));
        }
        DrawStyleBox(box, at);
        if (!isDown && !_button.Disabled)
        {
            // Light from above, as on a tile of clay.
            var (top, low) = (at.Position + new Vector2(2, 1.5f), at.End - new Vector2(2, 2));
            var (light, shade) = (new Color(1, 0.9f, 0.75f, 0.06f), new Color(Style.TerracottaDark, 0.3f));
            DrawPolygon([top, new(low.X, top.Y), low, new(top.X, low.Y)], [light, light, shade, shade]);
            DrawLine(top, new(low.X, top.Y), new Color(1, 0.88f, 0.74f, 0.55f), 1);
        }
    }

    private void DrawPlain(Rect2 at, bool isDown)
    {
        var strength = _button.Disabled ? 0.35f : 1;
        var fill = isDown ? Style.StoneDown : IsActive ? Style.StoneActive.Lerp(Style.StoneLight, _light * 0.4f) : new Color(Style.StoneLight, 0.45f + (0.55f * _light));
        var isDanger = _kind == ButtonKind.Danger;
        var line = isDanger ? Style.Bad : IsActive ? Style.Terracotta : Style.Line.Lerp(Style.Terracotta, _light);
        var box = Style.Box(new Color(fill, fill.A * strength), new Color(line, line.A * strength), _radius, isDanger ? 2 : 1);
        if (_light > 0 && !isDown)
        {
            (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(Style.Shadow, 0.14f * _light), 5, new(0, 2));
        }
        DrawStyleBox(box, at);
    }

    private void DrawQuiet(Rect2 at, bool isDown)
    {
        if (IsActive)
        {
            // It fades to the right, so it is no other box.
            var (strong, pale) = (new Color(Style.StoneActive, 0.75f), new Color(Style.StoneActive, 0.12f));
            DrawPolygon([at.Position, new(at.End.X, 0), at.End, new(0, at.End.Y)], [strong, pale, pale, strong]);
            DrawStyleBox(Style.Box(Style.Terracotta, Style.Terracotta, 2, 0), new Rect2(0, 7, 4, at.Size.Y - 14));
        }
        if (isDown || _light > 0)
        {
            var box = Style.Box(isDown ? new Color(Style.StoneDown, 0.7f) : new Color(Style.StoneLight, 0.9f * _light * (IsActive ? 0.4f : 1)), Colors.Transparent, _radius, 0);
            if (!isDown && !IsActive)
            {
                (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(Style.Shadow, 0.12f * _light), 6, new(0, 2));
            }
            DrawStyleBox(box, at);
        }
    }
}
