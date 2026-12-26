using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// The last row of a panel: what the player can do. Each command stands at the left in the same order, and what takes
/// something away stands alone at the right end.
/// </summary>
internal sealed partial class CommandRow : HBoxContainer
{
    /// <summary>The room of the row in a panel. Each panel of a selection has this width.</summary>
    public const float Room = 414;

    // The line before the last command.
    private const float AroundLine = 5;

    public CommandRow()
    {
        AddThemeConstantOverride("separation", 0);
        Style.Quiet(this);
    }

    public void Set(IReadOnlyList<CommandButton> commands, CommandButton? last = null)
    {
        Style.Clear(this);
        Fit([.. commands, .. last is null ? (CommandButton[])[] : [last]]);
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

    // A person with a load has eight commands. They come closer then, because the panel never gets wider.
    private static void Fit(IReadOnlyList<CommandButton> all)
    {
        var room = Room - AroundLine;
        if (all.Sum(command => command.CustomMinimumSize.X) <= room)
        {
            return;
        }
        var air = Mathf.Max(0, (room - all.Sum(command => command.Least)) / all.Count);
        foreach (var command in all)
        {
            command.Wide = Mathf.Floor(command.Least + air);
        }
    }
}

/// <summary>A button that shows its key. A robot game finds it by this.</summary>
internal interface IKeyButton
{
    public string KeyName { get; }
}

/// <summary>One command: its sign, one verb and its key. It is gold while it is on.</summary>
internal sealed partial class CommandButton : Control, IKeyButton
{
    private const float High = 50;
    private const float SignSize = 24;
    private const float KeyMost = 24;

    // Below this width, the sign gives way to its key.
    private const float Narrow = 50;
    private readonly string _verb;
    private readonly Color _ink;
    private readonly Action _press;
    private readonly Glyph _sign;
    private Vector2 _place;
    private bool _isNarrow;
    private bool _isHovered;
    private bool _isDown;

    /// <param name="sign">Its picture.</param>
    /// <param name="verb">One word, with at most nine letters.</param>
    /// <param name="key">The key on the keyboard.</param>
    /// <param name="press">What a click does.</param>
    /// <param name="wide">With this width, short verbs stand in the same rhythm. A long verb takes more.</param>
    /// <param name="isLoss">It destroys something, so it is red.</param>
    public CommandButton(Sign sign, string verb, string key, Action press, float wide, bool isLoss = false)
    {
        (_verb, KeyName, _press, _ink) = (verb, key, press, isLoss ? Style.Bad : Style.Ink);
        wide = Mathf.Max(wide, WideOf(verb));
        AccessibilityName = verb;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(_sign = new Glyph(sign, SignSize, _ink) { Size = Vector2.One * SignSize });
        Wide = wide;
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public CommandButton()
        : this(Sign.None, "", "", () => { }, 0)
    {
    }

    public Func<Tip>? Tip { get; init; }

    /// <summary>Its key, or nothing while the menu of buildings has the letters.</summary>
    public string KeyName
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

    /// <summary>The least room of its verb.</summary>
    public float Least => Mathf.Ceil(Style.WideOf(_verb, Style.Small)) + 2;

    public float Wide
    {
        set
        {
            CustomMinimumSize = new(value, High);
            _isNarrow = value < Narrow;
            _place = new(((value - SignSize) / 2) - (_isNarrow ? 4 : 0), 4);
            _sign.Position = _place;
        }
    }

    /// <summary>It can do nothing now. It keeps its place, it is pale, and its tip says why.</summary>
    public bool IsOff
    {
        get;
        set
        {
            field = value;
            Modulate = value ? new Color(1, 1, 1, 0.4f) : Colors.White;
            MouseDefaultCursorShape = value ? CursorShape.Arrow : CursorShape.PointingHand;
        }
    }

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
        if (IsOff)
        {
            AcceptEvent();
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
        // The sign goes down with the button.
        _sign.Position = _place + (_isDown ? Vector2.Down : Vector2.Zero);
        if (_isDown || IsActive || (_isHovered && !IsOff))
        {
            var fill = _isDown ? Style.StoneDown : IsActive ? Style.StoneActive : Style.StoneLight;
            DrawStyleBox(Style.Box(fill, Style.Terracotta), new Rect2(Vector2.Zero, Size).Grow(-1));
        }
        var font = GetThemeDefaultFont();
        DrawString(font, new(0, Size.Y - 6), _verb, HorizontalAlignment.Center, Size.X, Style.Small, _ink);

        // A long name of a key gets smaller letters, so it never lies on the sign.
        var size = Style.Mark;
        while (size > 7 && Style.WideOf(KeyName, size) > KeyMost)
        {
            size--;
        }
        DrawString(font, new(0, 13), KeyName, HorizontalAlignment.Right, Size.X - (_isNarrow ? 0 : 5), size, Style.SoftInk);
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        _isDown &= on;
        QueueRedraw();
        TipLayer.Show(on ? Tip : null, this);
    }
}
