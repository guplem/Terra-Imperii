using Godot;
using Terra.Game.Play;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// The goods of a store as meters in two columns, because a store is about how full it is. In a workshop they are counts: what
/// goes in stands before the arrow, and what comes out behind it. A click on a good opens it, and then its two marks move.
/// Nobody has to open one: the city sets good numbers.
/// </summary>
internal sealed partial class ShelfList : VBoxContainer
{
    private const float PictureSide = 24;
    private const float NumberWide = 43;
    private const float SignSide = 16;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Entity _place;
    private readonly bool _hasAll;
    private readonly Func<ShelfRow, Tip> _tip;
    private readonly List<(ShelfGauge? Gauge, Action<string, Sign, Color> Say, HBoxContainer Line)> _lines = [];
    private Label? _least;
    private Label? _most;
    private Good _open;

    // A line that was there stays in its place, so nothing moves under the mouse when the numbers change.
    private readonly List<Good> _seen = [];
    private string _shape = "";
    private ShelfRow[] _rows = [];

    public ShelfList()
        : this(null!, null!, default, false, _ => new(""))
    {
    }

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="place">The store or the workplace.</param>
    /// <param name="hasAll">It shows also the goods that nobody uses here.</param>
    /// <param name="tip">What the mouse says over a line.</param>
    public ShelfList(PlayState play, IconStudio studio, Entity place, bool hasAll, Func<ShelfRow, Tip> tip)
    {
        (_play, _studio, _place, _hasAll, _tip) = (play, studio, place, hasAll, tip);
        AddThemeConstantOverride("separation", 0);
        Style.Quiet(this);
    }

    private Texts Texts => _play.Texts;

    /// <summary>Shows the numbers of now. A mark in the hand of the player stays there.</summary>
    public void Refresh()
    {
        if (_lines.Any(line => line.Gauge?.IsMoving == true))
        {
            return;
        }
        var all = _play.ShelvesOf(_place);
        _seen.AddRange(ShelfRows.Order(all, _hasAll).Where(good => !_seen.Contains(good)));
        var places = _hasAll ? _seen : [.. _seen.Take(ShelfRows.MostMeters)];
        var rows = places.Select(good => all.FirstOrDefault(row => row.Good == good)).OfType<ShelfRow>().ToArray();
        var shape = $"{_open}|{string.Join(',', rows.Select(row => $"{row.Good}{(row.Good == _open ? row.IsOwn : "")}{row.Room}"))}";
        _rows = rows;
        if (shape != _shape)
        {
            _shape = shape;
            Build();
        }
        foreach (var line in _lines)
        {
            if (rows.FirstOrDefault(row => $"Good{row.Good}" == line.Line.Name || $"Open{row.Good}" == line.Line.Name) is { } row)
            {
                Say(row, line);
            }
        }
    }

    // In a list with a scroll, the open one can be above the part that shows.
    private void ShowTop()
    {
        Node? around = this;
        while (around is not null and not ScrollPart)
        {
            around = around.GetParent();
        }
        if (_open != Good.None && around is ScrollPart scroll)
        {
            scroll.MoveTo(this);
        }
    }

    private void Build()
    {
        Style.Clear(this);
        _lines.Clear();
        (_least, _most) = (null, null);

        // The open one stands above the others, so these stay below the mouse: the panel grows to the top.
        if (_rows.FirstOrDefault(row => row.Good == _open) is { } open)
        {
            AddChild(Line(open, true));
            AddChild(Inside(open));
        }
        ShelfRow[] made = [.. _rows.Where(row => row.IsMade)];
        ShelfRow[] rest = [.. _rows.Where(row => !row.IsMade)];
        if (made.Length > 0 && rest.Length > 0)
        {
            var into = Column(made);
            into.Alignment = AlignmentMode.Center;
            AddChild(Style.Row(12, Column(rest), new Glyph(Interface.Sign.Into, 20, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, into));
            return;
        }
        if (!IsStore)
        {
            var flow = Style.Quiet(new HFlowContainer());
            foreach (var row in _rows)
            {
                flow.AddChild(Line(row, false));
            }
            AddChild(flow);
            return;
        }
        var grid = Style.Quiet(new GridContainer { Columns = 2 });
        grid.AddThemeConstantOverride("h_separation", 24);
        grid.AddThemeConstantOverride("v_separation", 0);
        foreach (var row in _rows)
        {
            grid.AddChild(Line(row, false));
        }
        if (_rows.Length == 1)
        {
            grid.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        }
        AddChild(grid);
    }

    private bool IsStore => Sim.Buildings.Storage.IsStore(_play.World, _place);

    private VBoxContainer Column(IEnumerable<ShelfRow> rows) => Style.Column(0, [.. rows.Select(row => Line(row, false))]);

    private HBoxContainer Line(ShelfRow row, bool isOpen)
    {
        HBoxContainer line;
        if (!isOpen && !IsStore)
        {
            var count = new CountPart(TopBar.Picture(_studio.Of(row.Good), PictureSide), TopBar.Capital(row.Name));
            _lines.Add((null, count.Set, line = count));
        }
        else
        {
            line = Bar(row, isOpen);
        }
        (line.Name, line.SizeFlagsHorizontal) = ($"{(isOpen ? "Open" : "Good")}{row.Good}", _lines[^1].Gauge is null ? SizeFlags.ShrinkBegin : SizeFlags.ExpandFill);
        TipLayer.For(line, () => _rows.FirstOrDefault(now => now.Good == row.Good) is { } now ? _tip(now) : new(""));
        if (row.CanChoose)
        {
            line.MouseDefaultCursorShape = CursorShape.PointingHand;
            line.GuiInput += input =>
            {
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && _rows.FirstOrDefault(now => now.Good == row.Good) is { } mine)
                {
                    // As on a face: it fixes the numbers of now, or gives them back to the city.
                    if (mine.IsOwn)
                    {
                        _play.FreeShelf(_place, mine.Good);
                    }
                    else
                    {
                        _play.FixShelf(_place, mine);
                    }
                    line.AcceptEvent();
                }
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    _open = isOpen || row.Good == _open ? Good.None : row.Good;
                    line.AcceptEvent();
                    Callable.From(() =>
                    {
                        if (IsInstanceValid(this) && IsInsideTree())
                        {
                            Refresh();
                            ShowTop();
                        }
                    }).CallDeferred();
                }
            };
        }
        return line;
    }

    private HBoxContainer Bar(ShelfRow row, bool isOpen)
    {
        var gauge = new ShelfGauge(row, isOpen, Move);
        var number = Style.Text("", Style.Small);
        number.HorizontalAlignment = HorizontalAlignment.Right;
        number.CustomMinimumSize = new(NumberWide, 0);

        // The sign keeps its place, so all bars have the same length.
        var sign = new Glyph(Interface.Sign.Warning, SignSide, Style.Care) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var line = Style.Row(7, TopBar.Picture(_studio.Of(row.Good), PictureSide), gauge, sign, number);
        _lines.Add((gauge, Say, line));
        return line;

        void Say(string text, Sign mark, Color ink)
        {
            number.Text = text;
            number.AddThemeColorOverride("font_color", mark == Interface.Sign.Warning ? ink : Style.Ink);
            (sign.Sign, sign.Color) = (mark, ink);
            sign.Modulate = mark == Interface.Sign.None ? Colors.Transparent : Colors.White;
        }
    }

    // Below the bar of the open one: both numbers, and the ways back to the numbers of the city.
    private HBoxContainer Inside(ShelfRow row)
    {
        _most = Style.Text("", Style.Small);
        var numbers = Style.Row(Style.Apart);
        if (row.HasLeast)
        {
            numbers.AddChild(_least = Style.Text("", Style.Small));
        }
        numbers.AddChild(_most);
        numbers.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        numbers.CustomMinimumSize = new(0, 28);
        if (row.IsOwn)
        {
            void Way(string name, string key, Action press) => numbers.AddChild(TipLayer.For(
                new PageTab(Texts[key], false, press, Style.Small) { Name = name, SizeFlagsVertical = SizeFlags.ShrinkCenter }, () => new(Texts[key], Texts[$"{key}.help"])));
            if (_play.ShelvesAlike(_place, row.Good) > 1)
            {
                Way("ShelfAll", "shelf.for-all", () => _play.FixShelf(_place, _rows.First(now => now.Good == row.Good), true));
            }
            Way("ShelfFree", "shelf.free", () => _play.FreeShelf(_place, row.Good));
        }
        return numbers;
    }

    private void Move(ShelfRow row, bool isEnd)
    {
        Say(row);
        if (isEnd)
        {
            _play.FixShelf(_place, row);
        }
    }

    // A pin says that the player chose the numbers. What is missing is more important.
    private void Say(ShelfRow row, (ShelfGauge? Gauge, Action<string, Sign, Color> Say, HBoxContainer Line) line)
    {
        line.Gauge?.Set(row);
        var text = row.Most == 0 || row.Held > row.Most ? $"{row.Held}" : line.Gauge is null ? Texts["goods.of", row.Held, row.Most] : $"{row.Held}/{row.Most}";
        var (sign, ink) = row.IsMissing ? (Interface.Sign.Warning, Style.Care) : row.IsOwn ? (Interface.Sign.Pin, Style.TerracottaDark) : (Interface.Sign.None, Style.Ink);
        line.Say(text, sign, ink);
        line.Line.AccessibilityName = $"{row.Name}: {text}. {row.Rule}";
        if (row.Good == _open)
        {
            Say(row);
        }
    }

    private void Say(ShelfRow row)
    {
        _least?.SetText(Texts["shelf.least", row.Least]);
        _most?.SetText(Texts[IsStore ? "shelf.goal" : "shelf.most", row.Most]);
    }
}
