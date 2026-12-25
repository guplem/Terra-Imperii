using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>
/// One choice on the page of a new game: the seal of the city, whose it is, the option, and an arrow at each side of it.
/// The arrows of the keyboard change it too. A choice with one option is only words. The row of a neighbor is small: its
/// flag says which city it is, and it has no sentence.
/// </summary>
internal sealed partial class SetupRow : VBoxContainer
{
    private const float ArrowSide = 34;
    private const float LargeSeal = 44;

    // Without the sentence, six cities have their room on a small screen.
    private const float SmallSeal = 36;
    private const float FlagSide = 28;
    private const float Pale = 0.35f;

    private readonly GameSetup _setup = null!;
    private readonly SetupChoice _choice = null!;
    private readonly Texts _texts = null!;
    private readonly float _width;
    private readonly Seal? _seal;
    private readonly FlagSign? _flag;
    private readonly HBoxContainer? _flags;
    private readonly StoneButton? _option;
    private readonly Label _whose = null!;
    private readonly Label _only = null!;
    private readonly Label? _help;
    private readonly Func<string>? _name;
    private int? _room;

    public SetupRow()
    {
    }

    /// <param name="setup">The choices of the page.</param>
    /// <param name="choice">The choice of this row.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="width">The whole width of the row.</param>
    /// <param name="name">A longer name for the option of this moment, or null.</param>
    /// <param name="hasHelp">The page has the room for a sentence about the option. Else it is only in the tip.</param>
    public SetupRow(GameSetup setup, SetupChoice choice, Texts texts, float width, bool hasHelp, Func<string>? name = null)
    {
        (_setup, _choice, _texts, _width, _name) = (setup, choice, texts, width, name);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 2);
        var isNeighbor = choice.Part == SetupPart.Neighbor;

        // The size stands with the words about the land, as one line of them.
        var isLine = choice.Part == SetupPart.Land;

        // When each neighbor has a row of its own, the number leaves its room to them, and its sentence is in the tip.
        var isNumber = choice.Key == GameSetup.Neighbors;
        hasHelp &= !isNeighbor && !isLine && !(isNumber && setup.HasNeighborRows);
        var isBelow = choice.Below is not null;
        hasHelp &= !isBelow;
        var seal = hasHelp ? LargeSeal : SmallSeal;
        var row = Style.Row(12);
        if (isNeighbor)
        {
            row.AddChild(_flag = new FlagSign(CityFlag.Of(0), FlagSide));
        }
        else if (!isBelow && !isLine)
        {
            // A row below another one belongs to it: no line, and its sentence is in the tip.
            AddChild(new PartLine());
            if (choice.Key == GameSetup.People)
            {
                row.AddChild(_seal = new Seal(seal));
            }
        }
        _whose = Style.Text(texts[$"setup.{choice.Topic}"], Style.Small, Style.SoftInk);
        _whose.Visible = !isNeighbor && !isLine;
        _only = isLine ? Style.Text("", Style.Body) : Style.Text("", isNeighbor ? Style.Name : Style.Part, Style.Ink, true);
        _only.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        Control only = _only;
        if (isNumber && !setup.HasNeighborRows)
        {
            only = Style.Row(16, _only, _flags = Style.Row(8));
            _only.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
        }
        var words = Style.Column(isNumber ? -1 : -5, _whose, only);
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(words);
        Control all = row;
        if (choice.Options.Count > 1)
        {
            // The words are one large button, and the arrows stand on it.
            _option = new($"menu.setup.{choice.Key}", "", () => Turn(1), Style.Part, ButtonKind.Quiet);
            _option.GuiInput += input =>
            {
                if ((input.IsActionPressed("ui_left", true) ? -1 : input.IsActionPressed("ui_right", true) ? 1 : 0) is var step and not 0)
                {
                    _option.AcceptEvent();
                    Turn(step);
                }
            };
            row.AddChild(Style.Row(6, Arrow("before", Sign.Left, -1), Arrow("next", Sign.Right, 1)));
            var inside = Style.Quiet(new MarginContainer());
            inside.AddThemeConstantOverride("margin_right", 6);
            inside.AddChild(row);
            all = Style.Quiet(new MarginContainer());
            all.AddChild(_option);
            all.AddChild(inside);
        }
        all.CustomMinimumSize = new(width, isNeighbor || isLine ? ArrowSide + 2 : seal + (isBelow ? 0 : 8));
        AddChild(all);
        if (hasHelp)
        {
            // The sentence has always the same room, so the page never moves under the mouse.
            _help = Style.Sentence("", width, Style.Body, Style.SoftInk);
            _help.CustomMinimumSize = new(width, 46);
            AddChild(_help);
            return;
        }
        TipLayer.For(_option ?? all, () => new(_setup.NameOf(_choice, _texts), _setup.HelpOf(_choice, _texts)));
    }

    /// <summary>The player chose another option.</summary>
    public event Action? Changed;

    public string Key => _choice.Key;

    /// <summary>The part that the keyboard can reach, or null when there is nothing to choose.</summary>
    public Control? Holder => _option;

    /// <summary>For a robot: `neighbors=3`.</summary>
    public bool Shows(string option) => option == $"{_choice.Key}={_setup[_choice.Key]}";

    /// <summary>Shows the option of this moment.</summary>
    /// <param name="flag">The flag of the city.</param>
    /// <param name="problem">Why the choice cannot come true on this land, or null.</param>
    public void Refresh(CityFlag flag, string? problem = null)
    {
        _only.Text = _name?.Invoke() ?? _setup.NameOf(_choice, _texts);
        // The title stays, because a number alone says nothing.
        var title = _texts[$"setup.{_choice.Topic}"];
        _whose.Text = problem is null ? title : $"{title}: {problem}";
        _whose.AddThemeColorOverride("font_color", problem is null ? Style.SoftInk : Style.Bad);
        if (_help is not null)
        {
            Style.Say(_help, _setup.HelpOf(_choice, _texts), _width);
        }
        _seal?.Color = new(flag.Cloth);
        _flag?.Flag = flag;
    }

    /// <summary>Shows the flags of so many neighbors beside the number. One with no room on the land is pale.</summary>
    public void ShowFlags(int count, int? room)
    {
        if (_flags is null || (_flags.GetChildCount() == count && _room == room))
        {
            return;
        }
        _room = room;
        Style.Clear(_flags);
        for (var place = 0; place < count; place++)
        {
            _flags.AddChild(new FlagSign(CityFlag.Of(place), FlagSide) { Modulate = new(1, 1, 1, place < (room ?? count) ? 1 : Pale) });
        }
    }

    /// <summary>The row of a city that the player does not want is away. One with no room on the land is pale.</summary>
    public void Show(bool isWanted, bool hasRoom) => (Visible, Modulate) = (isWanted, new(1, 1, 1, hasRoom ? 1 : Pale));

    private StoneButton Arrow(string name, Sign sign, int step)
    {
        var button = new StoneButton($"menu.setup.{_choice.Key}.{name}", "", () => Turn(step), Style.Name, ButtonKind.Plain, ArrowSide / 2)
        {
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new(ArrowSide, ArrowSide),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var glyph = new Glyph(sign, 15, Style.TerracottaDark);
        glyph.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (glyph.OffsetLeft, glyph.OffsetTop, glyph.OffsetRight, glyph.OffsetBottom) = (10, 10, -10, -10);
        button.AddChild(glyph);
        return button;
    }

    private void Turn(int step)
    {
        _setup.Turn(_choice, step);
        Changed?.Invoke();
    }
}
