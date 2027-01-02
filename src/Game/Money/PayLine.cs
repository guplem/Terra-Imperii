using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Money;
using Terra.Play.Words;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Game.Money;

/// <summary>
/// What a place pays, in one line. A click opens the numbers of this place, and a right click gives the number of the city back, as at
/// a shelf. Nobody has to open it: the city has good numbers.
/// </summary>
internal sealed partial class PayLine : VBoxContainer
{
    private const float CoinSide = 18;
    private const float PinSide = 14;
    private const float MeaningWide = 300;
    private readonly PlayState _play;
    private readonly Entity _place;
    private readonly Label _words = Style.Text("", Style.Body);
    private readonly Glyph _pin = new(Sign.Pin, PinSide) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _yesterday = Style.Text("", Style.Small, Style.SoftInk);

    // It stands above the numbers, because the panel grows up from its bottom: below them it would push the knob away from the finger.
    // It stays when the numbers are made again, because a new line needs some pictures to find its height, and the panel jumps.
    private readonly Label _line = PayNumbers.Line(MeaningWide);
    private readonly VBoxContainer _inside = Style.Column(2);
    private readonly List<NumberSlider> _numbers = [];
    private readonly Func<bool> _isFar;
    private bool _isOpen;
    private string _shape = "";
    private PayRow? _row;
    private Action _meaning = () => { };

    public PayLine()
        : this(null!, default, () => false)
    {
    }

    /// <param name="play">It gives the orders.</param>
    /// <param name="place">The building or the site.</param>
    /// <param name="isFar">The good trees near the camp are gone.</param>
    public PayLine(PlayState play, Entity place, Func<bool> isFar)
    {
        (_play, _place, _isFar) = (play, place, isFar);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 2);
        var line = Style.Row(5, new Glyph(Sign.Coin, CoinSide, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, _words, _pin);
        (line.Name, line.MouseDefaultCursorShape, line.SizeFlagsHorizontal) = ("Pay", CursorShape.PointingHand, SizeFlags.ShrinkBegin);
        TipLayer.For(line, () => _row is { } row ? new(Texts["pay.title"], PayWords.More(_play.World, Texts, row, true, _isFar())) : new(""));
        line.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { Pressed: true } click || _row is not { } row)
            {
                return;
            }
            if (click.ButtonIndex == MouseButton.Right)
            {
                line.AcceptEvent();
                _play.TurnPay(row);
            }
            if (click.ButtonIndex == MouseButton.Left)
            {
                line.AcceptEvent();
                _isOpen = !_isOpen;
            }
        };
        // The room between both lets the mouse through to nothing, so only the words are a button.
        _yesterday.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        TipLayer.For(_yesterday, () => new(Texts["till.title"], Past?.More ?? ""));
        AddChild(Style.Row(Style.Near, line, Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }), _yesterday));
        AddChild(_line);
        AddChild(_inside);
    }

    private Texts Texts => _play.Texts;

    private (string Words, string More)? Past => CoinWords.Yesterday(_play.World, Texts, _place, _isFar());

    public void Refresh()
    {
        if (_play is null)
        {
            return;
        }
        _row = _play.PayOf(_place);
        Visible = _row is not null;
        if (_row is not { } row || _numbers.Any(number => IsInstanceValid(number) && number.IsBusy))
        {
            return;
        }
        _words.Text = PayWords.Line(_play.World, Texts, row);
        _pin.Visible = row.IsOwn;
        _yesterday.Text = Past?.Words ?? "";
        AccessibilityName = $"{_words.Text}. {_yesterday.Text}";
        var shape = $"{_isOpen}{row.Rate.Way}{row.IsOwn}{row.Work}";
        if (shape != _shape)
        {
            _shape = shape;
            Style.Clear(_inside);
            _numbers.Clear();
            _meaning = () => _line.Visible = false;
            if (_isOpen)
            {
                Open(row);
            }
        }
        _inside.Visible = _isOpen;
        foreach (var number in _numbers)
        {
            number.Set(number.HasMeta("bring") ? row.Rate.Bring : row.Rate.Coins);
        }
        _meaning();
    }

    private void Open(PayRow row)
    {
        _numbers.AddRange(PayNumbers.Of(_play, row, () => _play.PayOf(_place) ?? row, "Pay", true));
        _meaning = PayNumbers.Meaning(_play, _line, _numbers, () => _play.PayOf(_place) ?? row, false);
        foreach (var number in _numbers)
        {
            _inside.AddChild(number);
        }
        var foot = Style.Row(Style.Near);
        if (row.Kind.HasBothWays)
        {
            foot.AddChild(new Steps([Way(PayWay.Thing), Way(PayWay.Day)], (int)row.Rate.Way));
        }
        foot.AddChild(Style.Quiet(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill }));
        if (row.IsOwn)
        {
            foot.AddChild(TipLayer.For(
                new WordButton(Style.Text(Texts["pay.free"], Style.Small), () => _play.TurnPay(row)) { Name = "PayFree", IsLink = true, SizeFlagsVertical = SizeFlags.ShrinkCenter }, () => new(Texts["pay.free"], Texts["pay.free.help"])));
        }
        _inside.AddChild(foot);

        Step Way(PayWay way) => new(Texts[$"pay.{way}"], () => _play.TurnWay(_place, way), $"Pay{way}", () => new(Texts[$"pay.{way}"], $"{Texts[way == PayWay.Day ? "pay.day.help" : "pay.thing.help"]} {Texts["pay.change.help"]}"));
    }
}
