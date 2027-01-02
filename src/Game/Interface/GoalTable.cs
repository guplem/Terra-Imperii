using Godot;
using Terra.Game.Play;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// The goals of a place in one box: what people bring there, and what they make. Each good is a meter that is full when its goal is there.
/// One button opens all of them, and then each good has a row with its knob. Nobody has to open it: the city sets good goals.
/// </summary>
internal sealed partial class GoalTable : VBoxContainer
{
    private const float PictureSide = 22;
    private const float PencilSide = 14;
    private const float LeastScroll = 120;
    private const int BetweenColumns = 24;
    private const int Inside = 9;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Entity _place;
    private readonly bool _hasAll;
    private readonly float _wide;
    private readonly Func<float, float>? _room;
    private readonly Func<ShelfRow, Tip> _tip;
    private readonly Dictionary<Good, Meter> _meters = [];
    private readonly Dictionary<Good, GoalRow> _edits = [];
    private readonly HashSet<Good> _touched = [];
    private readonly PanelContainer _box = Style.Quiet(new PanelContainer { Name = "GoalBox" });
    private readonly HBoxContainer _head;
    private WordButton? _share;
    private ScrollPart? _scroll;
    private Control? _inside;

    // A line that was there stays in its place, so nothing moves under the mouse when the numbers change.
    private readonly List<Good> _seen = [];
    private string _shape = "";
    private ShelfRow[] _rows = [];

    public GoalTable()
        : this(null!, null!, default, 0, false, null, _ => new(""))
    {
    }

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="place">The store or the workplace.</param>
    /// <param name="wide">The room of the panel.</param>
    /// <param name="hasAll">It shows also the goods that nobody uses here.</param>
    /// <param name="room">The height that is free for the open rows, when they use so much now. Without it, something around it has a scroll.</param>
    /// <param name="tip">What the mouse says over a line.</param>
    public GoalTable(PlayState play, IconStudio studio, Entity place, float wide, bool hasAll, Func<float, float>? room, Func<ShelfRow, Tip> tip)
    {
        (_play, _studio, _place, _wide, _hasAll, _room, _tip) = (play, studio, place, wide, hasAll, room, tip);
        AddThemeConstantOverride("separation", 4);
        Style.Quiet(this);
        var ground = Style.Box(new Color(Style.StoneLight, 0.28f), Style.Line);
        ground.SetContentMarginAll(Inside);
        (ground.ContentMarginTop, ground.ContentMarginBottom) = (5, 5);
        _box.AddThemeStyleboxOverride("panel", ground);
        AddChild(_head = Style.Row(Style.Near));
        AddChild(_box);
    }

    /// <summary>Each good has a knob now.</summary>
    public bool IsEditing { get; private set; }

    private Texts Texts => _play.Texts;

    /// <summary>Shows the numbers of now. A knob in the hand of the player stays there.</summary>
    public void Refresh()
    {
        if (_edits.Values.Any(row => row.IsHeld))
        {
            return;
        }
        var all = _play.ShelvesOf(_place);
        _seen.AddRange(ShelfRows.Order(all, _hasAll || IsEditing).Where(good => !_seen.Contains(good)));
        var places = _hasAll || IsEditing ? _seen : [.. _seen.Take(ShelfRows.MostMeters)];
        _rows = [.. places.Select(good => all.FirstOrDefault(row => row.Good == good)).OfType<ShelfRow>()];
        var canEdit = all.Any(row => row.CanChoose);
        Visible = _rows.Length > 0 || canEdit;
        _box.Visible = _rows.Length > 0;
        IsEditing &= canEdit;
        var shape = $"{IsEditing}{canEdit}|{string.Join(',', _rows.Select(row => $"{row.Good}{row.IsMade}{row.Room}{row.CanChoose}"))}";
        if (shape != _shape)
        {
            _shape = shape;
            Build(canEdit);
        }
        foreach (var row in _rows)
        {
            if (_edits.TryGetValue(row.Good, out var edit))
            {
                edit.Set(row, _touched.Contains(row.Good));
            }
            else
            {
                Say(row, _meters[row.Good]);
            }
        }
        if (_share is not null)
        {
            _share.Visible = _rows.Any(row => row is { IsOwn: true, CanChoose: true } && _play.ShelvesAlike(_place, row.Good) > 1);
        }
        if (_scroll is not null && _inside is not null && _room is not null)
        {
            var used = _scroll.CustomMinimumSize.Y;
            var high = Mathf.Min(_inside.GetCombinedMinimumSize().Y, Mathf.Max(LeastScroll, _room(used)));
            if (!Mathf.IsEqualApprox(used, high))
            {
                _scroll.CustomMinimumSize = new(0, high);
            }
        }
    }

    private void Build(bool canEdit)
    {
        Style.Clear(_head);
        Style.Clear(_box);
        _meters.Clear();
        _edits.Clear();
        (_share, _scroll, _inside) = (null, null, null);
        _head.AddChild(TipLayer.For(Style.Text(Texts["goal.title"], Style.Small, Style.TerracottaDark), () => new(Texts["goal.title"], Texts["goal.title.help"])));
        _head.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        if (IsEditing)
        {
            _head.AddChild(_share = Way("GoalShare", "shelf.for-all", _play.ShareShelves));
            _head.AddChild(Way("GoalDone", "goal.done", _ => Turn(), isMain: true));
        }
        else if (canEdit)
        {
            _head.AddChild(Way("GoalEdit", "goal.edit", _ => Turn()));
        }
        ShelfRow[] made = [.. _rows.Where(row => row.IsMade)];
        ShelfRow[] rest = [.. _rows.Where(row => !row.IsMade)];
        if (IsEditing)
        {
            _inside = Style.Column(0, [.. Edits("goal.brings", rest), .. Edits("goal.makes", made)]);
            _box.AddChild(_room is null ? _inside : _scroll = new ScrollPart(_inside, Inside - 1) { Name = "GoalRows" });
        }
        else if (made.Length > 0 && rest.Length > 0)
        {
            _box.AddChild(Style.Row(BetweenColumns, Column("goal.brings", rest, 1), Column("goal.makes", made, 1)));
        }
        else if (_rows.Length > 0)
        {
            _box.AddChild(Column(made.Length > 0 ? "goal.makes" : "goal.brings", _rows, 2));
        }
    }

    private WordButton Way(string name, string key, Action<Entity> press, bool isMain = false)
    {
        var words = Style.Text(Texts[key], Style.Small);
        Control inside = key == "goal.edit" ? Style.Row(5, new Glyph(Interface.Sign.Edit, PencilSide, Style.TerracottaDark) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, words) : words;
        return TipLayer.For(new WordButton(inside, () => press(_place)) { Name = name, IsLink = true, IsMain = isMain }, () => new(Texts[key], Texts[$"{key}.help"]));
    }

    // The button goes away with its click, so the click ends first.
    private void Turn() => Callable.From(() =>
    {
        if (IsInstanceValid(this) && IsInsideTree())
        {
            IsEditing = !IsEditing;
            _touched.Clear();
            Refresh();
        }
    }).CallDeferred();

    private Label Title(string key) => Style.Text(Texts[key], Style.Small, Style.SoftInk);

    private VBoxContainer Column(string title, ShelfRow[] rows, int columns)
    {
        var grid = Style.Quiet(new GridContainer { Columns = columns });
        grid.AddThemeConstantOverride("h_separation", BetweenColumns);
        grid.AddThemeConstantOverride("v_separation", 0);
        foreach (var row in rows)
        {
            grid.AddChild(Line(row));
        }
        if (rows.Length < columns)
        {
            grid.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        }
        var all = Style.Column(1, Title(title), grid);
        all.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return all;
    }

    private Meter Line(ShelfRow row)
    {
        var good = row.Good;
        var meter = new Meter(TopBar.Picture(_studio.Of(good), PictureSide)) { Name = $"Good{good}" };
        _meters[good] = meter;
        TipLayer.For(meter, () => Row(good) is { } now ? _tip(now) : new(""));
        if (row.CanChoose)
        {
            meter.GuiInput += input =>
            {
                // As on a face: it keeps the goal of now, or gives it back to the city.
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && Row(good) is { } mine && ShelfRows.CanTurn(mine))
                {
                    Give(mine.IsOwn ? null : mine, good);
                    meter.AcceptEvent();
                }
            };
        }
        return meter;
    }

    private IEnumerable<Control> Edits(string title, ShelfRow[] rows)
    {
        if (rows.Length == 0)
        {
            yield break;
        }
        yield return Title(title);
        foreach (var row in rows)
        {
            var good = row.Good;
            yield return TipLayer.For(_edits[good] = new GoalRow(Texts, TopBar.Picture(_studio.Of(good), PictureSide), row, next => Give(next, good)), () => Row(good) is { } now ? _tip(now) : new(""));
        }
    }

    private ShelfRow? Row(Good good) => _rows.FirstOrDefault(row => row.Good == good);

    // No row means that the city chooses again.
    private void Give(ShelfRow? row, Good good)
    {
        _touched.Add(good);
        if (row is null)
        {
            _play.FreeShelf(_place, good);
        }
        else
        {
            _play.FixShelf(_place, row);
        }
    }

    // A pin says that the player chose the goal. What is missing is more important.
    private static void Say(ShelfRow row, Meter meter)
    {
        meter.Set(row.Meter, row.IsOwn);
        meter.AccessibilityName = $"{row.Name}: {row.Count}. {row.State}. {row.Rule}";
    }
}
