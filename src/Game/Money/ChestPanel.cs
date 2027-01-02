using Godot;
using Terra.Game.History;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Build;
using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Game.Money;

/// <summary>
/// The page of the chest. It answers three questions: how much is there, why it goes up or down, and what the player can
/// change. The time goes on.
/// </summary>
internal sealed partial class ChestPanel : PageFrame
{
    private const float CommandWide = 74;
    private const float ChartHigh = 128;
    private const ulong Milliseconds = 500;

    private const float PictureSide = 26;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly WorkAnswers _work = new();
    private readonly OpenSites _sites = new();
    private readonly List<Action<CoinSheet>> _live = [];
    private string _shape = "";
    private ulong _looked;
    private int[] _selected = [];
    private readonly List<NumberSlider> _numbers = [];

    // It stays when the rest of the page is made again, so an open price does not close.
    private PricePart? _prices;

    // Once for each look, because all numbers of the page ask for it.
    private IReadOnlyList<PayRow> _pays = [];

    public ChestPanel(PlayState play, IconStudio studio)
    {
        (_play, _studio) = (play, studio);
        Name = "ChestPage";
        Visible = false;
    }

    public ChestPanel()
        : this(null!, null!)
    {
    }

    protected override Texts Texts => _play.Texts;

    /// <summary>Changes the words and the numbers in place, so a click never loses its button.</summary>
    public void Refresh()
    {
        int[] selected = [.. _play.Selection.Items];
        var isNewSelection = IsOpen && selected.Except(_selected).Any();
        _selected = selected;
        if (_play.IsChestOpen && (_play.Mode == Mode.Leading || isNewSelection || !CoinWords.HasCoins(_play.World)))
        {
            _play.ClosePages();
        }
        var isNew = _play.IsChestOpen && !IsOpen;
        IsOpen = _play.IsChestOpen;
        if (!IsOpen)
        {
            return;
        }
        if (isNew || Time.GetTicksMsec() - _looked >= Milliseconds)
        {
            Again();
        }
        Put();
    }

    protected override void Again()
    {
        // A new part would go away below the finger, or below the number that the player writes.
        if ((Input.IsMouseButtonPressed(MouseButton.Left) || _numbers.Any(number => IsInstanceValid(number) && number.IsBusy) || _prices is { IsBusy: true }) && _shape.Length > 0)
        {
            return;
        }
        _looked = Time.GetTicksMsec();
        _sites.Look(_play.World, site => _work.Left(_play.World, site));
        (var sheet, _pays) = (_play.Coins, _play.Pays);
        var shape = $"{HasRest}{string.Join(',', sheet.Shops.Select(shop => $"{shop.Place}{shop.IsClosed}"))}{sheet.More.Count}{sheet.Elsewhere.Length > 0}{string.Join(',', _pays.Select(row => $"{row.Work}{row.Type}{row.Rate.Way}{row.ShowsBring}"))}{CoinChart.Of(_play.World, Texts) is null}";
        if (shape != _shape)
        {
            _shape = shape;
            Build(sheet);
        }
        foreach (var show in _live)
        {
            show(sheet);
        }
    }

    private void Build(CoinSheet sheet)
    {
        _prices ??= new PricePart(_play, _studio, Wide);
        _prices.GetParent()?.RemoveChild(_prices);
        Style.Clear(this);
        _live.Clear();
        _numbers.Clear();
        var now = Line(sheet.Now);
        TipLayer.For(now, () => new(now.AccessibilityName));
        var ring = new RingView(Texts, Wide) { Name = "Ring" };
        _live.Add(next =>
        {
            Tell(now, next.Now, null);
            ring.Show(next.Ring, coins => CoinWords.Name(_play.World, Texts, (long)coins * CoinRules.Hundred));
        });
        var parts = Style.Column(6, Head(new Glyph(Sign.Coin, 28, Style.TerracottaDark), Texts["budget.title"], now, _play.ToggleChest, _play.ChestKey),
            new PartLine(), ring, _prices, Sale(), Tax(sheet), Outlook(), Needs());
        if (HasRest)
        {
            parts.AddChild(Rest(More(sheet)));
        }
        parts.AddChild(new PartLine());
        parts.AddChild(Commands());
        AddChild(parts);
    }

    // What families paid yesterday, for all goods. It is away when nobody paid, and an open price takes its room.
    private Label Sale()
    {
        var more = "";
        var line = Style.Text("", Style.Small, Style.SoftInk);
        line.Name = "Sale";
        _live.Add(next =>
        {
            (line.Text, more, line.Visible) = (next.Sale.Words, next.Sale.More, next.Sale.Words.Length > 0 && _prices is not { IsOpen: true });
            _prices?.Show(next.Prices);
        });
        return TipLayer.For(line, () => new(line.Text, more));
    }

    // An open price says the same for its own number.
    private Label Outlook()
    {
        var line = Live(next => next.Outlook, () => Texts["budget.slow"], "Outlook");
        _live.Add(_ => line.Visible = _prices is not { IsOpen: true });
        return line;
    }

    private TaxView Tax(CoinSheet sheet)
    {
        var view = new TaxView(_play, sheet.Tax, Again);
        _live.Add(next => view.Show(next.Tax));
        return view;
    }

    // What the open sites take, and the homes that cannot buy. Both are away when there is nothing to say.
    private VBoxContainer Needs()
    {
        var sites = new StateLine { Name = "Sites", Room = Wide };
        TipLayer.For(sites, () => new(sites.AccessibilityName, Texts["budget.sites.help"]));
        var far = new StateLine { Name = "Far", Room = Wide };
        var (shown, more) = ((-1, -1), "");
        _live.Add(next =>
        {
            sites.Set(sites.AccessibilityName = _sites.Say(_play.World, Texts));
            more = next.Far.More;
            far.Set(far.AccessibilityName = next.Far.Words, Level.Low);
            if (shown != (next.Far.Store, next.Far.Homes.Count))
            {
                shown = (next.Far.Store, next.Far.Homes.Count);
                far.LinkTo(next.Far.Homes.Count == 0 ? null : LinkTo(next.Far));
            }
        });
        var homes = new WordButton(far, () => _play.Show(_play.Coins.Far.Homes)) { Name = "FarHomes", IsBare = true };
        TipLayer.For(homes, () => new(far.AccessibilityName, $"{more}\n{Texts["budget.far.show"]}"));
        _live.Add(next => homes.Visible = next.Far.Homes.Count > 0);
        var poor = new StateLine { Name = "LowPay", Room = Wide };
        var people = new WordButton(poor, () => _play.Show([.. _play.LowPays.Select(item => item.Person.Id)])) { Name = "LowPays", IsBare = true };
        TipLayer.For(people, () => new(poor.AccessibilityName, $"{LowPay.Causes(Texts, _play.LowPays.Select(item => item.Cause))}\n{Texts["low-pay.show"]}"));
        _live.Add(_ =>
        {
            people.Visible = _play.LowPays.Count > 0;
            poor.Set(poor.AccessibilityName = Texts["low-pay.people", _play.LowPays.Count], Level.Low);
        });
        return Style.Column(3, sites, homes, people);
    }

    private WordButton LinkTo(FarHomes far) => _play.World.TryGet<Building>(new(far.Store), out var store)
        ? StateLine.Link(_studio.Of(store), BuildingWords.Name(_play.World, Texts, store), () => _play.Show([far.Store]))
        : StateLine.Link(null, Texts["ring.market"], _play.PlaceMarket);

    private VBoxContainer More(CoinSheet sheet)
    {
        var parts = Style.Column(5);
        parts.AddChild(TipLayer.For(Style.Row(5, new Glyph(Sign.Coin, 14, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Style.Text(Texts["pay.all"], Style.Small, Style.SoftInk)), () => new(Texts["pay.all"], $"{Texts["pay.all.help"]} {Texts["pay.order"]}")));
        foreach (var row in _pays)
        {
            parts.AddChild(Pay(row));
        }
        parts.AddChild(new PartLine());
        parts.AddChild(Style.Text(Texts["budget.shops"], Style.Small, Style.SoftInk));
        foreach (var shop in sheet.Shops)
        {
            parts.AddChild(Shop(shop));
        }
        if (sheet.Elsewhere.Length > 0)
        {
            parts.AddChild(Live(next => next.Elsewhere, null, "Elsewhere"));
        }
        if (CoinChart.Of(_play.World, Texts) is { } first)
        {
            var chart = new ChartView(Texts, Wide, ChartHigh) { Name = "CoinChart" };
            _live.Add(_ =>
            {
                if (CoinChart.Of(_play.World, Texts) is { } now)
                {
                    chart.Show(now.Charts[0], now);
                }
            });
            parts.AddChild(Style.Text(first.Charts[0].Title, Style.Small, Style.SoftInk));
            parts.AddChild(chart);
        }
        for (var i = 0; i < sheet.More.Count; i++)
        {
            var number = i;
            parts.AddChild(Live(next => next.More.ElementAtOrDefault(number) ?? "", null, $"More{i}"));
        }
        parts.AddChild(Style.Paragraph(Texts["budget.slow"], Wide, Style.Small, Style.SoftInk));
        return parts;
    }

    // One work: its picture, its name with what the number is for, and the number. A store and a site have the one to bring too.
    private VBoxContainer Pay(PayRow row)
    {
        PayRow Now() => _pays.FirstOrDefault(item => (item.Work, item.Type) == (row.Work, row.Type)) ?? row;
        Control picture = row.Work == PaidWork.Place ? new Tile(_studio.Of(new Building(row.Type, 0, 0, 0)), null, PictureSide)
            : new Glyph(row.Work == PaidWork.Site ? Sign.Build : Sign.Attack, PictureSide, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var words = Style.Column(0, Style.Text(PayWords.Name(Texts, row), Style.Body), Style.Text(row.HasCoins ? PayWords.Measure(Texts, row) : Texts["pay.number.bring"], Style.Small, Style.SoftInk));
        var title = TipLayer.For(Style.Row(Style.Near, picture, words), () => new(PayWords.Name(Texts, Now()), $"{PayWords.Line(_play.World, Texts, Now())}.\n{PayWords.More(_play.World, Texts, Now(), false)}"));
        NumberSlider[] numbers = [.. PayNumbers.Of(_play, row, Now, $"Pay{PayWords.Key(row)}", false, title)];
        _numbers.AddRange(numbers);
        var meaning = PayNumbers.Line(Wide);
        var refresh = PayNumbers.Meaning(_play, meaning, numbers, Now, true);
        _live.Add(_ =>
        {
            refresh();
            foreach (var number in numbers)
            {
                number.Set(number.HasMeta("bring") ? Now().Rate.Bring : Now().Rate.Coins);
            }
        });
        return Style.Column(0, [.. numbers, meaning]);
    }

    private HBoxContainer Shop(ShopRow shop)
    {
        var (world, place, now) = (_play.World, shop.Place, shop.Coins);
        var building = world.Get<Building>(new(place));
        var coins = new CoinRow(() => now, Texts["till.title"]);
        _live.Add(next =>
        {
            now = next.Shops.FirstOrDefault(row => row.Place == place)?.Coins ?? now;
            coins.Refresh();
        });
        var row = Style.Row(8, StateLine.Link(_studio.Of(building), BuildingWords.Name(world, Texts, building), () => _play.Show([place])), coins);
        if (CoinWords.Closed(world, Texts, new(place)) is var (words, _))
        {
            row.AddChild(Style.Text(words, Style.Small, Style.Care));
        }
        return row;
    }

    private Label Live(Func<CoinSheet, string> find, Func<string>? tip, string name)
    {
        var line = Style.Paragraph("", Wide, Style.Small, Style.SoftInk);
        line.Name = name;
        _live.Add(next => line.Text = find(next));
        return tip is null ? line : TipLayer.For(line, () => new(line.Text, tip()));
    }

    private CommandRow Commands()
    {
        var more = "";
        var feast = new CommandButton(Sign.Feast, Texts["verb.Feast"], "", _play.HoldFeast, CommandWide) { Name = "Feast", Tip = () => new(Texts["feast.title"], more) };
        _live.Add(next =>
        {
            more = next.Feast.More;
            (feast.IsActive, feast.IsOff) = (next.Feast.IsOn, next.Feast.IsOn || next.Feast.Why != Refusal.None);
        });
        var row = new CommandRow();
        row.Set([feast]);
        return row;
    }
}
