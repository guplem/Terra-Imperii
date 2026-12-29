using Godot;
using Terra.Play.Diplomacy;
using Terra.Sim.Deals;

namespace Terra.Game.Interface;

/// <summary>The small parts of a deal. The window, the page of a neighbor and the messenger use the same ones, so a thing looks the same everywhere.</summary>
internal static class DealLook
{
    private const float ArrowSize = 26;

    /// <summary>Goods are painted things. All others are drawn signs, as if carved.</summary>
    public static Control Picture(IconStudio studio, DealPart part, float size)
    {
        var picture = part.Kind == DealKind.Goods ? TopBar.Picture(studio.Of(part.Load.Good), size) : (Control)new Glyph(SignOf(part.Kind), size - 4, Style.Ink) { CustomMinimumSize = Vector2.One * size };
        picture.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        return picture;
    }

    /// <summary>The two arrows between what goes and what comes.</summary>
    public static Glyph Arrows() => new(Sign.Trade, ArrowSize, Style.Ink) { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };

    /// <summary>A quiet box around the things that belong together.</summary>
    public static PanelContainer Box(Control inside, int margin = 7)
    {
        var box = Style.Box(new Color(Style.StoneLight, 0.45f), Style.Line);
        box.SetContentMarginAll(margin);
        var plate = Style.Quiet(new PanelContainer());
        plate.AddThemeStyleboxOverride("panel", box);
        plate.AddChild(inside);
        return plate;
    }

    /// <summary>The gold button of a deal, with a sign before its word.</summary>
    public static WordButton Gold(string name, string words, Sign sign, Action press, Tip tip, bool isOff = false)
    {
        Control[] parts = [.. sign == Sign.None ? (Control[])[] : [new Glyph(sign, 13, Style.Ink) { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }], Style.Text(words)];
        return TipLayer.For(new WordButton(Style.Row(5, parts), press, isOff) { Name = name, IsMain = true, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, AccessibilityName = tip.Title }, () => tip);
    }

    /// <summary>A large button at the end of the window, with its verb and what happens then.</summary>
    public static WordButton Button(string name, string verb, string line, float width, Action press, bool isMain = false, bool isOff = false)
    {
        Label Middle(Label label)
        {
            label.HorizontalAlignment = HorizontalAlignment.Center;
            return label;
        }
        var words = Style.Column(0, Middle(Style.Text(verb, Style.Lead)));
        words.Alignment = BoxContainer.AlignmentMode.Center;
        if (line.Length > 0)
        {
            words.AddChild(Middle(Style.Paragraph(line, width - 24, Style.Mark, Style.SoftInk)));
        }
        return new(words, press, isOff) { Name = name, IsMain = isMain, CustomMinimumSize = new(width, 0), AccessibilityName = line.Length > 0 ? $"{verb}. {line}" : verb };
    }

    private static Sign SignOf(DealKind kind) => kind switch
    {
        DealKind.Peace => Sign.Happy,
        DealKind.Knowledge => Sign.Knowledge,
        DealKind.Land => Sign.Pennant,
        DealKind.People => Sign.People,
        _ => Sign.Follow,
    };
}

/// <summary>An empty place with a plus on one side of the deal. A click opens the board, and then it is gold.</summary>
internal sealed partial class AddPlace : Control
{
    private const float High = 38;
    private const float Dash = 5;
    private readonly string _text = "";
    private readonly Action _press = () => { };
    private readonly bool _isOpen;
    private bool _isHovered;
    private bool _isDown;

    public AddPlace()
    {
    }

    public AddPlace(string text, float width, bool isOpen, Action press)
    {
        (_text, _press, _isOpen, AccessibilityName) = (text, press, isOpen, text);
        CustomMinimumSize = new(width, High);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            return;
        }
        AcceptEvent();
        var isClick = _isDown && !click.Pressed && _isHovered;
        _isDown = click.Pressed;
        QueueRedraw();
        if (isClick)
        {
            _press();
        }
    }

    public override void _Draw()
    {
        var place = new Rect2(Vector2.Zero, Size).Grow(-1);
        DrawRect(place, _isOpen ? Style.StoneActive : new Color(_isDown ? Style.StoneDown : Style.MarbleShade, _isHovered ? 0.7f : 0.35f));
        var line = _isOpen || _isHovered ? Style.Terracotta : new Color(Style.BronzeDark, 0.7f);
        Vector2[] corners = [place.Position, new(place.End.X, place.Position.Y), place.End, new(place.Position.X, place.End.Y)];
        for (var i = 0; i < corners.Length; i++)
        {
            DrawDashedLine(corners[i], corners[(i + 1) % corners.Length], line, 1.2f, Dash);
        }
        var font = GetThemeDefaultFont();
        DrawString(font, new(0, (Size.Y / 2) + (Style.Body * 0.34f)), $"+ {_text}", HorizontalAlignment.Center, Size.X, Style.Body, _isOpen || _isHovered ? Style.Ink : Style.SoftInk);
    }

    private void Hover(bool on)
    {
        (_isHovered, _isDown) = (on, _isDown && on);
        QueueRedraw();
    }
}

/// <summary>An empty place of a list with dashes and a word on how to fill it. It takes no click.</summary>
internal sealed partial class EmptyPlace : Control
{
    private const float High = 34;
    private const float Dash = 5;
    private readonly string _text = "";

    public EmptyPlace()
    {
    }

    public EmptyPlace(string text, float width)
    {
        (_text, AccessibilityName) = (text, text);
        CustomMinimumSize = new(width, High);
        Style.Quiet(this);
    }

    public override void _Draw()
    {
        var place = new Rect2(Vector2.Zero, Size).Grow(-1);
        DrawRect(place, new Color(Style.MarbleShade, 0.25f));
        Vector2[] corners = [place.Position, new(place.End.X, place.Position.Y), place.End, new(place.Position.X, place.End.Y)];
        for (var i = 0; i < corners.Length; i++)
        {
            DrawDashedLine(corners[i], corners[(i + 1) % corners.Length], new Color(Style.BronzeDark, 0.55f), 1.2f, Dash);
        }
        DrawString(GetThemeDefaultFont(), new(0, (Size.Y / 2) + (Style.Small * 0.34f)), _text, HorizontalAlignment.Center, Size.X, Style.Small, Style.SoftInk);
    }
}
