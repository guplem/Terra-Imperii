using Godot;
using Terra.Game.Play;
using Terra.Play.Goods;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// The goods of one group, below its sign in the top bar: the amount of each one, and what came and went in the last day.
/// It stays open while the mouse is on the sign or on the list, and a click pins a good.
/// </summary>
internal sealed partial class GroupList : MarblePlate
{
    private const float OpenAfter = 0.12f;

    // The mouse needs a moment for the way from the sign to the list.
    private const float CloseAfter = 0.25f;

    /// <summary>With more goods than this, the list gets one more column, so it never fills the screen.</summary>
    private const int MostInColumn = 11;
    private const float Around = 8;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly List<GroupRow> _rows = [];
    private readonly List<Control> _heads = [];
    private GoodsSheet? _sheet;
    private Control? _sign;
    private Label? _title;
    private BarGroup _group;
    private CityState? _state;
    private string _shape = "";
    private float _waited;
    private bool _isPlaced;
    private bool _isOverSign;
    private bool _isOverList;

    public GroupList()
        : this(null!, null!)
    {
    }

    public GroupList(PlayState play, IconStudio studio)
        : base(12)
    {
        (_play, _studio) = (play, studio);
        (Name, Visible, HasTipsBeside) = ("GroupList", false, true);
        MouseEntered += () => _isOverList = true;
        MouseExited += () => _isOverList = false;
    }

    private Texts Texts => _play.Texts;

    /// <summary>The mouse came to a sign.</summary>
    public void Open(Control sign, BarGroup group, GoodsSheet sheet)
    {
        _isOverSign = true;
        if (_sign == sign)
        {
            return;
        }

        // From one group to the next, the player reads on with no wait.
        var isReading = IsOpen;
        (_sign, _group, _sheet, _shape, _isPlaced) = (sign, group, sheet, "", false);
        _waited = isReading ? OpenAfter : 0;
    }

    /// <summary>The mouse left a sign. It can go on to the list.</summary>
    public void Leave(Control sign) => _isOverSign &= _sign != sign;

    public void Close() => (_sign, IsOpen, _isOverList) = (null, false, false);

    public override void _Process(double delta)
    {
        if (_sign is null)
        {
            return;
        }
        var isOver = _isOverSign || _isOverList;
        if (!IsOpen || !_isPlaced)
        {
            _waited += (float)delta;
            if (!isOver)
            {
                Close();
            }
            else if (_waited >= OpenAfter)
            {
                _waited = 0;
                Refresh(true);
                IsOpen = true;
            }
            return;
        }
        _waited = isOver ? 0 : _waited + (float)delta;
        if (_waited > CloseAfter)
        {
            Close();
        }
    }

    /// <summary>The bar calls it with each new look at the city.</summary>
    public void Refresh(CityState state)
    {
        _state = state;
        Refresh(false);
    }

    private void Refresh(bool isFirst)
    {
        if (_sheet is null || _sign is null || (!isFirst && (!IsOpen || !_isPlaced)))
        {
            return;
        }
        var lines = _sheet.Lines(_play.World, Texts, _group);
        var shape = string.Join(' ', lines.Select(line => line.Good));
        if (shape != _shape || isFirst)
        {
            _shape = shape;
            Build(lines);
        }
        _title!.Text = _group == BarGroup.Food ? Texts["top.food", CityWords.HowLong(Texts, _state?.FoodDays ?? 0)] : Texts[$"bar.{_group}"];
        foreach (var (row, line) in _rows.Zip(lines))
        {
            row.Show(line, _play.Pins);
        }
        foreach (var head in _heads)
        {
            // Without a change, its two columns are empty.
            head.Visible = lines.Any(line => line.Came > 0 || line.Went > 0);
        }
        ResetSize();
        if (!_isPlaced)
        {
            Place();
        }
    }

    // It takes its place once. A pin makes the bar wider, and the list must not move away below the mouse.
    private void Place()
    {
        _isPlaced = true;
        var screen = GetViewportRect().Size;
        Scale = Vector2.One * Mathf.Min(1, (screen.Y - TopBar.End - (2 * Around)) / Size.Y);
        Node? plate = _sign;
        while (plate is not null and not MarblePlate)
        {
            plate = plate.GetParent();
        }
        var (sign, bar) = (_sign!.GetGlobalRect(), (plate as Control ?? _sign).GetGlobalRect());
        Position = Style.Inside(new(sign.GetCenter().X - (Size.X * Scale.X / 2), bar.End.Y + 6), Size * Scale, screen);
    }

    private void Build(IReadOnlyList<BarLine> lines)
    {
        Style.Clear(this);
        _rows.Clear();
        _heads.Clear();
        _title = Style.Text("", Style.Name, Style.TerracottaDark, true);
        var all = Style.Column(Style.Tight, _title);
        if (_group == BarGroup.Food)
        {
            // The mouse on the title is on the list too.
            TipLayer.For(_title, () => new(_title.Text, Texts["top.food.help"])).MouseFilter = MouseFilterEnum.Pass;
        }
        if (lines.Count == 0)
        {
            all.AddChild(Style.Text(Texts["bar.empty"], Style.Body, Style.SoftInk));
            AddChild(all);
            return;
        }
        var columns = Style.Row(Style.Apart);
        var high = Mathf.CeilToInt(lines.Count / Mathf.Ceil(lines.Count / (float)MostInColumn));
        foreach (var part in lines.Chunk(high))
        {
            if (columns.GetChildCount() > 0)
            {
                columns.AddChild(new PartLine(true));
            }
            var head = GroupRow.Head(Texts);
            _heads.Add(head);
            var column = Style.Column(0, head);
            foreach (var line in part)
            {
                var row = new GroupRow(_studio.Of(line.Good), line.Name, () => _play.Pins.Toggle(line.Good)) { Name = $"Row{line.Good}" };
                TipLayer.For(row, () => TipOf(row.Line ?? line));

                // The mouse on a line is on the list too.
                row.MouseFilter = MouseFilterEnum.Pass;
                _rows.Add(row);
                column.AddChild(row);
            }
            columns.AddChild(column);
        }

        // All names of one column have the same room, so the numbers stand below each other.
        foreach (var part in _rows.Chunk(high))
        {
            var wide = part.Max(row => row.NameWide);
            foreach (var row in part)
            {
                row.NameWide = wide;
            }
        }
        all.AddChild(columns);
        AddChild(all);
    }

    private Tip TipOf(BarLine line)
    {
        var pins = _play.Pins;
        var help = pins.Has(line.Good) ? Texts["bar.unpin"] : pins.IsFull ? Texts["bar.pins-full", PinnedGoods.Most] : Texts["bar.pin"];
        return new(line.Name, GoodsPlate.Where(Texts, _sheet!.Of(line.Good), line.Good), help, line.Why);
    }
}

/// <summary>One good of the list. The whole line is the button of its pin.</summary>
internal sealed partial class GroupRow : PanelContainer
{
    private const float NumberWide = 46;
    private const float ChangeWide = 44;
    private const float PinSide = 17;

    private readonly Action _press;
    private readonly GroupSign _sign;
    private readonly Label _name;
    private readonly Label _amount = Number(NumberWide, Style.Lead, Style.Ink);
    private readonly Label _came = Number(ChangeWide, Style.Body, Style.SoftInk);
    private readonly Label _went = Number(ChangeWide, Style.Body, Style.SoftInk);
    private readonly Glyph _pin = new(Sign.Pin, PinSide);
    private bool _isHovered;
    private bool _isPinned;

    public GroupRow()
        : this(new ImageTexture(), "", () => { })
    {
    }

    public GroupRow(Texture2D picture, string name, Action press)
    {
        _press = press;
        FocusMode = FocusModeEnum.None;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        _sign = new GroupSign(null!, picture);
        _name = Style.Text(name, Style.Body);
        AddChild(Style.Row(Style.Near, _sign, _name, _amount, Style.Row(0, _came, _went), _pin));
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
        Paint();
    }

    public BarLine? Line { get; private set; }

    public float NameWide
    {
        get => _name.GetCombinedMinimumSize().X;
        set => _name.CustomMinimumSize = new(value, 0);
    }

    /// <summary>The words above the two last columns.</summary>
    public static Control Head(Texts texts)
    {
        var words = Style.Text(texts["goods.last-day"], Style.Small, Style.SoftInk);
        words.CustomMinimumSize = new(2 * ChangeWide, 0);
        words.HorizontalAlignment = HorizontalAlignment.Right;
        var place = Style.Row(Style.Near, words, Style.Quiet(new Control { CustomMinimumSize = new(PinSide + Style.Tight, 0) }));
        place.Alignment = BoxContainer.AlignmentMode.End;
        return place;
    }

    public void Show(BarLine line, PinnedGoods pins)
    {
        var isPinned = pins.Has(line.Good);
        if (line == Line && isPinned == _isPinned)
        {
            return;
        }
        Line = line;
        _amount.AddThemeColorOverride("font_color", line.IsShort ? Style.Care : line.Amount == 0 ? Style.SoftInk : Style.Ink);
        _sign.Mark(line.IsShort);
        _amount.Text = $"{line.Amount}";
        _came.Text = line.Came == 0 ? "" : $"+{line.Came}";
        _went.Text = line.Went == 0 ? "" : $"−{line.Went}";
        _isPinned = isPinned;
        Paint();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            AcceptEvent();
            if (!click.Pressed && _isHovered)
            {
                _press();
            }
        }
    }

    private static Label Number(float wide, int size, Color color)
    {
        var label = Style.Text("", size, color);
        (label.CustomMinimumSize, label.HorizontalAlignment) = (new(wide, 0), HorizontalAlignment.Right);
        return label;
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        Paint();
    }

    private void Paint()
    {
        var box = Style.Box(new Color(Style.StoneLight, _isHovered ? 1 : 0), new Color(Style.Terracotta, _isHovered ? 1 : 0));
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (Style.Tight, Style.Tight, 1, 1);
        AddThemeStyleboxOverride("panel", box);
        _pin.Color = _isPinned ? Style.Terracotta : new Color(Style.SoftInk, _isHovered ? 0.8f : 0.25f);
    }
}
