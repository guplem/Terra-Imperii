using Godot;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Play.Keys;

namespace Terra.Game.Interface;

/// <summary>
/// The types of the menu of buildings, as the paper tabs of a book at its left side. No tab ever moves: one with nothing in
/// the open stage is pale.
/// </summary>
internal sealed partial class TypeTabs : Control
{
    /// <summary>How far the open tab stands out of the plate.</summary>
    public const float Out = 48;

    private const float Between = 5;
    private const float KeyRoom = 30;
    private const float KeyAir = 7;
    private const float LeastHigh = 26;
    private const float MostHigh = 42;

    public TypeTabs()
        : this(null!, 0)
    {
    }

    /// <param name="room">The height for all tabs and the key below them.</param>
    public TypeTabs(PlayState play, float room)
    {
        Style.Quiet(this);
        if (play is null)
        {
            return;
        }
        var (texts, menu, top) = (play.Texts, play.Menu, 0f);
        var types = Enum.GetValues<MenuType>();
        var high = Mathf.Clamp(Mathf.Floor((room - KeyRoom) / types.Length) - Between, LeastHigh, MostHigh);
        foreach (var type in types)
        {
            var isEmpty = BuildMenu.IsEmpty(play.World, type, menu.Stage);
            var from = isEmpty && BuildMenu.FirstStage(play.World, type) is { } stage ? menu.Stages[stage].Name : null;
            AddChild(new TypeTab(SignOf(type), type == menu.Type, isEmpty, high, () => menu.TakeType(type), () => new(
                texts[$"menu.{type}"],
                from is null ? texts["menu.type.help"] : texts["menu.type.from", texts[$"stage.{from}"]]))
            {
                Name = $"Type{type}",
                AccessibilityName = texts[$"menu.{type}"],
                Position = new(Out - TypeTab.Wide(type == menu.Type), top),
            });
            top += high + Between;
        }
        var key = Style.KeyChip(texts.KeyOf(KeyActions.NextMenuType));
        AddChild(key);
        key.ResetSize();
        key.Position = new(Out - key.GetCombinedMinimumSize().X - KeyAir, top + 3);

        // The letters have their size only in the scene.
        key.Resized += () => key.Position = new(Out - key.Size.X - KeyAir, key.Position.Y);
    }

    private static Sign SignOf(MenuType type) => type switch
    {
        MenuType.Essentials => Sign.Home,
        MenuType.Food => Sign.Food,
        MenuType.Materials => Sign.Rock,
        MenuType.Workshops => Sign.Build,
        MenuType.Ways => Sign.Feet,
        MenuType.Community => Sign.People,
        _ => Sign.Attack,
    };
}

/// <summary>One paper tab. The open one is gold, and it stands out a little farther.</summary>
internal sealed partial class TypeTab : Control
{
    private const float SignShare = 0.68f;
    private const float Farther = 6;

    // The open tab covers the line of the plate, so both are one sheet.
    private const float Over = 2;
    private const int Corner = 6;

    private readonly bool _isOpen;
    private readonly bool _isEmpty;
    private readonly Action _press;
    private readonly Func<Tip> _tip;
    private bool _isHovered;
    private bool _isDown;

    public TypeTab()
        : this(Sign.None, false, false, 30, () => { }, () => new(""))
    {
    }

    public TypeTab(Sign sign, bool isOpen, bool isEmpty, float high, Action press, Func<Tip> tip)
    {
        (_isOpen, _isEmpty, _press, _tip) = (isOpen, isEmpty, press, tip);
        Size = CustomMinimumSize = new(Wide(isOpen) + (isOpen ? Over : 0), high);
        MouseDefaultCursorShape = isEmpty ? CursorShape.Arrow : CursorShape.PointingHand;
        var side = Mathf.Round(high * SignShare);
        AddChild(new Glyph(sign, side, isEmpty ? new Color(Style.Ink, 0.35f) : Style.Ink) { Size = Vector2.One * side, Position = new(Mathf.Round((Wide(isOpen) - side) / 2), Mathf.Round((high - side) / 2)) });
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public static float Wide(bool isOpen) => TypeTabs.Out - (isOpen ? 0 : Farther);

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            var isClick = _isDown && !click.Pressed && _isHovered;
            _isDown = click.Pressed;
            QueueRedraw();
            AcceptEvent();
            if (isClick)
            {
                _press();
            }
        }
    }

    public override void _Draw()
    {
        var fill = _isOpen ? Style.StoneActive : _isHovered && !_isEmpty ? Style.StoneLight : Style.MarbleShade;
        var paper = Style.Box(fill, _isOpen || (_isHovered && !_isEmpty) ? Style.Terracotta : Style.BronzeDark.Lerp(Style.Marble, _isEmpty ? 0.5f : 0.15f));
        (paper.CornerRadiusTopLeft, paper.CornerRadiusBottomLeft, paper.CornerRadiusTopRight, paper.CornerRadiusBottomRight) = (Corner, Corner, 0, 0);
        paper.BorderWidthRight = 0;
        (paper.ShadowColor, paper.ShadowSize, paper.ShadowOffset) = (new Color(Style.Shadow, 0.22f), 4, new(-1, 2));
        DrawStyleBox(paper, new Rect2(Vector2.Zero, Size));
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        _isDown &= on;
        QueueRedraw();
        TipLayer.Show(on ? _tip : null, this);
    }
}
