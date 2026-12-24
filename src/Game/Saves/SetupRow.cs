using Godot;
using Terra.Game.Interface;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>
/// One choice on the page of a new game: the seal of the city, whose it is, the option, and an arrow at each side of it.
/// The arrows of the keyboard change it too. A choice with one option is only words.
/// </summary>
internal sealed partial class SetupRow : VBoxContainer
{
    private const float ArrowSide = 34;
    private const float LargeSeal = 44;

    // Without the sentence, six cities have their room on a small screen.
    private const float SmallSeal = 36;

    private readonly GameSetup _setup = null!;
    private readonly SetupChoice _choice = null!;
    private readonly Texts _texts = null!;
    private readonly float _width;
    private readonly Seal? _seal;
    private readonly StoneButton? _option;
    private readonly Label _whose = null!;
    private readonly Label _only = null!;
    private readonly Label? _help;

    public SetupRow()
    {
    }

    /// <param name="setup">The choices of the page.</param>
    /// <param name="choice">The choice of this row.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="width">The whole width of the row.</param>
    /// <param name="hasHelp">The page has the room for a sentence about the option. Else it is only in the tip.</param>
    public SetupRow(GameSetup setup, SetupChoice choice, Texts texts, float width, bool hasHelp)
    {
        (_setup, _choice, _texts, _width) = (setup, choice, texts, width);
        Style.Quiet(this);
        AddThemeConstantOverride("separation", 2);
        AddChild(new PartLine());
        var seal = hasHelp ? LargeSeal : SmallSeal;
        var row = Style.Row(12);
        if (choice.Part == SetupPart.City)
        {
            row.AddChild(_seal = new Seal(seal));
        }
        _whose = Style.Text(texts[$"setup.{choice.Key}"], Style.Small, Style.SoftInk);
        _only = Style.Text("", Style.Part, Style.Ink, true);
        _only.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var words = Style.Column(-5, _whose, _only);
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
        all.CustomMinimumSize = new(width, seal + 8);
        AddChild(all);
        if (hasHelp)
        {
            // The sentence has always the same room, so the page never moves under the mouse.
            _help = Style.Sentence("", width, Style.Body, Style.SoftInk);
            _help.CustomMinimumSize = new(width, 46);
            AddChild(_help);
            return;
        }
        TipLayer.For(_option ?? all, () => new(_only.Text, _setup.HelpOf(_choice, _texts)));
    }

    /// <summary>The player chose another option.</summary>
    public event Action? Changed;

    public string Key => _choice.Key;

    /// <summary>The part that the keyboard can reach, or null when there is nothing to choose.</summary>
    public Control? Holder => _option;

    /// <summary>For a robot: `neighbor=none`.</summary>
    public bool Shows(string option) => option == $"{_choice.Key}={_setup[_choice.Key]}";

    /// <summary>Shows the option of this moment.</summary>
    /// <param name="color">The color of the city.</param>
    /// <param name="problem">Why the choice cannot come true on this land, or null.</param>
    public void Refresh(Color color, string? problem = null)
    {
        _only.Text = _setup.NameOf(_choice, _texts);
        _whose.Text = problem ?? _texts[$"setup.{_choice.Key}"];
        _whose.AddThemeColorOverride("font_color", problem is null ? Style.SoftInk : Style.Bad);
        if (_help is not null)
        {
            Style.Say(_help, _setup.HelpOf(_choice, _texts), _width);
        }
        if (_seal is not null)
        {
            _seal.Color = color;
        }
    }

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
