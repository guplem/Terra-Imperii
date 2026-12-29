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
    private const float ButtonSide = 28;

    // The cross takes the neighbor away at once, so the arrow is not close to it.
    private const int BetweenButtons = 12;

    // The line stands beside the words, as the sign of the chosen land in its list.
    private const float LineWide = 4;
    private const float LineAt = -12;
    private const float SignSide = 12;
    private const float Pale = 0.45f;

    private readonly GameSetup _setup = null!;
    private readonly Texts _texts = null!;
    private readonly int? _place;
    private readonly SetupChoice _people = null!;
    private readonly FlagSign _flag = null!;
    private readonly Label _name = null!;
    private readonly Label _kind = null!;
    private readonly SetupRow[] _rows = [];
    private readonly VBoxContainer _inSight = null!;
    private readonly VBoxContainer _behind = null!;
    private readonly Control? _field;
    private readonly StoneButton? _more;
    private readonly Glyph _arrow = new(Sign.More, SignSide, Style.TerracottaDark);

    public CityCard()
    {
    }

    /// <param name="setup">The choices of the page.</param>
    /// <param name="place">The place of a neighbor in the list, or null for the city of the player.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="width">The whole width of the card.</param>
    /// <param name="field">What stands beside the name of the player: the field for the name of the imperium.</param>
    public CityCard(GameSetup setup, int? place, Texts texts, float width, Control? field = null)
    {
        (_setup, _place, _texts, _field) = (setup, place, texts, field);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 2);
        SetupChoice[] choices = [.. setup.Choices.Where(choice => place is null ? choice.Part == SetupPart.You : choice.Neighbor == place)];
        _people = choices.Single(choice => choice.Words == "civilization");
        _flag = new FlagSign(CityFlag.Of(place ?? 0), FlagSide);
        _name = Style.Text("", Style.Name, Style.TerracottaDark, true);
        _name.SizeFlagsHorizontal = field is null ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin;
        _kind = Style.Text("", Style.Lead);
        var head = Style.Row(Style.Near, _flag, TipLayer.For(_name, () => new(_name.Text, setup.HelpOf(_people, texts))), _kind);
        if (field is not null)
        {
            head.AddChild(field);
            head.MoveChild(field, _kind.GetIndex());
        }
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
            var key = $"menu.{GameSetup.NeighborAt(neighbor)}";
            _more = SignButton.Of($"{key}.more", _arrow, Turn, ButtonSide, ButtonKind.Quiet);
            ChoiceStrip.Explain(_more, () => new(_more!.AccessibilityName));
            Remover = SignButton.Of($"{key}.remove", new(Sign.Close, SignSide, Style.TerracottaDark), () => Removed?.Invoke(), ButtonSide, ButtonKind.Quiet);
            ChoiceStrip.Explain(Remover, () => new(Remover.AccessibilityName));
            head.AddChild(Style.Row(BetweenButtons, _more, Remover));

            // By itself, the engine goes from the cross to the strip below it.
            Ready += () => (_more.FocusNeighborRight, Remover.FocusNeighborLeft) = (Remover.GetPath(), _more.GetPath());
        }
        else
        {
            // The names of all peoples stand in one column.
            head.AddChild(Style.Quiet(new Control { CustomMinimumSize = new((2 * ButtonSide) + BetweenButtons, 0) }));
        }
        AddChild(head);
        AddChild(_inSight);
        AddChild(_behind);

        // A choice of the last game must not hide.
        IsOpen = In(true).Any(row => setup[row.Key] != choices.Single(choice => choice.Key == row.Key).Usual);
    }

    /// <summary>The player chose another option for this city.</summary>
    public event Action? Changed;

    /// <summary>The player opened the arrow, and wants to see what it has.</summary>
    public event Action? Opened;

    /// <summary>The arrow opened or closed, so the card has other lines.</summary>
    public event Action? Folded;

    /// <summary>The player takes this neighbor away.</summary>
    public event Action? Removed;

    /// <summary>The button that takes this neighbor away, or null on the card of the player.</summary>
    public StoneButton? Remover { get; }

    /// <summary>The land has a place for this city.</summary>
    public bool HasRoom { get; private set; } = true;

    /// <summary>The first part that the keyboard can reach, or null when there is nothing to choose.</summary>
    public Control? Holder => HasRoom ? _rows.FirstOrDefault()?.Holder : Remover;

    /// <summary>The lines of this card for the keyboard, from above: the parts of each one, and the part that the arrows up and down go to.</summary>
    public IEnumerable<(IReadOnlyList<Control> Parts, Control Holder)> Lines =>
    [
        .. _field is { } name ? ((IReadOnlyList<Control>, Control)[])[([name], name)] : [],
        .. _more is null || Remover is null ? [] : ((IReadOnlyList<Control>, Control)[])[HasRoom ? ([_more, Remover], _more) : ([Remover], Remover)],
        .. _rows.Where(row => HasRoom && row.Holder is not null && (IsOpen || _inSight.IsAncestorOf(row))).Select(row => (row.Parts, row.Holder!)),
    ];

    /// <summary>The arrow is open.</summary>
    public bool IsOpen
    {
        get;
        set
        {
            field = value;
            _behind.Visible = value && HasRoom;
            if (_more is not null)
            {
                _arrow.Sign = value ? Sign.Less : Sign.More;
            }
            Tell();
            Folded?.Invoke();
        }
    }

    /// <summary>Shows the choices of this moment.</summary>
    /// <param name="flag">The flag of the city.</param>
    /// <param name="hasRoom">The land has a place for it. Without one, the card has only its head.</param>
    public void Refresh(CityFlag flag, bool hasRoom)
    {
        HasRoom = hasRoom;
        _flag.Flag = flag;
        _name.Text = _place is { } place ? _setup.TitleOf(place, _texts) : _texts["setup.people"];
        _kind.Text = !hasRoom ? _texts["setup.neighbor-no-room"] : _people.Options.Count == 1 ? _setup.NameOf(_people, _texts) : "";
        _kind.AddThemeColorOverride("font_color", hasRoom ? Style.Ink : Style.SoftInk);
        _flag.Modulate = _name.Modulate = new(1, 1, 1, hasRoom ? 1 : Pale);
        _inSight.Visible = hasRoom;
        _more?.Visible = hasRoom;
        _behind.Visible = IsOpen && hasRoom;
        Tell();
        QueueRedraw();
        foreach (var row in _rows)
        {
            row.Refresh();
        }
    }

    // The color of the city beside all its rows. So each row shows its owner, also when the head is out of sight.
    public override void _Draw()
    {
        var color = new Color(new Color(_flag.Flag.Cloth), HasRoom ? 1 : Pale);
        DrawStyleBox(Style.Box(color, color, LineWide / 2, 0), new Rect2(LineAt, 0, LineWide, Size.Y));
    }

    private void Turn()
    {
        IsOpen = !IsOpen;
        if (IsOpen)
        {
            Opened?.Invoke();
        }
    }

    // The number of the neighbor can change, and the arrow can turn.
    private void Tell()
    {
        if (_place is { } place)
        {
            _more?.AccessibilityName = _setup.SayOf(place, IsOpen ? "setup.neighbor-less" : "setup.neighbor-more", _texts);
            Remover?.AccessibilityName = _setup.SayOf(place, "setup.neighbor-remove", _texts);
        }
    }
}
