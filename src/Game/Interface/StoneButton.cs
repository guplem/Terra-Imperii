using Godot;
using Terra.Game.Reports;

namespace Terra.Game.Interface;

/// <summary>A wide button of a menu. The arrows and Enter also work. <see cref="ButtonGround"/> draws its states.</summary>
internal sealed partial class StoneButton : Button
{
    private const float Edge = 14;
    private const float TightEdge = 9;
    private readonly ButtonGround _ground;
    private Glyph? _sign;
    private bool _isFlush;
    private bool _isTight;

    public StoneButton()
        : this("", "", () => { })
    {
    }

    /// <param name="key">The name for a robot, such as "menu.load".</param>
    /// <param name="text">The words.</param>
    /// <param name="press">What it does.</param>
    /// <param name="size">The size of the letters. It also decides the height.</param>
    /// <param name="isMain">The most probable choice has the color of the clay.</param>
    public StoneButton(string key, string text, Action press, int size = Style.Part, bool isMain = false)
        : this(key, text, press, size, isMain ? ButtonKind.Main : ButtonKind.Plain)
    {
    }

    public StoneButton(string key, string text, Action press, int size, ButtonKind kind, float radius = Style.Round)
    {
        (Key, Text) = (key, text);
        CustomMinimumSize = new(0, Mathf.Round(size * 1.75f));
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddThemeFontOverride("font", Style.TitleOf(size));
        AddThemeFontSizeOverride("font_size", size);
        var ink = kind switch { ButtonKind.Main => Style.StoneLight, ButtonKind.Quiet => Style.TerracottaDark, ButtonKind.Danger => Style.Bad, _ => Style.Ink };
        foreach (var state in (string[])["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"])
        {
            AddThemeColorOverride(state, ink);
        }
        AddThemeColorOverride("font_disabled_color", new Color(Style.SoftInk, 0.65f));
        if (kind == ButtonKind.Row)
        {
            Alignment = HorizontalAlignment.Left;
        }
        Pad();
        AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        _ground = new(this, kind, radius);
        Pressed += () => Diary.Note(key);
        Pressed += press;
        MouseEntered += () => TipLayer.Show(Disabled && Why.Length > 0 ? () => new(Why) : null, this);
        MouseExited += () => TipLayer.Show(null, this);
    }

    public string Key { get; }

    /// <summary>A new page does not give it the keyboard, because a key that was meant for the city must not press it.</summary>
    public bool IsAside { get; init; }

    /// <summary>Why the button is not possible now. The mouse shows it.</summary>
    public string Why { get; set; } = "";

    /// <summary>The words begin exactly at the left edge, in line with the texts above and below.</summary>
    public bool IsFlush
    {
        init
        {
            _isFlush = value;
            _ground.OffsetLeft = value ? -10 : 0;
            Pad();
        }
    }

    /// <summary>A step of a strip: it has no line of its own and less room at its sides.</summary>
    public bool IsTight
    {
        init
        {
            _isTight = value;
            Pad();
        }
    }

    /// <summary>A small sign before the words, such as an arrow for a way back.</summary>
    public Sign Sign
    {
        set
        {
            if (_sign is null)
            {
                _sign = new Glyph(value, SignSide, GetThemeColor("font_color"));
                AddChild(_sign, false, InternalMode.Back);
                _sign.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterLeft);
                (_sign.OffsetLeft, _sign.OffsetRight) = (Left, Left + SignSide);
                (_sign.OffsetTop, _sign.OffsetBottom) = (1 - (SignSide / 2), 1 + (SignSide / 2));
                Pad();
            }
            _sign.Sign = value;
        }
    }

    private float Side => _isTight ? TightEdge : Edge;

    private float Left => _isFlush ? 0 : Side;

    private float SignSide => Mathf.Round(GetThemeFontSize("font_size") * 0.62f);

    /// <summary>It is the chosen one of a few buttons.</summary>
    public bool IsActive
    {
        get => _ground.IsActive;
        set => _ground.IsActive = value;
    }

    // The words go down with the button. The title font stands a little low in its line.
    private void Pad()
    {
        var left = Left + (_sign is null ? 0 : SignSide + 6);
        foreach (var state in (string[])["normal", "hover", "pressed", "disabled"])
        {
            var isDown = state == "pressed";
            AddThemeStyleboxOverride(state, new StyleBoxEmpty { ContentMarginLeft = left, ContentMarginRight = Side, ContentMarginTop = isDown ? 2 : 0, ContentMarginBottom = isDown ? 0 : 2 });
        }
    }
}
