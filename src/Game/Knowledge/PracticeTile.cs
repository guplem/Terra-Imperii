using Godot;
using Terra.Game.History;
using Terra.Game.Interface;
using Terra.Play.Knowledge;

namespace Terra.Game.Knowledge;

/// <summary>
/// One work of the list "What do they practice?": its picture and its number, the bar, and what it leads to. A click chooses it, and a
/// click on the chosen one gives the choice back. It changes in place, so a click never loses it.
/// </summary>
internal sealed partial class PracticeTile : PanelContainer
{
    private const float PictureSize = 26;
    private const float BarWide = 110;
    private readonly Action<PracticeRow> _press;
    private readonly Label _name = Style.Text("", Style.Small);
    private readonly Label _number = Style.Text("", Style.Small, Style.SoftInk);
    private readonly Label _leads = Style.Text("", Style.Mark, Style.SoftInk);
    private readonly CountBar _bar = new();
    private PracticeRow? _row;
    private bool _isHovered;

    public PracticeTile()
        : this(null!, null, _ => { })
    {
    }

    public PracticeTile(IconStudio studio, PracticeRow? row, Action<PracticeRow> press)
    {
        _press = press;
        FocusMode = FocusModeEnum.None;
        if (row is null)
        {
            return;
        }
        (_name.SizeFlagsHorizontal, _leads.SizeFlagsHorizontal) = (SizeFlags.ExpandFill, SizeFlags.ExpandFill);
        _leads.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        (_bar.SizeFlagsHorizontal, _bar.CustomMinimumSize) = (SizeFlags.ShrinkEnd, new(BarWide, MeterBar.High));
        var words = Style.Column(0, Style.Row(Style.Near, _name, _number), Style.Row(Style.Near, _leads, _bar));
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(Style.Row(Style.Near, StatisticSigns.Picture(studio, row.Statistic, PictureSize), words));
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
        TipLayer.For(this, () => new(_row?.Name ?? "", _row?.Help ?? ""));
        Show(row);
    }

    /// <summary>The pupils practice it, and the line is gold.</summary>
    public bool IsNow => _row?.IsNow == true;

    public void Show(PracticeRow row)
    {
        _row = row;
        (_name.Text, _number.Text, _leads.Text) = (row.Name, row.Number, row.LeadsTo);
        _name.AddThemeColorOverride("font_color", row.CanChoose ? Style.Ink : Style.SoftInk);
        _bar.Set(row.Way);
        MouseDefaultCursorShape = row.CanChoose ? CursorShape.PointingHand : CursorShape.Arrow;
        AccessibilityName = $"{row.Name}: {row.Number}. {row.LeadsTo}";
        Paint();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton click || click.ButtonIndex is not (MouseButton.Left or MouseButton.Right))
        {
            return;
        }
        AcceptEvent();
        if (!click.Pressed && _row is { CanChoose: true } row && (click.ButtonIndex == MouseButton.Left || row.CanGiveBack))
        {
            _press(row);
        }
    }

    private void Hover(bool on)
    {
        _isHovered = on;
        Paint();
    }

    private void Paint()
    {
        // The same look as a line of the page of the knowledge: only the chosen one and the one below the mouse have a ground.
        var box = Style.Box(IsNow ? new Color(Style.StoneActive, 0.75f) : new Color(Style.StoneLight, _isHovered && _row?.CanChoose == true ? 0.9f : 0), Style.Terracotta, Style.Round, 0);
        box.BorderWidthLeft = IsNow ? 4 : 0;
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (7, 7, 2, 4);
        AddThemeStyleboxOverride("panel", box);
    }
}
