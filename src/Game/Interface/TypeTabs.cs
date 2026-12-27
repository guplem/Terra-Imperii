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
    public const float Out = 42;

    private const float Between = 2;

    public TypeTabs()
        : this(null!)
    {
    }

    public TypeTabs(PlayState play)
    {
        Style.Quiet(this);
        if (play is null)
        {
            return;
        }
        var (texts, menu, top) = (play.Texts, play.Menu, 0f);
        foreach (var type in Enum.GetValues<MenuType>())
        {
            var isEmpty = BuildMenu.IsEmpty(play.World, type, menu.Stage);
            var from = isEmpty && BuildMenu.FirstStage(play.World, type) is { } stage ? menu.Stages[stage].Name : null;
            AddChild(new TypeTab(SignOf(type), type == menu.Type, isEmpty, () => menu.TakeType(type), () => new(
                texts[$"menu.{type}"],
                from is null ? texts["menu.type.help"] : texts["menu.type.from", texts[$"stage.{from}"]]))
            {
                Name = $"Type{type}",
                AccessibilityName = texts[$"menu.{type}"],
                Position = new(Out - TypeTab.Wide(type == menu.Type), top),
            });
            top += TypeTab.High + Between;
        }
        var key = Style.KeyChip(texts.KeyOf(KeyActions.NextMenuType));
        AddChild(key);
        key.ResetSize();
        key.Position = new(Out - key.Size.X - 5, top + 2);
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
    public const float High = 30;
    private const float SignSide = 20;
    private const float Farther = 5;
    private const int Corner = 6;

    private readonly bool _isOpen;
    private readonly bool _isEmpty;
    private readonly Action _press;
    private readonly Func<Tip> _tip;
    private bool _isHovered;
    private bool _isDown;

    public TypeTab()
        : this(Sign.None, false, false, () => { }, () => new(""))
    {
    }

    public TypeTab(Sign sign, bool isOpen, bool isEmpty, Action press, Func<Tip> tip)
    {
        (_isOpen, _isEmpty, _press, _tip) = (isOpen, isEmpty, press, tip);
        Size = CustomMinimumSize = new(Wide(isOpen), High);
        MouseDefaultCursorShape = isEmpty ? CursorShape.Arrow : CursorShape.PointingHand;
        AddChild(new Glyph(sign, SignSide, isEmpty ? new Color(Style.Ink, 0.35f) : Style.Ink) { Size = Vector2.One * SignSide, Position = new((Size.X - SignSide) / 2, (High - SignSide) / 2) });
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
        var paper = Style.Box(fill, _isOpen || (_isHovered && !_isEmpty) ? Style.Terracotta : new Color(Style.BronzeDark, 0.55f));
        (paper.CornerRadiusTopLeft, paper.CornerRadiusBottomLeft, paper.CornerRadiusTopRight, paper.CornerRadiusBottomRight) = (Corner, Corner, 0, 0);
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
