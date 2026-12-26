using Godot;

namespace Terra.Game.Interface;

/// <summary>One choice of a strip.</summary>
/// <param name="Text">One word.</param>
/// <param name="Press">What it chooses.</param>
/// <param name="Name">The name for a robot game.</param>
/// <param name="Tip">What the choice does.</param>
/// <param name="Picture">A small picture before the word, such as a flag.</param>
internal sealed record Step(string Text, Action Press, string Name, Func<Tip>? Tip = null, Control? Picture = null);

/// <summary>One of a few, on one strip. The chosen one is gold. A choice with more than five steps is a list instead.</summary>
internal sealed partial class Steps : PanelContainer
{
    private readonly HBoxContainer _row = Style.Row(0);

    public Steps()
    {
        AddThemeStyleboxOverride("panel", Style.Box(new Color(Style.StoneLight, 0.45f), Style.Line));
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
        AddChild(_row);
    }

    public Steps(IReadOnlyList<Step> steps, int chosen)
        : this() => Set(steps, chosen);

    /// <summary>Call it only after a change, because it makes the buttons again.</summary>
    /// <param name="steps">All choices, from the least to the most.</param>
    /// <param name="chosen">The place of the one that is on, or -1.</param>
    public void Set(IReadOnlyList<Step> steps, int chosen)
    {
        Style.Clear(_row);
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var tab = new PageTab(step.Text, i == chosen, step.Press, picture: step.Picture) { Name = step.Name };
            _row.AddChild(step.Tip is { } tip ? TipLayer.For(tab, tip) : tab);
        }
    }
}
