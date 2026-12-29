using Godot;

namespace Terra.Game.Interface;

/// <summary>The ✕ or the pin of a row: a small pale sign, larger to click than it looks.</summary>
internal sealed partial class NoticeMark : Control
{
    public const float Wide = 24;

    private const float High = 28;
    private const float SignSize = 15;
    private const float Swiftness = 12;

    private readonly Glyph _glyph;
    private readonly Action _press;
    private bool _isDown;

    public NoticeMark()
        : this(Sign.None, () => { }, () => new(""))
    {
    }

    public NoticeMark(Sign sign, Action press, Func<Tip> tip)
    {
        _press = press;
        _glyph = new(sign, SignSize) { Size = Vector2.One * SignSize, Position = new((Wide - SignSize) / 2, (High - SignSize) / 2), Modulate = Colors.Transparent };
        CustomMinimumSize = new(Wide, High);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(_glyph);
        MouseEntered += () =>
        {
            IsNear = true;
            TipLayer.Show(IsOff ? null : tip, this);
        };
        MouseExited += () =>
        {
            IsNear = false;
            TipLayer.Show(null, this);
        };
    }

    /// <summary>The pointer is on it.</summary>
    public bool IsNear { get; private set; }

    /// <summary>It does nothing, because its row is over.</summary>
    public bool IsOff { get; set; }

    /// <summary>How much of it is in sight, from 0 to 1.</summary>
    public float Strength { get; set; }

    public void Show(Color color, bool isSet) => _glyph.Color = isSet ? color : new Color(color, 0.99f);

    public override void _Process(double delta) =>
        _glyph.Modulate = new(1, 1, 1, Mathf.Lerp(_glyph.Modulate.A, IsOff ? 0 : Strength, 1 - Mathf.Exp(-Swiftness * (float)delta)));

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            var isClick = _isDown && !click.Pressed && IsNear;
            _isDown = click.Pressed;
            if (isClick && !IsOff && Strength > 0)
            {
                // Its words are about the row before the click.
                TipLayer.Show(null, this);
                _press();
            }
        }
        if (@event is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }
}
