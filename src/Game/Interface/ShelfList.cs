using Godot;
using Terra.Game.Play;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// The goods of a store or a workplace, one line for each. A click on a line opens it, and then its two marks move. Nobody
/// has to open one: the city sets good numbers.
/// </summary>
internal sealed partial class ShelfList : VBoxContainer
{
    private const float PictureSide = 22;
    private const float NumberWide = 66;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Entity _place;
    private readonly float _width;
    private readonly Func<ShelfRow, Tip> _tip;
    private readonly List<(ShelfGauge Gauge, Label Number, Glyph? Warning)> _lines = [];
    private Label? _least;
    private Label? _most;
    private Label? _note;
    private Good _open;

    // A line that was there stays, so nothing moves under the mouse when the last unit goes away.
    private readonly HashSet<Good> _seen = [];
    private bool _hasAll;
    private string _shape = "";
    private IReadOnlyList<ShelfRow> _rows = [];

    public ShelfList()
        : this(null!, null!, default, 0, _ => new(""))
    {
    }

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="place">The store or the workplace.</param>
    /// <param name="width">The room for a line.</param>
    /// <param name="tip">What the mouse says over a line.</param>
    public ShelfList(PlayState play, IconStudio studio, Entity place, float width, Func<ShelfRow, Tip> tip)
    {
        (_play, _studio, _place, _width, _tip) = (play, studio, place, width, tip);
        AddThemeConstantOverride("separation", 0);
        CustomMinimumSize = new(width, 0);
        Style.Quiet(this);
    }

    private Texts Texts => _play.Texts;

    /// <summary>Shows the numbers of now. A mark in the hand of the player stays there.</summary>
    public void Refresh()
    {
        if (_lines.Any(line => line.Gauge.IsMoving))
        {
            return;
        }
        var all = _play.ShelvesOf(_place);
        _seen.UnionWith(all.Where(row => row.IsUsed || row.Good == _open).Select(row => row.Good));
        var rows = all.Where(row => _hasAll || _seen.Contains(row.Good)).ToArray();
        var shape = $"{_open}|{_hasAll}|{all.Count}|{string.Join(',', rows.Select(row => $"{row.Good}{(row.Good == _open ? row.IsOwn : "")}{row.Room}"))}";
        _rows = rows;
        if (shape != _shape)
        {
            _shape = shape;
            Build(all.Count > rows.Length || _hasAll);
        }
        foreach (var (row, line) in rows.Zip(_lines))
        {
            Say(row, line);
        }
        if (rows.FirstOrDefault(row => row.Good == _open) is { } open)
        {
            Say(open);
        }
    }

    private void Build(bool hasMore)
    {
        Style.Clear(this);
        _lines.Clear();
        (_least, _most, _note) = (null, null, null);
        var titles = _rows.Select(row => row.Title).Where(title => title.Length > 0).Distinct().ToArray();
        var titleWide = titles.Select(title => Style.Text(title, Style.Small)).Select(label =>
        {
            var wide = label.GetCombinedMinimumSize().X;
            label.Free();
            return wide;
        }).DefaultIfEmpty().Max();
        var before = "";
        foreach (var row in _rows)
        {
            var isOpen = row.Good == _open;
            var gauge = new ShelfGauge(row, isOpen, Move);
            var number = Style.Text("", Style.Small);
            number.HorizontalAlignment = HorizontalAlignment.Right;
            number.CustomMinimumSize = new(NumberWide, 0);
            var head = Style.Row(Style.Near);
            Glyph? warning = titleWide > 0 ? new(Interface.Sign.Warning, 15, Style.Care) : null;
            if (titleWide > 0)
            {
                var title = Style.Text(row.Title == before ? "" : row.Title, Style.Small, Style.SoftInk);
                title.CustomMinimumSize = new(titleWide, 0);
                before = row.Title;
                head.AddChild(title);
            }
            head.AddChild(TopBar.Picture(_studio.Of(row.Good), PictureSide));
            head.AddChild(gauge);
            if (warning is not null)
            {
                // It keeps its place, so all bars of a workshop have the same length.
                head.AddChild(warning);
            }
            head.AddChild(number);
            head.Name = $"Good{row.Good}";
            _lines.Add((gauge, number, warning));
            AddChild(TipLayer.For(head, () => _rows.FirstOrDefault(now => now.Good == row.Good) is { } now ? _tip(now) : new("")));
            if (row.CanChoose)
            {
                head.MouseDefaultCursorShape = CursorShape.PointingHand;
                head.GuiInput += input =>
                {
                    if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                    {
                        _open = isOpen ? Good.None : row.Good;
                        head.AcceptEvent();
                    }
                };
            }
            if (isOpen)
            {
                AddChild(Inside(row));
            }
        }
        if (hasMore)
        {
            var more = new PageTab(Texts[_hasAll ? "shelf.fewer" : "shelf.all"], false, () => _hasAll = !_hasAll, Style.Small) { Name = "AllGoods", SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
            AddChild(more);
        }
    }

    // Below the bar of an open line: both numbers, who set them, and the ways back.
    private VBoxContainer Inside(ShelfRow row)
    {
        _most = Style.Text("", Style.Small, Style.Ink);
        _most.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _most.HorizontalAlignment = HorizontalAlignment.Right;
        var numbers = Style.Row(Style.Near);
        if (row.HasLeast)
        {
            numbers.AddChild(_least = Style.Text("", Style.Small, Style.Ink));
        }
        numbers.AddChild(_most);
        _note = Style.Paragraph("", _width, Style.Small, Style.SoftInk);
        var inside = Style.Column(2, numbers, _note);
        if (row.IsOwn)
        {
            var ways = Style.Row(Style.Tight);
            void Way(string name, string key, Action press) => ways.AddChild(TipLayer.For(
                new PageTab(Texts[key], false, press, Style.Small) { Name = name }, () => new(Texts[key], Texts[$"{key}.help"])));
            Way("ShelfFree", "shelf.free", () => _play.FreeShelf(_place, row.Good));
            if (_play.ShelvesAlike(_place, row.Good) > 1)
            {
                Way("ShelfAll", "shelf.for-all", () => _play.FixShelf(_place, _rows.First(now => now.Good == row.Good), true));
            }
            inside.AddChild(ways);
        }
        inside.AddChild(new Control { CustomMinimumSize = new(0, Style.Tight), MouseFilter = MouseFilterEnum.Ignore });
        return inside;
    }

    private void Move(ShelfRow row, bool isEnd)
    {
        Say(row);
        if (isEnd)
        {
            _play.FixShelf(_place, row);
        }
    }

    private void Say(ShelfRow row, (ShelfGauge Gauge, Label Number, Glyph? Warning) line)
    {
        line.Gauge.Set(row);
        line.Number.Text = row.Most > 0 && row.Held <= row.Most ? Texts["goods.of", row.Held, row.Most] : $"{row.Held}";
        line.Number.AddThemeColorOverride("font_color", row.IsMissing ? Style.Care : row.IsOwn ? Style.TerracottaDark : Style.Ink);
        line.Warning?.Set(CanvasItem.PropertyName.Modulate, row.IsMissing ? Colors.White : Colors.Transparent);
    }

    private void Say(ShelfRow row)
    {
        if (_most is null || _note is null)
        {
            return;
        }
        _least?.SetText(Texts["shelf.least", row.Least]);
        _most.Text = row.Most >= row.Room ? Texts["shelf.most.all", row.Most] : Texts["shelf.most", row.Most];
        _note.Text = row.Note.Length > 0 ? row.Note : Texts[row.IsOwn ? "shelf.own" : "shelf.city"];
    }
}
