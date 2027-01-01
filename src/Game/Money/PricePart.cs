using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Goods;
using Terra.Sim.Money;

namespace Terra.Game.Money;

/// <summary>
/// The prices as a row of counts. A click on one opens its exact number, and a line says who can pay it while the knob moves. The page of
/// the chest has the prices of the city in three groups, and a store has its own ones with the pin.
/// </summary>
internal sealed partial class PricePart : VBoxContainer
{
    private const float PictureSide = 22;
    private const float CoinSide = 18;
    private const float NameWide = 98;

    // The look into the future takes a moment, and the numbers of the rules change slowly.
    private const ulong Fresh = 700;
    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly float _wide;
    private readonly VBoxContainer _counts = Style.Column(1);
    private readonly VBoxContainer _inside = Style.Column(0);
    private readonly Dictionary<Good, CountPart> _parts = [];
    private IReadOnlyList<PriceRow> _rows = [];
    private NumberSlider? _number;
    private Label? _meaning;
    private Good _open;
    private string _shape = "";
    private (int Coins, ulong At) _said = (-1, 0);

    public PricePart()
        : this(null!, null!, 0)
    {
    }

    /// <param name="play">It gives the orders.</param>
    /// <param name="studio">It has the pictures.</param>
    /// <param name="wide">The room of the panel.</param>
    public PricePart(PlayState play, IconStudio studio, float wide)
    {
        (_play, _studio, _wide) = (play, studio, wide);
        Name = "Prices";
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 2);
        AddChild(_counts);
        AddChild(_inside);
    }

    /// <summary>A price is open. It needs room, so the panel leaves out what is not about it.</summary>
    public bool IsOpen => Row(_open) is not null;

    /// <summary>The player moves the knob or writes now, so nothing may make this part again.</summary>
    public bool IsBusy => _number is { } number && IsInstanceValid(number) && number.IsBusy;

    private Texts Texts => _play.Texts;

    public void Show(IReadOnlyList<PriceRow> rows)
    {
        if (IsBusy)
        {
            return;
        }
        _rows = rows;
        Visible = rows.Count > 0;
        var shape = $"{_open}{Row(_open)?.IsOwn}|{string.Join(',', rows.Select(row => row.Good))}";
        if (shape != _shape)
        {
            _shape = shape;
            Build();
        }
        foreach (var row in rows)
        {
            // The reasons of a store say that its own price is too dear, so the pin keeps its place.
            var (sign, ink) = row.IsOwn ? (Sign.Pin, Style.TerracottaDark) : row.IsTooDear ? (Sign.Warning, Style.Care) : (Sign.None, Style.Ink);
            _parts[row.Good].Set($"{row.Coins}", sign, ink);
            _parts[row.Good].AccessibilityName = $"{row.Name}: {row.Coins}";
        }
        if (Row(_open) is { } open)
        {
            _number?.Set(open.Coins);
            Say(open, open.Coins);
        }
    }

    private PriceRow? Row(Good good) => _rows.FirstOrDefault(row => row.Good == good);

    private void Build()
    {
        Style.Clear(_counts);
        Style.Clear(_inside);
        _parts.Clear();
        (_number, _meaning, _said) = (null, null, (-1, 0));
        var isCity = _rows.Count > 0 && _rows[0].Place == 0;
        foreach (var group in _rows.GroupBy(row => isCity ? row.Group : default).OrderBy(group => group.Key))
        {
            var flow = Style.Quiet(new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            flow.AddThemeConstantOverride("h_separation", 8);
            flow.AddThemeConstantOverride("v_separation", 0);
            foreach (var row in group)
            {
                flow.AddChild(Count(row));
            }
            var coin = new Glyph(Sign.Coin, CoinSide, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var line = Style.Row(6, coin, flow);
            var name = Style.Text(Texts[isCity ? $"budget.{group.Key}" : "price.title"], isCity ? Style.Body : Style.Small, isCity ? Style.Ink : Style.SoftInk);
            name.CustomMinimumSize = new(isCity ? NameWide : 0, 0);
            line.AddChild(name);
            line.MoveChild(name, isCity ? 0 : 1);
            _counts.AddChild(line);
        }
        if (Row(_open) is { } open)
        {
            Open(open);
        }
    }

    private CountPart Count(PriceRow row)
    {
        var good = row.Good;
        var part = new CountPart(TopBar.Picture(_studio.Of(good), PictureSide), "") { Name = $"Price{good}", MouseDefaultCursorShape = CursorShape.PointingHand };
        _parts[good] = part;
        TipLayer.For(part, () => Row(good) is { } now ? new($"{now.Name}: {now.Coins}", PriceSheet.More(_play.World, Texts, now)) : new(""));
        part.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { Pressed: true } click || Row(good) is not { } now)
            {
                return;
            }
            if (click.ButtonIndex == MouseButton.Right && now.Place != 0)
            {
                part.AcceptEvent();
                _play.GiveMoney(PriceSheet.Turn(now));
            }
            if (click.ButtonIndex == MouseButton.Left)
            {
                part.AcceptEvent();
                _open = _open == good ? Good.None : good;

                // The parts are made again, so the click ends first.
                Callable.From(() =>
                {
                    if (IsInstanceValid(this) && IsInsideTree())
                    {
                        Show(_rows);
                    }
                }).CallDeferred();
            }
        };
        return part;
    }

    private void Open(PriceRow row)
    {
        var title = Style.Text(row.Name, Style.Small, Style.SoftInk);
        _number = new NumberSlider($"Price{row.Good}Coins", title, row.Coins, row.Most, coins => _play.GiveMoney(PriceSheet.OrderOf(row, coins)), row.Usual);
        _number.Moved += coins => Say(row, coins);
        TipLayer.For(_number, () => new(row.Name, Texts["price.write", row.Usual, row.Most]));
        _inside.AddChild(_number);
        _meaning = Style.Paragraph("", _wide, Style.Small, Style.SoftInk);
        _meaning.Name = "PriceMeaning";
        var foot = Style.Row(Style.Near, _meaning);
        _meaning.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _inside.AddChild(foot);
        if (row.IsOwn)
        {
            _meaning.CustomMinimumSize = Vector2.Zero;
            foot.AddChild(TipLayer.For(
                new WordButton(Style.Text(Texts["price.general"], Style.Small), () => _play.GiveMoney(new Terra.Sim.Orders.FreePrice(row.Place, row.Good))) { Name = "PriceFree", IsLink = true, SizeFlagsVertical = SizeFlags.ShrinkCenter },
                () => new(Texts["price.general"], Texts["price.general.help"])));
        }
    }

    private void Say(PriceRow row, int coins)
    {
        if (_meaning is null || (_said.Coins == coins && Time.GetTicksMsec() - _said.At < Fresh))
        {
            return;
        }
        _said = (coins, Time.GetTicksMsec());
        _meaning.Text = string.Join("\n", _play.MeaningOf(row, coins));
    }
}
