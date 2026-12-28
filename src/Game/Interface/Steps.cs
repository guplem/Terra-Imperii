using Godot;

namespace Terra.Game.Interface;

/// <summary>One choice of a strip.</summary>
/// <param name="Text">One word.</param>
/// <param name="Press">What it chooses.</param>
/// <param name="Name">The name for a robot game.</param>
/// <param name="Tip">What the choice does.</param>
/// <param name="Picture">A small picture before the word, such as a flag.</param>
internal sealed record Step(string Text, Action Press, string Name, Func<Tip>? Tip = null, Control? Picture = null)
{
    /// <summary>It is not possible yet: it has a lock and takes no click. Its <see cref="Tip"/> must say what is missing.</summary>
    public bool IsLocked { get; init; }
}

/// <summary>One of a few, on one strip. The chosen one is gold. A choice with more than five steps is a list instead.</summary>
internal sealed partial class Steps : PanelContainer
{
    private const float LockSide = 14;

    // Paler than an open one, and still easy to read.
    private static readonly Color Closed = new(1, 1, 1, 0.8f);
    private readonly int _letters = Style.Small;
    private readonly HBoxContainer _row = Style.Row(0);

    public Steps()
    {
        AddThemeStyleboxOverride("panel", Style.Box(new Color(Style.StoneLight, 0.45f), Style.Line));
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
        AddChild(_row);
    }

    /// <param name="letters">The size of the words. A strip that leads a whole panel has larger ones.</param>
    public Steps(IReadOnlyList<Step> steps, int chosen, int letters = Style.Small)
        : this()
    {
        _letters = letters;
        Set(steps, chosen);
    }

    /// <summary>Call it only after a change, because it makes the buttons again.</summary>
    /// <param name="steps">All choices, from the least to the most.</param>
    /// <param name="chosen">The place of the one that is on, or -1.</param>
    public void Set(IReadOnlyList<Step> steps, int chosen)
    {
        Style.Clear(_row);
        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            var tab = step.IsLocked
                ? new PageTab(step.Text, false, () => { }, _letters, new Glyph(Sign.Lock, LockSide, Style.SoftInk), isLocked: true) { Name = step.Name, Modulate = Closed }
                : new PageTab(step.Text, i == chosen, step.Press, _letters, step.Picture) { Name = step.Name };
            if (step.IsLocked)
            {
                // The name wakes up below the pointer, so the player sees what the small card is about.
                tab.MouseEntered += () => tab.Modulate = Colors.White;
                tab.MouseExited += () => tab.Modulate = Closed;
            }
            _row.AddChild(step.Tip is { } tip ? TipLayer.For(tab, tip) : tab);
        }
    }
}
