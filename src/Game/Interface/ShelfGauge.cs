using Godot;
using Terra.Play.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// The bar of a good in a place. The color shows what is there, a mark below the bar the least, and a mark above it the most.
/// In an open line, the player moves the marks.
/// </summary>
internal sealed partial class ShelfGauge : Control
{
    private const float BarHigh = 7;
    private const float SmallMark = 5;
    private const float LargeMark = 11;
    private const float Closed = 21;
    private const float Open = 40;

    private readonly bool _isOpen;
    private readonly Action<ShelfRow, bool> _move;
    private readonly ShelfMark? _least;
    private readonly ShelfMark? _most;
    private ShelfRow _row;

    public ShelfGauge()
        : this(null!, false, (_, _) => { })
    {
    }

    /// <param name="row">The good.</param>
    /// <param name="isOpen">The marks can move.</param>
    /// <param name="move">It gets the new numbers, and whether the mouse let go.</param>
    public ShelfGauge(ShelfRow row, bool isOpen, Action<ShelfRow, bool> move)
    {
        (_row, _isOpen, _move) = (row, isOpen, move);
        CustomMinimumSize = new(80, isOpen ? Open : Closed);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
        if (!isOpen || row is null)
        {
            return;
        }
        if (row.HasLeast)
        {
            AddChild(_least = Mark(false));
        }
        AddChild(_most = Mark(true));
        Resized += Place;
    }

    /// <summary>The player holds a mark, so nothing else may change the numbers.</summary>
    public bool IsMoving => _least?.IsHeld == true || _most?.IsHeld == true;

    public void Set(ShelfRow row)
    {
        if (row != _row)
        {
            _row = row;
            Place();
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var top = Top;
        float At(int number) => X(number);
        DrawStyleBox(Style.Box(Style.HollowDark, Style.HollowDark, 3, 0), new Rect2(0, top, Mathf.Max(At(_row.Most), 1), BarHigh));
        if (_row.Most < _row.Room)
        {
            // This part of the shelf stays empty.
            DrawStyleBox(Style.Box(Colors.Transparent, new Color(Style.HollowDark, 0.9f), 3, 1), new Rect2(0, top, Size.X, BarHigh));
        }
        if (_row.Held > 0)
        {
            DrawStyleBox(Style.Box(Style.Terracotta, Style.Terracotta, 3, 0), new Rect2(0, top, Mathf.Max(3, At(Math.Min(_row.Held, _row.Room))), BarHigh));
        }
        var ink = _row.IsOwn ? Style.TerracottaDark : Style.SoftInk;
        var size = _isOpen ? LargeMark : SmallMark;
        if (_row.HasLeast && (_isOpen || _row.IsOwn || (_row.Least > 0 && _row.Least < _row.Most)))
        {
            Triangle(new(At(_row.Least), top + BarHigh + 1), size, 1, ink);
        }
        if (_isOpen || _row.Most < _row.Room)
        {
            Triangle(new(At(_row.Most), top - 1), size, -1, ink);
        }
    }

    private float Top => (Size.Y - BarHigh) / 2;

    // A mark at an end keeps half of its width on the bar.
    private float X(int number) => _row.Room == 0 ? 0 : Size.X * number / _row.Room;

    private void Triangle(Vector2 tip, float size, float side, Color ink)
    {
        var half = size * 0.62f;
        var x = Mathf.Clamp(tip.X, half, Size.X - half);
        Vector2[] corners = [new(x, tip.Y), new(x + half, tip.Y + (size * side)), new(x - half, tip.Y + (size * side))];
        DrawColoredPolygon(corners, ink);
        DrawPolyline([.. corners, corners[0]], ink, 1, true);
    }

    private ShelfMark Mark(bool isMost) => new((share, isEnd) =>
    {
        Set(ShelfRows.Move(_row, isMost, share) with { IsOwn = true });
        _move(_row, isEnd);
    })
    { Name = $"{(isMost ? "Most" : "Least")}{_row.Good}" };

    private void Place()
    {
        void Put(ShelfMark? mark, int number, float y)
        {
            if (mark is not null)
            {
                mark.Tip = X(number);
                mark.Size = new(26, LargeMark + 6);
                mark.Position = new(Mathf.Clamp(X(number), 7, Size.X - 7) - 13, y);
            }
        }
        Put(_least, _row.Least, Top + BarHigh - 1);
        Put(_most, _row.Most, Top - LargeMark - 5);
    }
}

/// <summary>The place where the mouse takes a mark. The gauge draws it.</summary>
internal sealed partial class ShelfMark : Control
{
    private readonly Action<float, bool> _move;
    private bool _hasMoved;

    // How far from the tip of the mark the mouse took it. The mark must not jump then.
    private float _aside;

    public ShelfMark()
        : this((_, _) => { })
    {
    }

    /// <param name="move">It gets the place on the bar, from 0 to 1, and whether the mouse let go.</param>
    public ShelfMark(Action<float, bool> move)
    {
        _move = move;
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.Hsize;
    }

    public bool IsHeld { get; private set; }

    /// <summary>The place of its number on the bar.</summary>
    public float Tip { get; set; }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            var wasHeld = IsHeld;
            IsHeld = button.Pressed;
            if (IsHeld)
            {
                _aside = Tip - Position.X - button.Position.X;
            }
            AcceptEvent();

            // A click with no movement changes nothing.
            if (wasHeld && !IsHeld && _hasMoved)
            {
                _move(Share(button), true);
            }
            _hasMoved = false;
        }
        else if (input is InputEventMouseMotion motion && IsHeld)
        {
            _hasMoved = true;
            _move(Share(motion), false);
            AcceptEvent();
        }
    }

    // The mark moves with the mouse, so its own place counts too.
    private float Share(InputEventMouse mouse) => Mathf.Clamp((Position.X + mouse.Position.X + _aside) / Mathf.Max(1, GetParent<Control>().Size.X), 0, 1);
}
