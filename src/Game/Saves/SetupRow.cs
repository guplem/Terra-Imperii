using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;
using Terra.Play.Setup;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>
/// One choice on the page of a new game, on one line: what it is about, and its options. A few options stand on a strip.
/// With more than five, an arrow at each side changes the option, and the arrows of the keyboard too. The sentence about an
/// option is in its tip.
/// </summary>
internal sealed partial class SetupRow : VBoxContainer
{
    private const float ArrowSide = 28;
    private const float FlagSide = 24;
    private const float Pale = 0.35f;

    private readonly GameSetup _setup = null!;
    private readonly SetupChoice _choice = null!;
    private readonly Texts _texts = null!;
    private readonly FlagSign? _flag;
    private readonly HBoxContainer? _flags;
    private readonly StoneButton[] _steps = [];
    private readonly StoneButton? _option;
    private readonly Label _whose = null!;
    private readonly Label _only = null!;
    private readonly Label _problem = null!;
    private readonly Func<string>? _name;
    private int? _room;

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
        Control topic = _whose;
        if (choice.Part == SetupPart.Neighbor)
        {
            // The flag says which city it is.
            topic = Style.Row(0, _flag = new FlagSign(CityFlag.Of(0), FlagSide));
        }
        var isNumber = choice.Key == GameSetup.Neighbors;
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
            ChoiceStrip.Explain(_option, () => new(setup.NameOf(choice, texts), setup.HelpOf(choice, texts)));
            _flags = Style.Row(5);
            var inside = Style.Quiet(new MarginContainer());
            inside.AddThemeConstantOverride("margin_left", 8);
            inside.AddThemeConstantOverride("margin_right", 8);
            inside.AddChild(Style.Row(6, _only, _flags));
            var middle = Style.Quiet(new MarginContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter });
            middle.AddChild(_option);
            middle.AddChild(inside);
            _flags.Visible = isNumber;
            _only.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            options = Style.Row(2, Arrow("before", Sign.Left, -1), middle, Arrow("next", Sign.Right, 1));
        }
        AddChild(ChoiceStrip.Line(topic, options, width));

        // It says how many fit, so it needs a whole line.
        _problem = Style.Paragraph("", width, Style.Small, Style.Bad);
        _problem.Visible = false;
        AddChild(_problem);
    }

    /// <summary>The player chose another option.</summary>
    public event Action? Changed;

    public string Key => _choice.Key;

    /// <summary>The part that the keyboard can reach, or null when there is nothing to choose.</summary>
    public Control? Holder => _option ?? _steps.FirstOrDefault(step => step.IsActive) ?? _steps.FirstOrDefault();

    /// <summary>For a robot: `neighbors=3`.</summary>
    public bool Shows(string option) => option == $"{_choice.Key}={_setup[_choice.Key]}";

    /// <summary>Shows the option of this moment.</summary>
    /// <param name="flag">The flag of the city.</param>
    /// <param name="problem">Why the choice cannot come true on this land, or null.</param>
    public void Refresh(CityFlag flag, string? problem = null)
    {
        foreach (var (step, option) in _steps.Zip(_choice.Options))
        {
            step.IsActive = option == _setup[_choice.Key];
        }
        _only.Text = _setup.NameOf(_choice, _texts);
        _whose.Text = _name?.Invoke() ?? _texts[$"setup.{_choice.Topic}"];
        (_problem.Text, _problem.Visible) = (problem ?? "", problem is not null);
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
        var glyph = new Glyph(sign, 12, Style.TerracottaDark);
        glyph.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        (glyph.OffsetLeft, glyph.OffsetTop, glyph.OffsetRight, glyph.OffsetBottom) = (8, 8, -8, -8);
        button.AddChild(glyph);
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
