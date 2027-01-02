using Godot;
using Terra.Play.Goods;
using Terra.Play.Words;
using Terra.Sim.Goods;

namespace Terra.Game.Interface;

/// <summary>
/// One goal that the player can change: the good and what happens with it, a line with the goal as its knob and with what is there as its
/// color, the number with its steps, and the way back to the city.
/// </summary>
internal sealed partial class GoalRow : PanelContainer
{
    private const float WordsWide = 112;
    private const float NumberWide = 28;
    private const float StepSide = 24;
    private const float SliderWide = 74;
    private const float High = 38;

    private readonly Action<ShelfRow?> _give;
    private readonly Label _state = Style.Text("", Style.Small, Style.SoftInk);
    private readonly Label _number = Style.Text("", Style.Body);
    private readonly StoneSlider? _slider;
    private readonly WordButton? _auto;
    private readonly Texts _texts = null!;
    private ShelfRow _row = new(Good.None, "", 0, 0, 0);
    private bool _isTouched;
    private bool _isSetting;

    public GoalRow() => _give = _ => { };

    /// <param name="texts">The words.</param>
    /// <param name="picture">The good.</param>
    /// <param name="row">Its numbers.</param>
    /// <param name="give">The player chose another goal, or null to let the city choose.</param>
    public GoalRow(Texts texts, Control picture, ShelfRow row, Action<ShelfRow?> give)
    {
        (_texts, _give, _row, Name) = (texts, give, row, $"Goal{row.Good}");
        CustomMinimumSize = new(0, High);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        Style.Quiet(this);
        var words = Style.Column(-3, Style.Text(TopBar.Capital(row.Name), Style.Small), _state);
        words.CustomMinimumSize = new(WordsWide, 0);
        words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foreach (var label in words.GetChildren().OfType<Label>())
        {
            (label.ClipText, label.TextOverrunBehavior) = (true, TextServer.OverrunBehavior.TrimEllipsis);
        }
        var line = Style.Row(5, picture, words);
        AddChild(line);
        Paint();
        if (!row.CanChoose)
        {
            // The tools belong to the people who work there, so there is nothing to choose.
            _state.ClipText = false;
            _number.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _number.HorizontalAlignment = HorizontalAlignment.Right;
            line.AddChild(_number);
            line.AddChild(Style.Text(texts["goal.auto"], Style.Small, Style.SoftInk));
            return;
        }
        _slider = new StoneSlider($"Goal{row.Good}", row.Goal, row.Room, 1, SliderWide) { Name = $"Goal{row.Good}Slider" };
        _slider.DragStarted += () => IsHeld = true;
        _slider.DragEnded += _ =>
        {
            IsHeld = false;

            // Else the arrows that move the camera would move the number too.
            _slider.ReleaseFocus();
            Send(ShelfRows.Move(_row, (int)_slider.Value));
        };
        _slider.ValueChanged += value =>
        {
            if (_isSetting)
            {
                return;
            }
            var next = ShelfRows.Move(_row, (int)value);
            Move(next.Goal);
            Write(next);
            if (!IsHeld)
            {
                Send(next);
            }
        };
        _number.CustomMinimumSize = new(NumberWide, 0);
        _number.HorizontalAlignment = HorizontalAlignment.Center;
        _auto = TipLayer.For(new WordButton(Style.Text(texts["goal.auto"], Style.Small), Turn) { Name = $"GoalAuto{row.Good}", IsLink = true, SizeFlagsVertical = SizeFlags.ShrinkCenter },
            () => new(texts["goal.auto"], texts[_row.IsOwn ? "goal.auto.off" : "goal.auto.on"]));
        foreach (var part in (Control[])[_slider, Step("Less", "−", -1), _number, Step("More", "+", 1), _auto])
        {
            line.AddChild(part);
        }
    }

    /// <summary>The player holds the knob, so nothing else may change the number.</summary>
    public bool IsHeld { get; private set; }

    /// <param name="row">The numbers of now.</param>
    /// <param name="isTouched">The player changed it since the list is open.</param>
    public void Set(ShelfRow row, bool isTouched)
    {
        _row = row;
        _state.Text = row.State;
        _state.AddThemeColorOverride("font_color", row.IsMissing ? Style.Care : Style.SoftInk);
        AccessibilityName = $"{row.Name}: {row.Count}. {row.State}";
        if (isTouched != _isTouched)
        {
            _isTouched = isTouched;
            Paint();
        }
        if (_slider is null || _auto is null)
        {
            _number.Text = row.Count;
            return;
        }
        Move(row.Goal);
        _slider.Filled = row.Ready;
        _auto.IsMain = !row.IsOwn;
        Write(row);
    }

    // With no goal, the good still comes in. Only the player can say "none".
    private void Write(ShelfRow row) => _number.Text = row is { Goal: 0, IsNone: false } && _row.Goal == 0 ? "–" : $"{row.Goal}";

    private void Turn()
    {
        if (ShelfRows.CanTurn(_row))
        {
            _give(_row.IsOwn ? null : _row);
        }
    }

    private void Move(int goal)
    {
        if (_slider is null || (int)_slider.Value == goal)
        {
            return;
        }
        _isSetting = true;
        _slider.Value = goal;
        _isSetting = false;
    }

    private WordButton Step(string name, string word, int way)
    {
        var text = Style.Text(word, Style.Body);
        text.HorizontalAlignment = HorizontalAlignment.Center;
        return new WordButton(text, () =>
        {
            if (ShelfRows.Next(_row, way) is { } next)
            {
                _give(next);
            }
        })
        {
            Name = $"Goal{name}{_row.Good}",
            IsLink = true,
            CustomMinimumSize = new(StepSide, 0),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            AccessibilityName = _texts[way < 0 ? "goal.less" : "goal.more"],
        };
    }

    private void Send(ShelfRow next)
    {
        if (next.Goal != _row.Goal)
        {
            Write(next);
            _give(next);
        }
    }

    private void Paint()
    {
        var box = Style.Box(new Color(Style.StoneActive, _isTouched ? 0.35f : 0), Colors.Transparent, width: 0);
        (box.ContentMarginLeft, box.ContentMarginRight) = (4, 4);
        AddThemeStyleboxOverride("panel", box);
    }
}
