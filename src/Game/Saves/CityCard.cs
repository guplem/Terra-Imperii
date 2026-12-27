using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>
/// One city on the page of a new game: a head that says whose it is, and the choices of this city. The rows come from
/// <see cref="GameSetup"/>, so a new choice for a neighbor needs nothing here.
/// </summary>
internal sealed partial class CityCard : VBoxContainer
{
    private const float FlagSide = 24;
    private const float BandHigh = 3;
    private const float ButtonSide = 28;
    private const float SignSide = 12;
    private const float Pale = 0.45f;

    private readonly GameSetup _setup = null!;
    private readonly Texts _texts = null!;
    private readonly int? _place;
    private readonly SetupChoice _people = null!;
    private readonly ColorRect? _band;
    private readonly FlagSign _flag = null!;
    private readonly Label _name = null!;
    private readonly Label _kind = null!;
    private readonly SetupRow[] _rows = [];
    private readonly VBoxContainer _inSight = null!;
    private readonly VBoxContainer _behind = null!;
    private readonly StoneButton? _more;
    private readonly Glyph _arrow = new(Sign.More, SignSide, Style.TerracottaDark);
    private bool _hasRoom = true;

    public CityCard()
    {
    }

    /// <param name="setup">The choices of the page.</param>
    /// <param name="place">The place of a neighbor in the list, or null for the city of the player.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="width">The whole width of the card.</param>
    public CityCard(GameSetup setup, int? place, Texts texts, float width)
    {
        (_setup, _place, _texts) = (setup, place, texts);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 2);
        SetupChoice[] choices = [.. setup.Choices.Where(choice => place is null ? choice.Part == SetupPart.You : choice.Neighbor == place)];
        _people = choices.Single(choice => choice.Words == "civilization");
        _flag = new FlagSign(CityFlag.Of(place ?? 0), FlagSide);
        _name = Style.Text("", Style.Name, Style.TerracottaDark, true);
        _name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _kind = Style.Text("", Style.Lead);
        var head = Style.Row(Style.Near, _flag, TipLayer.For(_name, () => new(_name.Text, setup.HelpOf(_people, texts))), _kind);
        head.CustomMinimumSize = new(width, ChoiceStrip.Height);
        (_name.SizeFlagsVertical, _kind.SizeFlagsVertical) = (SizeFlags.ShrinkCenter, SizeFlags.ShrinkCenter);

        // A choice with one option is no choice. The head says the people then.
        _rows = [.. choices.Where(choice => choice.Options.Count > 1).Select(choice => new SetupRow(setup, choice, texts, width, choice == _people ? () => texts["setup.civilization"] : null))];
        SetupRow[] In(bool isBehind) => [.. _rows.Where(row => choices.Single(choice => choice.Key == row.Key).Part == SetupPart.BehindNeighbor == isBehind)];
        (_inSight, _behind) = (Style.Column(2, In(false)), Style.Column(2, In(true)));
        foreach (var row in _rows)
        {
            row.Changed += () => Changed?.Invoke();
        }

        // In the order of the head of each panel: the arrow for more, and then the button that ends it.
        if (place is { } neighbor)
        {
            _band = Style.Quiet(new ColorRect { Color = new(CityFlag.Of(neighbor).Cloth), CustomMinimumSize = new(0, BandHigh) });
            AddChild(_band);
            var key = $"menu.{GameSetup.NeighborAt(neighbor)}";
            _more = SignButton.Of($"{key}.more", _arrow, () => IsOpen = !IsOpen, ButtonSide, ButtonKind.Quiet);
            ChoiceStrip.Explain(_more, () => new(_more!.AccessibilityName));
            Remover = SignButton.Of($"{key}.remove", new(Sign.Close, SignSide, Style.TerracottaDark), () => Removed?.Invoke(), ButtonSide, ButtonKind.Quiet);
            Remover.AccessibilityName = texts["setup.neighbor-remove"];
            ChoiceStrip.Explain(Remover, () => new(Remover.AccessibilityName));
            head.AddChild(Style.Row(0, _more, Remover));
        }
        AddChild(head);
        AddChild(_inSight);
        AddChild(_behind);

        // A choice of the last game must not hide.
        IsOpen = In(true).Any(row => setup[row.Key] != choices.Single(choice => choice.Key == row.Key).Usual);
    }

    /// <summary>The player chose another option for this city.</summary>
    public event Action? Changed;

    /// <summary>The player takes this neighbor away.</summary>
    public event Action? Removed;

    /// <summary>The button that takes this neighbor away, or null on the card of the player.</summary>
    public StoneButton? Remover { get; }

    /// <summary>The first part that the keyboard can reach, or null when there is nothing to choose.</summary>
    public Control? Holder => _hasRoom ? _rows.FirstOrDefault()?.Holder : Remover;

    /// <summary>The arrow is open.</summary>
    public bool IsOpen
    {
        get;
        set
        {
            field = value;
            _behind.Visible = value && _hasRoom;
            if (_more is not null)
            {
                _arrow.Sign = value ? Sign.Less : Sign.More;
                _more.AccessibilityName = _texts[value ? "panel.less" : "panel.more"];
            }
        }
    }

    /// <summary>Shows the choices of this moment.</summary>
    /// <param name="flag">The flag of the city.</param>
    /// <param name="hasRoom">The land has a place for it. Without one, the card has only its head.</param>
    public void Refresh(CityFlag flag, bool hasRoom)
    {
        _hasRoom = hasRoom;
        _flag.Flag = flag;
        _name.Text = _place is not { } place ? _texts["setup.people"] : _setup.NeighborCount == 1 ? _texts["setup.neighbor"] : _texts["setup.neighbor-number", place + 1];
        _kind.Text = !hasRoom ? _texts["setup.neighbor-no-room"] : _people.Options.Count == 1 ? _setup.NameOf(_people, _texts) : "";
        _kind.AddThemeColorOverride("font_color", hasRoom ? Style.Ink : Style.Bad);
        _flag.Modulate = _name.Modulate = new(1, 1, 1, hasRoom ? 1 : Pale);
        _band?.Modulate = _flag.Modulate;
        _inSight.Visible = hasRoom;
        _more?.Visible = hasRoom;
        _behind.Visible = IsOpen && hasRoom;
        foreach (var row in _rows)
        {
            row.Refresh();
        }
    }
}
