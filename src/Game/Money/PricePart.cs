using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Goods;
using Terra.Sim.Money;

namespace Terra.Game.Money;

/// <summary>
/// The prices as a row of small buttons. A click on one opens its exact number, and a line says who can pay it while the knob moves. The page of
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
    /// <param name="opensAbove">For a panel that stands on its lower edge: the number opens above the prices, so no price moves below the mouse.</param>
    public PricePart(PlayState play, IconStudio studio, float wide, bool opensAbove = false)
    {
        (_play, _studio, _wide) = (play, studio, wide);
        Name = "Prices";
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 2);
        AddChild(opensAbove ? _inside : _counts);
        AddChild(opensAbove ? _counts : _inside);
    }

    /// <summary>A price is open. It needs room, so the panel leaves out what is not about it.</summary>
    public bool IsOpen => Row(_open) is not null;

    /// <summary>The player moves the knob or writes now, so nothing may make this part again.</summary>
    public bool IsBusy => _number is { } number && IsInstanceValid(number) && number.IsBusy;

    /// <summary>The good whose number is open.</summary>
    public Good OpenGood => _open;

    private Texts Texts => _play.Texts;

    public void Show(IReadOnlyList<PriceRow> rows)
    {
        if (IsBusy)
        {
            return;
        }
        _rows = rows;
        Visible = rows.Count > 0;
        var shape = $"{_open}{Row(_open) is { } shown && (shown.IsOwn || (shown.Place == 0 && shown.Coins != shown.Usual))}|{string.Join(',', rows.Select(row => row.Good))}";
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
        if (isCity)
        {
            _counts.AddChild(Style.Row(6, Coin(), Style.Text(Texts["price.title"], Style.Small, Style.SoftInk)));
        }
        foreach (var group in _rows.GroupBy(row => isCity ? row.Group : default).OrderBy(group => group.Key))
        {
            var flow = Style.Quiet(new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            flow.AddThemeConstantOverride("h_separation", 4);
            flow.AddThemeConstantOverride("v_separation", 2);
            foreach (var row in group)
            {
                flow.AddChild(Count(row));
            }
            var name = Style.Text(Texts[isCity ? $"budget.{group.Key}" : "price.title"], isCity ? Style.Body : Style.Small, isCity ? Style.Ink : Style.SoftInk);
            name.CustomMinimumSize = new(isCity ? NameWide : 0, 0);
            _counts.AddChild(isCity ? Style.Row(6, name, flow) : Style.Row(6, Coin(), name, flow));
        }
        if (Row(_open) is { } open)
        {
            Open(open);
        }
    }

    private static Glyph Coin() => new(Sign.Coin, CoinSide, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter };

    // The line around it says that a click opens it, and the open one is gold.
    private WordButton Count(PriceRow row)
    {
        var good = row.Good;
        _parts[good] = new CountPart(TopBar.Picture(_studio.Of(good), PictureSide), "");
        var part = new WordButton(_parts[good], () => Turn(good)) { Name = $"Price{good}", IsLink = true, IsMain = good == _open };
        TipLayer.For(part, () => Row(good) is { } now ? new($"{now.Name}: {now.Coins}", PriceSheet.More(_play.World, Texts, now)) : new(""));
        part.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && Row(good) is { Place: not 0 } now)
            {
                part.AcceptEvent();
                _play.GiveMoney(PriceSheet.Turn(now));
            }
        };
        return part;
    }

    private void Turn(Good good)
    {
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
            Back("PriceFree", "price.general", new Terra.Sim.Orders.FreePrice(row.Place, row.Good));
        }
        else if (row.Place == 0 && row.Coins != row.Usual)
        {
            Back("PriceUsual", "price.usual", PriceSheet.OrderOf(row, row.Usual));
        }

        void Back(string name, string key, Terra.Sim.Orders.Order order)
        {
            _meaning.CustomMinimumSize = Vector2.Zero;
            foot.AddChild(TipLayer.For(
                new WordButton(Style.Text(Texts[key], Style.Small), () => _play.GiveMoney(order)) { Name = name, IsLink = true, SizeFlagsVertical = SizeFlags.ShrinkBegin },
                () => new(Texts[key], Texts[$"{key}.help"])));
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
