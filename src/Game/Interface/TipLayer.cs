using Godot;

namespace Terra.Game.Interface;

/// <summary>Shows one tooltip beside the control below the pointer. It stays inside the screen.</summary>
internal sealed partial class TipLayer : Control
{
    private const float Wait = 0.22f;
    /// <summary>The room at the edge. The menu of buildings has the same, so its card has the same edges.</summary>
    public const int Around = 14;
    private const float UsualWidth = 290;

    // A stage has only a few words, so its card is small and stands right above its name, with a point to it.
    private const float SmallWidth = 210;
    private const float PointWide = 9;
    private const float PointHigh = 8;

    /// <summary>The card of a building and its menu have this room, so that most rows stay on one line.</summary>
    public const float CardWidth = 410;

    private const float CardGap = 11;

    /// <summary>The top bar, which the card leaves free.</summary>
    private const float TopBarHeight = 60;

    // Each menu has its own on its canvas. The one of the city lies on a canvas over all panels, so it serves all other controls.
    private static readonly List<TipLayer> Layers = [];

    private readonly MarblePlate _plate = Style.Quiet(new MarblePlate(Around) { Name = "Tip" });
    private readonly Polygon2D _point = new() { Polygon = [new(-PointWide, -1), new(PointWide, -1), new(0, PointHigh)], Visible = false };
    private Func<Tip>? _tip;
    private Control? _over;
    private bool _isNear;
    private Tip? _shown;
    private float _waited;
    private float _width = UsualWidth;

    /// <summary>It is the one of the city, for each control with no layer on its own canvas.</summary>
    public bool IsOfCity { get; init; }

    /// <summary>The pictures of the goods. A menu shows no goods and has none.</summary>
    public IconStudio? Studio { get; init; }

    public override void _Ready()
    {
        Layers.Add(this);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_plate);
        _plate.Visible = false;
        AddChild(_point);
    }

    public override void _ExitTree() => Layers.Remove(this);

    /// <summary>Shows the words of a control, or nothing when there are none.</summary>
    /// <param name="isNear">It stays beside the control itself, also over the same plate.</param>
    public static void Show(Func<Tip>? tip, Control over, bool isNear = false)
    {
        var canvas = over.GetCanvasLayerNode();
        if ((Layers.Find(each => each.GetCanvasLayerNode() == canvas) ?? Layers.Find(each => each.IsOfCity)) is not { } layer || (tip is null && layer._over != over))
        {
            return;
        }
        (layer._tip, layer._over, layer._isNear, layer._shown, layer._waited) = (tip, over, isNear, null, 0);
        layer._plate.IsOpen = false;
    }

    /// <summary>Gives a tooltip to a control that is no button.</summary>
    public static T For<T>(T control, Func<Tip> tip, bool isNear = false)
        where T : Control
    {
        control.MouseFilter = MouseFilterEnum.Stop;
        control.MouseEntered += () => Show(tip, control, isNear);
        control.MouseExited += () => Show(null, control);
        return control;
    }

    public override void _Process(double delta)
    {
        _point.Visible = false;
        if (_tip is null || _over is null || !IsInstanceValid(_over) || !_over.IsVisibleInTree())
        {
            (_tip, _plate.IsOpen) = (null, false);
            return;
        }
        _waited += (float)delta;
        if (_waited < Wait)
        {
            return;
        }

        // It goes beside the whole plate of the button, so that it never hides the other buttons.
        var plate = _isNear ? null : _over.GetParent();
        while (plate is not null and not MarblePlate)
        {
            plate = plate.GetParent();
        }
        var menu = plate is MarblePlate { HasWideTips: true } wide ? wide.GetGlobalRect() : new Rect2();
        var now = _tip();
        var width = now.Card is not null ? CardWidth : now.Progress is not null ? SmallWidth : menu.HasArea() ? menu.Size.X - (2 * Around) : UsualWidth;
        if (now != _shown || width != _width)
        {
            _width = width;
            _shown = now;
            Fill(now);
            if (now.Card is not null && _plate.GetCombinedMinimumSize().Y > menu.Position.Y - CardGap - TopBarHeight)
            {
                Fill(now, true);
            }
        }
        _plate.ResetSize();

        // A long list of conditions with very large letters can be higher than the screen. Nothing of it may be cut.
        _plate.Scale = Vector2.One * Mathf.Min(1, (Size.Y - 12) / _plate.Size.Y);
        var size = _plate.Size * _plate.Scale;
        var over = _over.GetGlobalRect();
        var isLow = over.GetCenter().Y > Size.Y / 2;

        if (menu.HasArea())
        {
            // The words stand right above the menu, with the same right edge. A small one points to its own button.
            if (now.Progress is not null)
            {
                _plate.Position = Style.Inside(new(over.GetCenter().X - (size.X / 2), over.Position.Y - PointHigh - size.Y), size, Size);
                (_point.Position, _point.Color, _point.Visible) = (new(over.GetCenter().X, _plate.Position.Y + size.Y), Style.Marble.Lerp(Style.MarbleShade, 0.55f), true);
                _plate.IsOpen = true;
                return;
            }
            _plate.Position = Style.Inside(new(menu.End.X - size.X, menu.Position.Y - size.Y - CardGap), size, Size);
            _plate.IsOpen = true;
            return;
        }
        if (plate is MarblePlate { IsPage: true })
        {
            // A page is large, so the words stand at the left of their line, or at its right when there is no room.
            var left = over.Position.X - size.X - 12;
            _plate.Position = Style.Inside(new(left < 8 ? over.End.X + 12 : left, over.GetCenter().Y - (size.Y / 2)), size, Size);
            _plate.IsOpen = true;
            return;
        }
        if (plate is MarblePlate page && (page.HasTipsBeside || page.Size.Y * page.Scale.Y > Size.Y / 2))
        {
            // The panel of the selection stays whole: the player reads it together with the tip.
            if (page.HasTipsBeside || page is SelectionPanel)
            {
                var list = page.GetGlobalRect();
                over = new Rect2(list.Position.X, over.Position.Y, list.Size.X, over.Size.Y);
            }

            // A page of the city begins at the left, so the words go to the right of it when they fit there.
            var right = over.End.X + 12;
            _plate.Position = Style.Inside(new(right + size.X > Size.X - 8 ? over.Position.X - size.X - 12 : right, over.GetCenter().Y - (size.Y / 2)), size, Size);
            _plate.IsOpen = true;
            return;
        }
        if (plate is MarblePlate around)
        {
            over = new Rect2(over.Position.X, around.GetGlobalRect().Position.Y, over.Size.X, around.Size.Y);
        }
        var place = new Vector2(over.GetCenter().X - (size.X / 2), isLow ? over.Position.Y - size.Y - 8 : over.End.Y + 8);
        _plate.Position = Style.Inside(place, size, Size);
        _plate.IsOpen = true;
    }

    // A small card is as wide as its words.
    private Label Narrow(string text, Color color)
    {
        var line = Style.Text(text, Style.Body, color);
        if (line.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, line.GetThemeFontSize("font_size")).X <= _width)
        {
            return line;
        }
        line.Free();
        return Style.Sentence(text, _width, Style.Body, color);
    }

    private void Fill(Tip tip, bool isTight = false)
    {
        Style.Clear(_plate);
        var lines = Style.Column(4);

        // One sentence alone is no title.
        var isAlone = tip == new Tip(tip.Title);
        var head = Style.Row(10, isAlone ? Style.Text(tip.Title, Style.Body, Style.Ink) : Style.Text(tip.Title, tip.Card is null ? Style.Name : Style.Part, Style.TerracottaDark, true));
        if (tip.Key.Length > 0)
        {
            head.AddChild(Style.KeyChip(tip.Key));
        }
        Label? have = null;
        if (tip.Card is { Have.Length: > 0 } counted)
        {
            have = Style.Text(counted.Have, Style.Body, Style.SoftInk);
            (have.SizeFlagsHorizontal, have.HorizontalAlignment) = (SizeFlags.ExpandFill, HorizontalAlignment.Right);
            head.AddChild(have);
        }
        lines.AddChild(head);
        void Add(string text, Color color)
        {
            if (text.Length > 0)
            {
                lines.AddChild(tip.Progress is null ? Style.Paragraph(text, _width, Style.Body, color) : Narrow(text, color));
            }
        }
        if (tip.Card is { } card)
        {
            if (card.Block.Length > 0)
            {
                lines.AddChild(Style.Row(6, card.IsLocked ? new Glyph(Sign.Lock, 17) : new Glyph(Sign.Warning, 16, Style.Care), Style.Paragraph(card.Block, _width - 22, Style.Body, Style.Care)));
            }
            Add(card.About, Style.Ink);
            var rows = new CardRows(Studio, card.Rows, _width, isTight);
            if (!isTight)
            {
                lines.AddChild(Style.Quiet(new Control { CustomMinimumSize = new(0, 1) }));
            }
            lines.AddChild(rows);
            Add(card.Note, Style.SoftInk);
        }
        if (tip.Progress is { } progress)
        {
            var number = Style.Text(progress.Number);
            number.AddThemeFontOverride("font", Style.Strong);
            var bar = new MeterBar();
            bar.Set(progress.Bar);
            lines.AddChild(Style.Row(5, new Glyph(Sign.Person, 18), number, Style.Text(progress.Unit)));
            lines.AddChild(bar);
        }

        // What is missing comes first. What the stage will bring is the smaller news.
        Add(tip.Body, tip.Progress is null ? Style.Ink : Style.SoftInk);
        foreach (var line in tip.Conditions.Lines)
        {
            lines.AddChild(line.IsMet is not { } isMet ? Style.Paragraph(line.Text, _width, Style.Body, line.IsTitle ? Style.TerracottaDark : Style.Ink)
                : Style.Row(6, new Glyph(isMet ? Sign.Done : Sign.Warning, 15, isMet ? Style.Good : Style.Care), Style.Paragraph(line.Text, _width - 21, Style.Body, isMet ? Style.SoftInk : Style.Ink)));
        }
        if (tip.Goods.Lines.Count > 0 && Studio is not null)
        {
            lines.AddChild(new GoodTable(Studio, _width).With(tip.Goods.Lines));
        }
        Add(tip.Price, Style.SoftInk);
        Add(tip.Missing, Style.Bad);
        _plate.AddChild(lines);
        if (have is not null && head.GetCombinedMinimumSize().X > _width)
        {
            // Beside a long name there is no room, so the number goes below it.
            head.RemoveChild(have);
            lines.AddChild(have);
            lines.MoveChild(have, 1);
        }
    }
}
