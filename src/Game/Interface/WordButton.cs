using Godot;

namespace Terra.Game.Interface;

/// <summary>A button with words and other small parts, such as an answer with its result.</summary>
internal sealed partial class WordButton : PanelContainer
{
    private readonly Action _press;
    private readonly bool _isOff;
    private bool _isHovered;
    private bool _isDown;
    private bool _isPlain;

    public WordButton()
        : this(new Control(), () => { })
    {
    }

    /// <param name="inside">What the button shows.</param>
    /// <param name="press">What a click does.</param>
    /// <param name="isOff">The player can read it, but not press it.</param>
    public WordButton(Control inside, Action press, bool isOff = false)
    {
        (_press, _isOff) = (press, isOff);
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = isOff ? CursorShape.Arrow : CursorShape.PointingHand;
        AddChild(inside);
        Paint();

        // A page can make its buttons again just before the finger comes down. Then the button hears of the mouse only after that.
        MouseEntered += () => Set(true, _isDown);
        MouseExited += () => Set(false, false);
    }

    /// <summary>Only words, with no ground below them: there is nothing to press now. The words keep their place.</summary>
    public bool IsPlain
    {
        get => _isPlain;
        set
        {
            if (_isPlain != value)
            {
                _isPlain = value;
                MouseDefaultCursorShape = value || _isOff ? CursorShape.Arrow : CursorShape.PointingHand;
                Set(_isHovered, false);
            }
        }
    }

    /// <summary>It is one line of a list, so it has a ground only below the mouse.</summary>
    public bool IsBare
    {
        get;
        init
        {
            field = value;
            Paint();
        }
    }

    /// <summary>A link in a line of words. It is low, so the line keeps its height.</summary>
    public bool IsLink
    {
        get;
        init
        {
            field = value;
            Paint();
        }
    }

    /// <summary>The one thing that most players want here, such as "Send". It is gold, and a panel has only one of them for each deal.</summary>
    public bool IsMain
    {
        get;
        init
        {
            field = value;
            Paint();
        }
    }

    /// <summary>The room at both sides. A tile of a board is narrow.</summary>
    public int Inset
    {
        get;
        init
        {
            field = value;
            Paint();
        }
    } = 11;

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click)
        {
            return;
        }
        AcceptEvent();
        if (click.ButtonIndex != MouseButton.Left || _isOff || _isPlain)
        {
            return;
        }
        var isClick = _isDown && !click.Pressed;
        Set(_isHovered, click.Pressed);
        if (isClick)
        {
            _press();
        }
    }

    private void Set(bool isHovered, bool isDown)
    {
        (_isHovered, _isDown) = (isHovered, isDown);
        Paint();
    }

    private void Paint()
    {
        var fill = _isOff ? new Color(Style.MarbleShade, 0.3f) : _isDown ? Style.StoneDown : new Color(Style.StoneLight, _isHovered ? 1 : 0.45f);
        var box = _isPlain ? Style.Box(new Color(fill, 0), new Color(Style.Bronze, 0)) : Style.Box(fill, _isOff ? new Color(Style.Bronze, 0.3f) : _isHovered ? Style.Terracotta : Style.Line);
        if (IsMain && !_isOff)
        {
            (box.BgColor, box.BorderColor) = (_isDown ? Style.StoneDown : _isHovered ? Style.StoneActive.Lightened(0.12f) : Style.StoneActive, Style.Terracotta);
        }
        if (IsBare && !_isHovered)
        {
            (box.BgColor, box.BorderColor) = (Colors.Transparent, Colors.Transparent);
        }
        box.SetContentMarginAll(IsLink ? 1 : IsBare ? 3 : 5);
        box.ContentMarginLeft = box.ContentMarginRight = IsLink ? 6 : IsBare ? 4 : Inset;
        AddThemeStyleboxOverride("panel", box);
        Modulate = _isOff ? new Color(1, 1, 1, 0.75f) : Colors.White;
    }
}
