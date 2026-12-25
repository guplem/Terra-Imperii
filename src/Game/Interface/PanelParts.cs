using Godot;

namespace Terra.Game.Interface;

/// <summary>A name with a thin bar below it, for a skill or the progress of a work.</summary>
internal sealed partial class SkillLine : VBoxContainer
{
    private readonly Label _name = Style.Text("", Style.Small, Style.SoftInk);
    private readonly SeasonBar _bar = new();

    public SkillLine()
    {
        AddThemeConstantOverride("separation", 2);
        Style.Quiet(this);
        AddChild(_name);
        AddChild(_bar);
    }

    public void Set(string name, float? share)
    {
        _name.Text = share is { } part ? $"{name}  {part * 100:F0} %" : name;
        _bar.Visible = share is not null;
        _bar.Share = share ?? 0;
    }
}

/// <summary>
/// A thin bronze line between two parts of a plate. The line is soft at its edges, so it also stays when a small screen
/// makes the page smaller. A plain line of one pixel can vanish then.
/// </summary>
internal sealed partial class PartLine : Control
{
    private readonly bool _isUpright;

    public PartLine()
        : this(false)
    {
    }

    public PartLine(bool isUpright)
    {
        _isUpright = isUpright;
        CustomMinimumSize = new(4, 4);
        Style.Quiet(this);
    }

    public override void _Draw() =>
        DrawPolyline(
            _isUpright ? [new(Size.X / 2, 0), new(Size.X / 2, Size.Y)] : [new(0, Size.Y / 2), new(Size.X, Size.Y / 2)],
            Style.Line, 1.2f, true);
}
