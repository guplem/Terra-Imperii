using Godot;
using Terra.Game.Play;
using Terra.Play.Orders;

namespace Terra.Game.Interface;

/// <summary>
/// The list of a long right click. The player lets the button go over a row, or clicks one. It opens beside the pointer and
/// stays inside the screen. The city goes on below it.
/// </summary>
internal sealed partial class DeedList : MarblePlate
{
    private const double Again = 0.2;
    private const float Wide = 330;

    private readonly PlayState _play;
    private readonly Controls _controls;
    private readonly VBoxContainer _lines = Style.Column(2);
    private readonly List<PanelContainer> _rows = [];
    private IReadOnlyList<MenuRow> _shown = [];
    private Vector2 _corner;
    private double _sinceLook;
    private int _over = -1;
    private int _down = -1;

    public DeedList(PlayState play, Controls controls)
        : base(6)
    {
        (_play, _controls) = (play, controls);
        (Name, Visible) = ("Deeds", false);
        AddChild(_lines);
        if (controls is not null)
        {
            controls.IsOverList = place => IsOpen && GetGlobalRect().HasPoint(place);
            controls.RowAt = place => IsOpen ? _rows.FindIndex(row => row.GetGlobalRect().HasPoint(place)) : -1;
        }
    }

    public DeedList()
        : this(null!, null!)
    {
    }

    // The mouse belongs to the list while it is over it, also to a row that is not possible.
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click)
        {
            return;
        }
        AcceptEvent();
        if (click.ButtonIndex is not (MouseButton.Left or MouseButton.Right))
        {
            return;
        }
        if (click.Pressed)
        {
            _down = _over;
        }
        else if (_down >= 0 && _down == _over)
        {
            _play.ChooseDeed(_over);
        }
    }

    public override void _Process(double delta)
    {
        var menu = _play.Deeds;
        if (!menu.IsOpen)
        {
            (IsOpen, _shown) = (false, []);
            return;
        }
        if (!IsOpen)
        {
            (_corner, _sinceLook, _down) = (_controls.Mouse, 0, -1);
        }
        _sinceLook += delta;
        if (_sinceLook >= Again)
        {
            _sinceLook = 0;
            menu.Refresh();
        }
        if (!_shown.SequenceEqual(menu.Rows))
        {
            _shown = menu.Rows;
            Fill();
        }
        IsOpen = true;
        ResetSize();
        var screen = GetViewportRect().Size;

        // The pointer begins beside the first row, so a short move reaches it. Near the right edge, the list goes to the left.
        var left = _corner.X + 14 + Size.X > screen.X - 8 ? _corner.X - Size.X - 14 : _corner.X + 14;
        Position = Style.Inside(new(left, _corner.Y - 22), Size, screen).Round();
        Point(_controls.RowAt(_controls.Mouse));
    }

    private void Fill()
    {
        Style.Clear(_lines);
        _rows.Clear();
        foreach (var row in _shown)
        {
            var words = Style.Column(0, Style.Text(row.Title, Style.Lead, row.IsOff ? Style.SoftInk : Style.Ink));
            words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            if (row.Result.Length > 0)
            {
                words.AddChild(Style.Sentence(row.Result, Wide, Style.Small, Style.SoftInk));
            }
            var sign = new Glyph(row.Sign == Answer.Go ? Sign.Feet : DeedLines.SignOf(row.Sign, row.HasPin), 20, row.IsOff ? new Color(Style.SoftInk, 0.7f) : row.HasPin ? Style.TerracottaDark : Style.Accent);
            var line = Style.Quiet(new PanelContainer { Name = $"Deed{row.Key}" });
            line.AddChild(Style.Row(9, sign, words));
            _rows.Add(line);
            _lines.AddChild(line);
        }
        _over = -2;
        Point(-1);
    }

    private void Point(int over)
    {
        if (over == _over)
        {
            return;
        }
        _over = over;
        for (var i = 0; i < _rows.Count; i++)
        {
            var isOver = i == over && !_shown[i].IsOff;
            var box = Style.Box(isOver ? Style.StoneLight : new Color(Style.StoneLight, 0), isOver ? Style.Line : new Color(Style.Bronze, 0));
            (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (9, 12, 5, 6);
            _rows[i].AddThemeStyleboxOverride("panel", box);
        }
        MouseDefaultCursorShape = over >= 0 && !_shown[over].IsOff ? CursorShape.PointingHand : CursorShape.Arrow;
    }
}
