using Godot;
using Terra.Game.Play;
using Terra.Play.Asks;
using Terra.Play.Words;
using Terra.Sim.Asks;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// What the player asked a place for. Each line is a meter, and a click opens it: its number, how long it counts, and what
/// it costs. The empty tile with a plus shows all that the place can make or get.
/// </summary>
internal sealed partial class AskTable : VBoxContainer
{
    private const float PictureSide = 22;
    private const float ChoiceSide = 34;
    private const ulong ShowsTheEnd = 3_000; // milliseconds

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly Entity _place;
    private readonly float _width;
    private readonly List<Meter> _meters = [];
    private (Good Good, bool IsBring)? _open;
    private bool _isChoosing;
    private string _shape = "";
    private IReadOnlyList<AskRow> _rows = [];
    private GoodTable? _price;
    private (AskRow Row, ulong Until)? _ended;
    private bool _isStopped;
    private Label? _number;
    private Label? _wait;

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="place">The place that the player asks.</param>
    /// <param name="width">The room for a line.</param>
    public AskTable(PlayState play, IconStudio studio, Entity place, float width)
    {
        (_play, _studio, _place, _width) = (play, studio, place, width);
        AddThemeConstantOverride("separation", 2);
        CustomMinimumSize = new(width, 0);
        Style.Quiet(this);
    }

    public AskTable()
        : this(null!, null!, default, 0)
    {
    }

    private Texts Texts => _play.Texts;

    /// <summary>A line or the choices are open. They need the room of the bars above them.</summary>
    public bool IsWide => _isChoosing || _rows.Any(IsOpen);

    public void Refresh()
    {
        if (_play is null)
        {
            return;
        }
        _rows = WithTheEnd(_play.AsksOf(_place));
        var open = _rows.FirstOrDefault(IsOpen);
        var maker = open is null ? null : AskRows.Maker(_play.World, _place, open);
        var choices = AskRows.Choices(_play.World, _rows, _place);
        _isChoosing &= choices.Count > 0;
        var shape = $"{_isChoosing}|{maker}|{open?.Form}|{open?.Good}|{string.Join(',', _rows.Select(row => $"{row.Good}{row.IsBring}{row.Form == AskForm.Always}"))}|{(_isChoosing ? string.Join(',', choices) : choices.Count > 0)}";
        if (shape != _shape)
        {
            _shape = shape;
            Build(open, maker, choices);
        }
        foreach (var (row, meter) in _rows.Zip(_meters))
        {
            meter.Set(row.Meter);
        }
        if (open is null)
        {
            return;
        }
        _number?.SetText($"{open.Amount}");
        if (_wait is not null)
        {
            // An empty line keeps its room, so no button moves under the mouse when the materials come.
            _wait.Text = open.Wait.Length > 0 ? open.Wait : " ";
            _wait.AddThemeColorOverride("font_color", open.Meter.IsShort ? Style.Care : Style.SoftInk);
        }
        _price?.Set(AskRows.Price(_play.World, Texts, _place, open));
    }

    // A line that ends stays full for a moment. Else the player never sees 8 of 8.
    private IReadOnlyList<AskRow> WithTheEnd(IReadOnlyList<AskRow> now)
    {
        var gone = _isStopped ? null : _rows.FirstOrDefault(old => old.Form is AskForm.Once or AskForm.Bring && old != _ended?.Row && !now.Any(row => row.Good == old.Good && row.IsBring == old.IsBring));
        _isStopped = false;
        if (gone is not null)
        {
            _ended = (gone with { Meter = new(gone.Amount, gone.Amount), Wait = "" }, Time.GetTicksMsec() + ShowsTheEnd);
            _open = IsOpen(gone) ? null : _open;
        }
        return _ended is var (row, until) && Time.GetTicksMsec() < until && !now.Any(other => other.Good == row.Good && other.IsBring == row.IsBring) ? [row, .. now] : now;
    }

    private bool IsOpen(AskRow row) => _open == (row.Good, row.IsBring);

    private void Build(AskRow? open, Entity? maker, IReadOnlyList<(Good Good, bool IsBring)> choices)
    {
        Style.Clear(this);
        _meters.Clear();
        (_price, _number, _wait) = (null, null, null);
        if (_rows.Count > 0)
        {
            AddChild(Style.Text(Texts["ask.title"], Style.Small, Style.SoftInk));
        }
        foreach (var row in _rows)
        {
            AddChild(Line(row));
            if (row == open)
            {
                AddChild(Inside(row, maker));
            }
        }
        if (_isChoosing)
        {
            AddChild(Choices(choices));
        }
        else if (choices.Count > 0)
        {
            AddChild(Style.Row(
                Style.Near,
                new Tile(EmptyTile.New, ChoiceSide, () => (_isChoosing, _open) = (true, null))
                {
                    Name = "AskNew",
                    Tip = () => new(Texts["ask.new"], Texts["ask.new.help"]),
                },
                Style.Text(Texts["ask.new"], Style.Small, Style.SoftInk)));
        }
    }

    private HBoxContainer Line(AskRow row)
    {
        var head = Style.Row(Style.Near);
        head.Name = $"Ask{(row.IsBring ? "Bring" : "Make")}{row.Good}";

        // The hammer is work, and the two feet are a walk.
        head.AddChild(new Glyph(row.IsBring ? Interface.Sign.Feet : Interface.Sign.Build, 15, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        head.AddChild(TopBar.Picture(_studio.Of(row.Good), PictureSide));
        var meter = new Meter(row.Form == AskForm.Always ? new Glyph(Interface.Sign.Lock, 13, Style.TerracottaDark) { SizeFlagsVertical = SizeFlags.ShrinkCenter } : null);
        _meters.Add(meter);
        head.AddChild(meter);
        head.CustomMinimumSize = new(_width, 0);
        head.MouseDefaultCursorShape = CursorShape.PointingHand;
        head.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                (_open, _isChoosing) = (IsOpen(row) ? null : (row.Good, row.IsBring), false);
                head.AcceptEvent();
            }
        };
        return TipLayer.For(head, () => _rows.FirstOrDefault(now => now.Good == row.Good && now.IsBring == row.IsBring) is { } now ? new(now.Name, now.Wait.Length > 0 ? $"{now.Sentence}\n{now.Wait}" : now.Sentence) : new(""));
    }

    // Below the line that is open: the number, the form, what it still costs, and what it waits for.
    private VBoxContainer Inside(AskRow row, Entity? maker)
    {
        AskRow Now() => _rows.FirstOrDefault(IsOpen) ?? row;
        void Step(int by) => _play.Ask(AskRows.Change(_place, Now(), Input.IsKeyPressed(Key.Shift) ? by * 5 : by));
        var choices = Style.Row(Style.Near);
        if (row.Form != AskForm.Always)
        {
            _number = Style.Text("", Style.Body);
            _number.CustomMinimumSize = new(26, 0);
            _number.HorizontalAlignment = HorizontalAlignment.Center;
            choices.AddChild(Small("AskLess", Style.Text("−", Style.Small), "ask.less", () => Step(-1)));
            choices.AddChild(_number);
            choices.AddChild(Small("AskMore", Style.Text("+", Style.Small), "ask.more", () => Step(1)));
        }
        if (!row.IsBring)
        {
            choices.AddChild(new Steps([.. AskRows.Forms.Select(form => new Step(
                Texts[$"ask.form.{form}"],
                () => _play.Ask(AskRows.Change(_place, Now(), form)),
                $"Ask{form}",
                () => new(Texts[$"ask.form.{form}"], Texts[$"ask.form.{form}.help"])))], AskRows.Forms.TakeWhile(form => form != row.Form).Count()));
        }
        choices.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        choices.AddChild(Small("AskStop", new Glyph(Interface.Sign.Close, 14, Style.SoftInk), "ask.stop", () =>
        {
            _isStopped = true;
            _play.StopAsking(_place, Now());
        }));
        _price = new GoodTable(_studio, _width);
        _wait = Style.Text("", Style.Small);
        var help = Style.Row(Style.Near, _wait);
        if (maker is { } place)
        {
            help.AddChild(new Tile(_studio.Of(_play.World.Get<Terra.Sim.Buildings.Building>(place)), () => _play.Show([place.Id]), ChoiceSide) { Name = "AskMaker", Tip = () => new(Texts["ask.maker"]) });
        }
        return Style.Column(3, choices, _price, help);
    }

    private VBoxContainer Choices(IReadOnlyList<(Good Good, bool IsBring)> choices)
    {
        var parts = Style.Column(3);
        foreach (var group in choices.GroupBy(choice => choice.IsBring))
        {
            parts.AddChild(Style.Text(Texts[group.Key ? "ask.bring" : "ask.make"], Style.Small, Style.SoftInk));
            var tiles = new HFlowContainer { CustomMinimumSize = new(_width, 0) };
            Style.Quiet(tiles);
            foreach (var (good, isBring) in group)
            {
                tiles.AddChild(new Tile(_studio.Of(good), () => Begin(good, isBring), ChoiceSide)
                {
                    Name = $"New{(isBring ? "Bring" : "Make")}{good}",
                    Tip = () =>
                    {
                        var (name, where) = AskRows.Offer(_play.World, Texts, _place, good, isBring);
                        return new(name, where) { Goods = new(isBring ? [] : AskRows.Price(_play.World, Texts, _place, good)) };
                    },
                });
            }
            parts.AddChild(tiles);
        }
        return parts;
    }

    // The new line opens at once, so the player sees its number and its price.
    private void Begin(Good good, bool isBring)
    {
        _play.Ask(AskRows.Begin(_play.World, _place, good, isBring));
        (_open, _isChoosing) = ((good, isBring), false);
    }

    private WordButton Small(string name, Control inside, string words, Action press) => TipLayer.For(
        new WordButton(inside, press) { Name = name }, () => new(Texts[words]));
}
