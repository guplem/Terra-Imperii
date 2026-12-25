using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// The last row of a panel: what the player can do. Each command stands at the left in the same order, and what takes
/// something away stands alone at the right end.
/// </summary>
internal sealed partial class CommandRow : HBoxContainer
{
    public CommandRow()
    {
        AddThemeConstantOverride("separation", 0);
        Style.Quiet(this);
    }

    public void Set(IReadOnlyList<CommandButton> commands, CommandButton? last = null)
    {
        Style.Clear(this);
        foreach (var command in commands)
        {
            AddChild(command);
        }
        AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        if (last is not null)
        {
            AddChild(new PartLine(true));
            AddChild(last);
        }
    }
}

/// <summary>One command: its sign, one verb and its key. It is gold while it is on.</summary>
internal sealed partial class CommandButton : Control
{
    /// <summary>With this width, a short verb and a long one stand in the same rhythm.</summary>
    public const float Wide = 66;

    private const float High = 50;
    private const float SignSize = 24;
    private const float KeyMost = 24;
    private readonly string _verb;
    private readonly string _key;
    private readonly Color _ink;
    private readonly Action _press;
    private bool _isHovered;
    private bool _isDown;

    /// <param name="sign">Its picture.</param>
    /// <param name="verb">One word, with at most nine letters.</param>
    /// <param name="key">The key on the keyboard.</param>
    /// <param name="press">What a click does.</param>
    /// <param name="isLoss">It destroys something, so it is red.</param>
    public CommandButton(Sign sign, string verb, string key, Action press, bool isLoss = false)
    {
        (_verb, _key, _press, _ink) = (verb, key, press, isLoss ? Style.Bad : Style.Ink);
        var wide = Mathf.Max(Wide, WideOf(verb));
        CustomMinimumSize = new(wide, High);
        AccessibilityName = verb;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(new Glyph(sign, SignSize, _ink) { Size = Vector2.One * SignSize, Position = new((wide - SignSize) / 2, 4) });
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public CommandButton()
        : this(Sign.None, "", "", () => { })
    {
    }

    public Func<Tip>? Tip { get; init; }

    /// <summary>The words of its key, for a robot game.</summary>
    public string KeyName => _key;

    /// <summary>The mode of this command is on, or the thing has its mark.</summary>
    public bool IsActive
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                QueueRedraw();
            }
        }
    }

    private static float WideOf(string verb) => Style.WideOf(verb, Style.Small) + 8;

    /// <summary>The key was pressed, so the button moves too.</summary>
    public void Flash()
    {
        _isDown = true;
        QueueRedraw();
        CreateTween().TweenCallback(Callable.From(() =>
        {
            _isDown = false;
            QueueRedraw();
        })).SetDelay(0.12);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            return;
        }
        var isClick = _isDown && !click.Pressed && _isHovered;
        _isDown = click.Pressed;
        QueueRedraw();
        AcceptEvent();
        if (isClick)
        {
            _press();
        }
    }

    public override void _Draw()
    {
        if (_isDown || IsActive || _isHovered)
        {
            var fill = _isDown ? Style.StoneDown : IsActive ? Style.StoneActive : Style.StoneLight;
            DrawStyleBox(Style.Box(fill, Style.Terracotta), new Rect2(Vector2.Zero, Size).Grow(-1));
        }
        var font = GetThemeDefaultFont();
        DrawString(font, new(0, Size.Y - 6), _verb, HorizontalAlignment.Center, Size.X, Style.Small, _ink);

        // A long name of a key gets smaller letters, so it never lies on the sign.
        var size = Style.Mark;
        while (size > 7 && Style.WideOf(_key, size) > KeyMost)
        {
            size--;
        }
        DrawString(font, new(0, 13), _key, HorizontalAlignment.Right, Size.X - 5, size, Style.SoftInk);
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        _isDown &= on;
        QueueRedraw();
        TipLayer.Show(on ? Tip : null, this);
    }
}
