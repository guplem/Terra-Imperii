using Godot;
using Terra.Game.Interface;
using Terra.Game.Play;
using Terra.Play.Money;

namespace Terra.Game.Money;

/// <summary>The control of the tax: its name at the left, and its steps at the right.</summary>
internal sealed partial class TaxView : HBoxContainer
{
    private const float NameWide = 98;

    // The tip asks in each picture, and the look into the future takes a moment.
    private const ulong Fresh = 700;
    private readonly PlayState _play;
    private readonly Action _chosen;
    private readonly Steps _steps = new();
    private (int Step, ulong At, string Text) _more = (-1, 0, "");
    private int _shown = -1;

    /// <param name="play">It gives the order.</param>
    /// <param name="row">The control.</param>
    /// <param name="chosen">The page shows the new step at once.</param>
    public TaxView(PlayState play, TaxRow row, Action chosen)
    {
        (_play, _chosen) = (play, chosen);
        Name = "TaxSteps";
        AddThemeConstantOverride("separation", 5);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var name = Style.Text(row.Name, Style.Body);
        name.CustomMinimumSize = new(NameWide, 0);
        AddChild(name);
        AddChild(_steps);
        Show(row);
    }

    public TaxView()
        : this(null!, new("", [], 0), () => { })
    {
    }

    public void Show(TaxRow row)
    {
        if (row.Chosen == _shown)
        {
            return;
        }
        _shown = row.Chosen;
        (_more, AccessibilityName) = ((-1, 0, ""), $"{row.Name}: {row.Steps.ElementAtOrDefault(row.Chosen)}");
        _steps.Set([.. row.Steps.Select((word, step) => new Step(word, () => Choose(step), $"Tax{step}", () => new($"{row.Name}: {word}", MoreOf(step))))], row.Chosen);
    }

    // The buttons are made again, so the click ends first.
    private void Choose(int step)
    {
        _play.ChooseTax(step);
        Callable.From(_chosen).CallDeferred();
    }

    private string MoreOf(int step)
    {
        if (_more.Step != step || Time.GetTicksMsec() - _more.At > Fresh)
        {
            _more = (step, Time.GetTicksMsec(), _play.TaxMore(step));
        }
        return _more.Text;
    }
}
