using Godot;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>
/// The list above the card of a person: what they do now, and then what comes after it. It takes the place of the line below
/// the name. A cross stands at each order of the player.
/// </summary>
internal sealed partial class SelectionPanel
{
    private const int FewSteps = 4;
    private const float CrossSide = 24;
    private const float StepsMargin = 11;
    private const float StepsGap = 8;

    // The first row with its frame. The part behind the arrow of the card leaves this room.
    private const float StepsRoom = 64;

    private StateLine? _stepNow;
    private StepNumber? _stepNumber;
    private int _stepGoal;
    private string _stepShape = "";
    private bool _showsAllSteps;
    private int _stepPerson;

    /// <summary>The list. It is a plate of its own, because it stands above the card.</summary>
    public MarblePlate Steps { get; } = new((int)StepsMargin) { Name = "Steps", Visible = false, HasTipsBeside = true };

    /// <summary>The list and the card, for what stands beside them.</summary>
    public IEnumerable<MarblePlate> Plates => [this, Steps];

    /// <summary>The list must stay below this, such as a lesson or the top bar.</summary>
    public Func<float> StepsTop { get; set; } = () => 0;

    /// <summary>The list ends before this when it stands beside the card.</summary>
    public Func<float> StepsEnd { get; set; } = () => float.MaxValue;

    private void RefreshSteps()
    {
        var rows = _play.Steps;
        Steps.IsOpen = IsOpen && rows.Count > 0;
        if (!Steps.IsOpen)
        {
            _stepShape = "";
            return;
        }
        var person = _play.Selection.Items[0];
        (_showsAllSteps, _stepPerson) = (_showsAllSteps && _stepPerson == person, person);
        var room = Position.Y - StepsGap - StepsTop();
        _showsAllSteps &= StepsEnd() >= Position.X + Size.X + StepsGap + Steps.Size.X;
        var shape = $"{person}|{room:F0}|{_showsAllSteps}|{rows[0].Number}|{rows[0].Step}|{string.Join('|', rows.Skip(1))}";
        if (shape != _stepShape)
        {
            _stepShape = shape;
            BuildSteps(person, rows, room);
        }
        ShowNow(rows[0]);
        Steps.ResetSize();

        // With no room above the card, the list stands beside it: all rows at once, or the action of now.
        var isAbove = Steps.Size.Y <= room;
        Steps.Position = isAbove ? new(Position.X, Position.Y - Steps.Size.Y - StepsGap) : new(Position.X + Size.X + StepsGap, Position.Y + Size.Y - Steps.Size.Y);
    }

    private void BuildSteps(int person, IReadOnlyList<StepRow> rows, float room)
    {
        Style.Clear(Steps);
        var now = DoingOf(person);
        _stepNow = new StateLine { Name = "Now", Room = Wide - StepNumber.Side - CrossSide - (4 * Style.Near) };
        _stepNumber = new StepNumber();
        _stepGoal = -1;
        var first = Row(rows[0], _stepNumber, _stepNow, true);
        TipLayer.For(first, () => new(now() is { More.Length: > 0 } state ? state.More : now().Words, "", Texts["step.help"]));
        var list = Style.Column(2, first);
        Steps.AddChild(list);
        var left = room - (2 * StepsMargin) - first.GetCombinedMinimumSize().Y;
        Control[] later = [.. rows.Skip(1).Select(row =>
        {
            var number = new StepNumber();
            number.Set(row.Number, false);
            var words = Style.Text(row.Words, Style.Body);
            (words.SizeFlagsHorizontal, words.TextOverrunBehavior, words.ClipText) = (SizeFlags.ExpandFill, TextServer.OverrunBehavior.TrimEllipsis, true);
            return TipLayer.For(Row(row, number, words, false), () => new(row.Words));
        })];
        if (later.Length == 0)
        {
            return;
        }
        // A new row knows its height only in the tree.
        var inside = Style.Column(0);
        list.AddChild(inside);
        foreach (var row in later)
        {
            inside.AddChild(row);
        }
        var high = later.Max(row => row.GetCombinedMinimumSize().Y);
        var fits = Mathf.Max(0, (int)((left - 2) / high));

        // "1 more" would take the room of that one.
        var few = later.Length <= FewSteps && later.Length <= fits ? later.Length : Mathf.Max(0, Mathf.Min(FewSteps - 1, fits - 1));
        if (few == later.Length)
        {
            return;
        }
        if (!_showsAllSteps)
        {
            foreach (var row in later.Skip(few))
            {
                row.Visible = false;
            }
        }
        list.AddChild(new WordButton(Style.Text(_showsAllSteps ? Texts["step.less"] : Texts["step.more", later.Length - few], Style.Small, Style.SoftInk), () =>
        {
            // The button goes away with the old list, so its click ends first.
            _showsAllSteps = !_showsAllSteps;
        })
        {
            Name = "MoreSteps",
            IsBare = true,
        });
    }

    private HBoxContainer Row(StepRow row, StepNumber number, Control words, bool isNow)
    {
        var inside = Style.Row(Style.Near, number, words);
        if (row.HasPin)
        {
            inside.AddChild(new Glyph(Sign.Pin, 16, Style.TerracottaDark) { SizeFlagsVertical = SizeFlags.ShrinkCenter });
        }
        var button = new WordButton(inside, () =>
        {
            if (_play.Steps.FirstOrDefault(other => other.Number == row.Number && (isNow || other == row)) is { At: { } place })
            {
                _play.LookAt(place);
            }
        })
        {
            Name = isNow ? "StepNow" : $"Step{row.Number}",
            IsBare = !isNow,
            IsMain = isNow,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Inset = 4,
        };
        var cross = new SlotButton(CrossSide, "", () => _play.DropStep(row.Step ?? 0), sign: Sign.Close)
        {
            IsBare = true,
            Name = isNow ? "DropNow" : $"Drop{row.Number}",
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            Tip = () => new(Texts["step.drop"], Texts["step.drop.help"]),
        };
        var whole = Style.Row(Style.Tight, button, row.Step is null ? Style.Quiet(new Control { CustomMinimumSize = new(CrossSide, 0) }) : cross);
        if (row.Step is null)
        {
            cross.Free();
        }
        whole.CustomMinimumSize = new(Wide, 0);
        return whole;
    }

    private void ShowNow(StepRow row)
    {
        _stepNumber!.Set(row.Number, true);
        _stepNow!.Set(row.Words);
        if (_stepGoal == row.Goal)
        {
            return;
        }
        _stepGoal = row.Goal;
        var goal = row.Goal;
        var name = goal == 0 ? "" : TopBar.Capital(PersonNow.Of(World, Texts, _stepPerson).Link);
        _stepNow.LinkTo(name.Length > 0 ? StateLine.Link(PictureOf(goal), name, () => _play.GoTo([goal])) : null);
    }
}
