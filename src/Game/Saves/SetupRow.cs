using Godot;
using Terra.Game.Interface;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>
/// One choice on the page of a new game, on one line: what it is about, and its options. A few options stand on a strip.
/// With more than five, an arrow at each side changes the option, and the arrows of the keyboard too. The sentence about an
/// option is in its tip.
/// </summary>
internal sealed partial class SetupRow : HBoxContainer
{
    private const float ArrowSide = 28;

    private readonly GameSetup _setup = null!;
    private readonly SetupChoice _choice = null!;
    private readonly Texts _texts = null!;
    private readonly StoneButton[] _steps = [];
    private readonly StoneButton? _option;
    private readonly Label _whose = null!;
    private readonly Label _only = null!;
    private readonly Func<string>? _name;
    private bool _isRead;
    private StoneButton? _over;

    public SetupRow()
    {
    }

    /// <param name="setup">The choices of the page.</param>
    /// <param name="choice">The choice of this row.</param>
    /// <param name="texts">The words of the player.</param>
    /// <param name="width">The whole width of the row.</param>
    /// <param name="name">Words that say more than the title of the choice, or null.</param>
    public SetupRow(GameSetup setup, SetupChoice choice, Texts texts, float width, Func<string>? name = null)
    {
        (_setup, _choice, _texts, _name) = (setup, choice, texts, name);
        Style.Quiet(this);
        _whose = Style.Text(texts[$"setup.{choice.Topic}"], Style.Lead, Style.SoftInk);
        _whose.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _only = Style.Text("", Style.Lead);
        Control options = _only;
        if (choice.Options.Count is > 1 and <= ChoiceStrip.Most)
        {
            _steps = [.. choice.Options.Select(option => ChoiceStrip.Step($"menu.setup.{choice.Key}.{option}", GameSetup.NameOf(choice, option, texts), () => Take(option), false, () => new(GameSetup.NameOf(choice, option, texts), GameSetup.HelpOf(choice, option, texts))))];
            options = new ChoiceStrip(_steps);
        }
        else if (choice.Options.Count > 1)
        {
            // The words are one large button between the arrows.
            _option = new($"menu.setup.{choice.Key}", "", () => Turn(1), Style.Lead, ButtonKind.Quiet);
            _option.GuiInput += input =>
            {
                if ((input.IsActionPressed("ui_left", true) ? -1 : input.IsActionPressed("ui_right", true) ? 1 : 0) is var step and not 0)
                {
                    _option.AcceptEvent();
                    Turn(step);
                }
            };
            Tip Words()
            {
                // The words can say what a click on the map does, so they count from the moment that the player sees them. They
                // stay open for many pictures and count only once, because the player can set another neighbor in the meantime.
                if (!_isRead && setup.Read(choice))
                {
                    Changed?.Invoke();
                }
                _isRead = true;
                return new(setup.NameOf(choice, texts), setup.HelpOf(choice, texts));
            }
            Explain(_option, Words);
            var inside = Style.Quiet(new MarginContainer());
            inside.AddThemeConstantOverride("margin_left", 8);
            inside.AddThemeConstantOverride("margin_right", 8);
            inside.AddChild(Style.Row(0, _only));
            var middle = Style.Quiet(new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter });
            middle.AddChild(_option);
            middle.AddChild(inside);
            _only.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            options = Style.Row(2, Arrow("before", Sign.Left, -1, Words), middle, Arrow("next", Sign.Right, 1, Words));
        }
        AddChild(ChoiceStrip.Line(_whose, options, width));
    }

    /// <summary>The player chose another option, or a click on the map does something else now.</summary>
    public event Action? Changed;

    public string Key => _choice.Key;

    /// <summary>The part that the keyboard can reach, or null when there is nothing to choose.</summary>
    public Control? Holder => _option ?? _steps.FirstOrDefault(step => step.IsActive) ?? _steps.FirstOrDefault();

    /// <summary>All parts that the keyboard can reach.</summary>
    public IReadOnlyList<Control> Parts => _option is { } option ? [option] : _steps;

    /// <summary>For a robot: `neighbors=3`.</summary>
    public bool Shows(string option) => option == $"{_choice.Key}={_setup.Now(_choice)}";

    /// <summary>Shows the option of this moment.</summary>
    public void Refresh()
    {
        foreach (var (step, option) in _steps.Zip(_choice.Options))
        {
            step.IsActive = option == _setup[_choice.Key];
        }
        _only.Text = _setup.NameOf(_choice, _texts);
        if (_isRead && _over is not null && _setup.IsPassed(_choice))
        {
            // The words say that a click moves this neighbor, and that is over.
            TipLayer.Show(null, _over);
        }
        _whose.Text = _name?.Invoke() ?? _texts[$"setup.{_choice.Topic}"];
    }

    // Who turns the arrow reads what the next option means, with no way back to the words.
    private void Explain(StoneButton part, Func<Tip> words)
    {
        part.MouseEntered += () => (_isRead, _over) = (false, part);
        part.FocusEntered += () => (_isRead, _over) = (false, part);
        ChoiceStrip.Explain(part, words);
    }

    private StoneButton Arrow(string name, Sign sign, int step, Func<Tip> words)
    {
        var button = SignButton.Of($"menu.setup.{_choice.Key}.{name}", new(sign, 12, Style.TerracottaDark), () => Turn(step), ArrowSide, ButtonKind.Plain);

        // The arrows of the keyboard do the same on the words between them.
        button.FocusMode = FocusModeEnum.None;
        Explain(button, words);
        return button;
    }

    private void Take(string option)
    {
        _setup[_choice.Key] = option;
        Changed?.Invoke();
    }

    private void Turn(int step)
    {
        _setup.Turn(_choice, step);
        Changed?.Invoke();
    }
}
