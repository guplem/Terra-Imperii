using Godot;

namespace Terra.Game.Interface;

/// <summary>What an empty tile waits for.</summary>
internal enum EmptyTile
{
    /// <summary>A hand with nothing in it.</summary>
    Thing,

    /// <summary>A free bed or a free place, which somebody takes alone.</summary>
    Person,

    /// <summary>A free place of work. A click sends somebody there.</summary>
    Job,
}

/// <summary>
/// A person, a place or a thing in the hands. The line around it says that a click leads there. An empty one is pale, and
/// it shows a free place, a free bed or an empty hand.
/// </summary>
internal sealed partial class Tile : Control
{
    /// <summary>The size in a panel.</summary>
    public const float Side = 44;

    private const float FlagSize = 19;
    private const float Inset = 3;
    private const float CornerSize = 22;
    private readonly Texture2D? _picture;
    private readonly EmptyTile _empty;
    private readonly Action? _press;
    private Panel? _flag;
    private bool _isHovered;
    private bool _isDown;

    /// <param name="picture">Its face or its building.</param>
    /// <param name="press">It leads to the thing. Null for a thing in the hands, which has no place of its own.</param>
    /// <param name="side">The width and the height.</param>
    public Tile(Texture2D? picture, Action? press = null, float side = Side)
    {
        (_picture, _press) = (picture, press);
        CustomMinimumSize = new(side, side);
        (SizeFlagsHorizontal, SizeFlagsVertical) = (SizeFlags.ShrinkBegin, SizeFlags.ShrinkBegin);
        FocusMode = FocusModeEnum.None;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        if (press is not null)
        {
            MouseDefaultCursorShape = CursorShape.PointingHand;
        }
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public Tile(EmptyTile empty, float side = Side, Action? press = null)
        : this(null, press, side) => _empty = empty;

    public Tile()
        : this(null)
    {
    }

    public Func<Tip>? Tip { get; init; }

    /// <summary>
    /// The pin on the upper corner, because the number stands on the lower one: the player decided this. Without it, the city decides. It is for a person, a building or a number.
    /// </summary>
    public bool HasPin
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            _flag?.QueueFree();
            _flag = null;
            if (!value)
            {
                return;
            }
            const float inner = FlagSize - 6;
            _flag = Style.Quiet(new Panel { Size = Vector2.One * FlagSize, Position = new(CustomMinimumSize.X - (FlagSize * 0.7f), -2) });
            _flag.AddThemeStyleboxOverride("panel", Style.Box(Style.StoneLight, Style.Line, FlagSize / 2));
            _flag.AddChild(new Glyph(Sign.Pin, inner, Style.TerracottaDark) { Size = Vector2.One * inner, Position = Vector2.One * 3 });
            AddChild(_flag);
        }
    }

    /// <summary>A right click. On a face, it fixes the person or releases them.</summary>
    public Action? Turn { get; init; }

    /// <summary>How many of the thing, when it is more than one.</summary>
    public string Number { get; init; } = "";

    /// <summary>It is a choice, and it is on: it is gold.</summary>
    public bool IsChosen { get; init; }

    /// <summary>A small picture on the other corner, such as the good that a carrier brings.</summary>
    public Texture2D? Corner
    {
        get;
        set
        {
            field = value;
            QueueRedraw();
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (Turn is not null && @event is InputEventMouseButton { ButtonIndex: MouseButton.Right } other)
        {
            // The order goes with the press, as everywhere else in the city. The end of the press must not reach the ground.
            AcceptEvent();
            if (other.Pressed)
            {
                Turn();
            }
            return;
        }
        if (_press is null || @event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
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
        var at = new Rect2(Vector2.Zero, Size).Grow(-1);
        if (_picture is null)
        {
            DrawStyleBox(Style.Box(new Color(Style.MarbleShade, _isDown ? 0.9f : 0.45f), _press is not null && _isHovered ? Style.Terracotta : new Color(Style.Bronze, 0.3f)), at);
            if (_empty == EmptyTile.Job)
            {
                // Four of them stand beside each other, so they are quiet until the mouse comes.
                var (middle, arm, ink) = (Size / 2, Size.X * 0.17f, new Color(Style.SoftInk, _isHovered ? 1 : 0.6f));
                DrawLine(middle - new Vector2(arm, 0), middle + new Vector2(arm, 0), ink, 2, true);
                DrawLine(middle - new Vector2(0, arm), middle + new Vector2(0, arm), ink, 2, true);
            }
            if (_empty == EmptyTile.Person)
            {
                // The shoulders and the head of nobody.
                var (part, ink) = (Size.X / 38, new Color(Style.SoftInk, 0.25f));
                DrawCircle(new Vector2(19, 15) * part, 4.5f * part, ink, true, -1, true);
                DrawArc(new Vector2(19, 32) * part, 8.5f * part, Mathf.Pi, Mathf.Tau, 16, ink, 3 * part, true);
            }
            return;
        }
        var canPress = _press is not null;
        var fill = _isDown ? Style.StoneDown : IsChosen ? Style.StoneActive : canPress ? new Color(Style.StoneLight, _isHovered ? 1 : 0.45f) : new Color(Style.Niche, 0.6f);
        DrawStyleBox(Style.Box(fill, IsChosen || (canPress && _isHovered) ? Style.Terracotta : Style.Line), at);
        var shift = _isDown ? 1.5f : 0;
        DrawTextureRect(_picture, new Rect2(Inset, Inset + shift, Size.X - (2 * Inset), Size.Y - (2 * Inset)), false);
        if (Number.Length > 0)
        {
            var wide = Style.WideOf(Number, Style.Mark) + 6;
            DrawStyleBox(Style.Box(Style.StoneLight, Style.Line), new Rect2(Size.X - wide - 1, Size.Y - 17, wide, 16));
            DrawString(GetThemeDefaultFont(), new(Size.X - wide + 2, Size.Y - 4), Number, HorizontalAlignment.Left, -1, Style.Mark, Style.Ink);
        }
        if (Corner is not null)
        {
            var place = new Rect2(-2, Size.Y - CornerSize + 2, CornerSize, CornerSize);
            DrawStyleBox(Style.Box(Style.StoneLight, Style.Line, CornerSize / 2), place);
            DrawTextureRect(Corner, place.Grow(-2), false);
        }
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        _isDown &= on;
        QueueRedraw();
        if (Tip is not null)
        {
            TipLayer.Show(on ? Tip : null, this);
        }
    }
}
