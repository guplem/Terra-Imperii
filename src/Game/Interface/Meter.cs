using Godot;
using Terra.Play.Panels;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// An amount with a limit: its picture, a bar, a warning sign when it is short, and the numbers. Each column keeps its
/// room, so the bars of several meters stand one below the other and no number moves one.
/// </summary>
internal sealed partial class Meter : HBoxContainer
{
    private const float SignSize = 16;
    private const float NumberWide = 43;
    private const float NeedSign = 18;

    private readonly MeterBar _bar = new();
    private readonly Glyph? _need;
    private readonly Glyph? _warning;
    private readonly Label? _number;

    /// <param name="picture">What it counts, or null when a title says it.</param>
    /// <param name="hasNumber">A need of a person has none, because only the state counts.</param>
    /// <param name="canWarn">It keeps a place for the warning sign.</param>
    public Meter(Control? picture, bool hasNumber = true, bool canWarn = true)
    {
        AddThemeConstantOverride("separation", 7);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Style.Quiet(this);
        if (picture is not null)
        {
            AddChild(picture);
        }
        AddChild(_bar);
        if (canWarn && hasNumber)
        {
            _warning = new Glyph(Sign.Warning, SignSize, Style.Care) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            AddChild(_warning);
        }
        if (hasNumber)
        {
            _number = Style.Text("", Style.Small);
            _number.CustomMinimumSize = new(NumberWide, 0);
            _number.HorizontalAlignment = HorizontalAlignment.Right;
            AddChild(_number);
        }
    }

    public Meter()
        : this((Control?)null)
    {
    }

    private Meter(Glyph need)
        : this(need, hasNumber: false) => _need = need;

    /// <summary>The small meter of a need: its sign takes the color of the state too.</summary>
    public static Meter Of(Sign need) => new(new Glyph(need, NeedSign) { SizeFlagsVertical = SizeFlags.ShrinkCenter });

    /// <param name="state">The numbers.</param>
    /// <param name="hasPin">The player decided this. What is missing is more important.</param>
    public void Set(MeterState state, bool hasPin = false)
    {
        _bar.Set(state);
        if (_need is not null && state.Need is { } level)
        {
            _need.Color = level == Level.Good ? Style.SoftInk : Style.Of(level);
        }
        if (_warning is not null)
        {
            // The room stays when there is nothing to warn of.
            _warning.Modulate = state.IsShort || hasPin ? Colors.White : Colors.Transparent;
            (_warning.Sign, _warning.Color) = state.IsShort || !hasPin ? (Sign.Warning, Style.Care) : (Sign.Pin, Style.TerracottaDark);
        }
        if (_number is not null && (_number.Text != state.Text || state.IsShort != _isShort))
        {
            _isShort = state.IsShort;
            _number.Text = state.Text;
            _number.AddThemeColorOverride("font_color", state.IsShort ? Style.Care : Style.Ink);
        }
    }

    private bool _isShort;
}

/// <summary>The bar of a <see cref="Meter"/>. Goods and work have the color of clay, and only a need has the color of a state.</summary>
internal sealed partial class MeterBar : Control
{
    public const float High = 7;
    private const float MarkSize = 5;
    private const float Gap = 3;
    private MeterState _state = new(0, 1);

    private static Color OnTheWay => Style.HollowDark.Lerp(Style.Terracotta, 0.45f);

    public MeterBar()
    {
        CustomMinimumSize = new(40, High + (2 * MarkSize) + 2);
        (SizeFlagsHorizontal, SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        Style.Quiet(this);
    }

    public void Set(MeterState state)
    {
        if (state != _state)
        {
            _state = state;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var top = (Size.Y - High) / 2;
        if (_state.HasParts)
        {
            Parts(top);
            return;
        }
        Fill(this, new(0, top, Size.X, High), Style.HollowDark);
        if (_state.Coming > 0)
        {
            Fill(this, new(0, top, Mathf.Max(3, Size.X * _state.PartOf(_state.Held + _state.Coming)), High), OnTheWay);
        }
        if (_state.Share > 0 || _state.Need is not null)
        {
            // A need at its end keeps a small red part, so the player sees the danger.
            var zero = Size.X * _state.PartOf(_state.Zero);
            var end = Size.X * _state.Share;
            Fill(this, new(Mathf.Min(zero, end), top, Mathf.Max(3, Mathf.Abs(end - zero)), High), _state.Need is { } level ? Style.BarOf(level) : Style.Terracotta);
        }
        if (_state.Zero > 0)
        {
            var middle = Size.X * _state.PartOf(_state.Zero);
            DrawLine(new(middle, top - 3), new(middle, top + High + 3), Style.BronzeDark, 2);
        }
        if (_state.Least > 0)
        {
            Mark(this, new(Size.X * _state.PartOf(_state.Least), top + High + 1), MarkSize, 1, Style.SoftInk);
        }
    }

    // Few units: each has its own part, so the player counts them at a look.
    private void Parts(float top)
    {
        var wide = (Size.X - (Gap * (_state.Most - 1))) / _state.Most;
        for (var i = 0; i < _state.Most; i++)
        {
            Fill(this, new(i * (wide + Gap), top, wide, High), i < _state.Held ? Style.Terracotta : i < _state.Held + _state.Coming ? OnTheWay : Style.HollowDark);
        }
    }

    /// <summary>One bar with round ends.</summary>
    public static void Fill(CanvasItem on, Rect2 place, Color color) => on.DrawStyleBox(Style.Box(color, color, 3, 0), place);

    /// <summary>A small triangle that points at a number of the bar.</summary>
    /// <param name="on">The bar that draws it.</param>
    /// <param name="tip">Its point.</param>
    /// <param name="size">Its height.</param>
    /// <param name="side">1 below the bar, and -1 above it.</param>
    /// <param name="ink">The color.</param>
    public static void Mark(Control on, Vector2 tip, float size, float side, Color ink)
    {
        // A mark at an end keeps its whole form on the bar.
        var half = size * 0.62f;
        var x = Mathf.Clamp(tip.X, half, on.Size.X - half);
        Vector2[] corners = [new(x, tip.Y), new(x + half, tip.Y + (size * side)), new(x - half, tip.Y + (size * side))];
        on.DrawColoredPolygon(corners, ink);
        on.DrawPolyline([.. corners, corners[0]], ink, 1, true);
    }
}
