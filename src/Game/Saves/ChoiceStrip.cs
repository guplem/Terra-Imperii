using Godot;
using Terra.Game.Interface;

namespace Terra.Game.Saves;

/// <summary>One of a few choices on one strip, as <see cref="Steps"/> in a panel. The keyboard reaches each step.</summary>
internal sealed partial class ChoiceStrip : PanelContainer
{
    public const int Most = 5;

    public ChoiceStrip()
        : this([])
    {
    }

    public ChoiceStrip(IEnumerable<StoneButton> steps)
    {
        AddThemeStyleboxOverride("panel", Style.Box(new Color(Style.StoneLight, 0.45f), Style.Line));
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
        AddChild(Style.Row(0, [.. steps]));
    }

    /// <param name="key">The name for a robot, such as "quality.High".</param>
    /// <param name="words">One or two words.</param>
    /// <param name="take">What it chooses.</param>
    /// <param name="isNow">It is the chosen one.</param>
    /// <param name="tip">What it changes, in one sentence.</param>
    public static StoneButton Step(string key, string words, Action take, bool isNow, Func<Tip>? tip = null)
    {
        var step = new StoneButton(key, words, take, Style.Lead, ButtonKind.Step) { IsActive = isNow, IsTight = true };
        step.AddThemeFontOverride("font", ThemeDB.GetDefaultTheme().DefaultFont);
        if (tip is not null)
        {
            Explain(step, () => step.Disabled && step.Why.Length > 0 ? new(step.Why) : tip());
        }
        return step;
    }

    /// <summary>A tip for the mouse and for the keyboard. It stands above or below, so the other choices stay visible.</summary>
    public static T Explain<T>(T part, Func<Tip> tip)
        where T : Control
    {
        part.MouseEntered += () => TipLayer.Show(tip, part, true);
        part.MouseExited += () => TipLayer.Show(null, part);
        part.FocusEntered += () =>
        {
            if (MenuLayer.IsByKey)
            {
                TipLayer.Show(tip, part, true);
            }
        };
        part.FocusExited += () => TipLayer.Show(null, part);
        return part;
    }

    /// <summary>A line of a page: its topic at the left, and the choice at the right.</summary>
    public static HBoxContainer Line(Control topic, Control choice, float width)
    {
        topic.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        topic.SizeFlagsVertical = choice.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var line = Style.Row(10, topic, choice);
        line.CustomMinimumSize = new(width, Height);
        return line;
    }

    public const float Height = 38;
}
