using Godot;

namespace Terra.Game.Interface;

/// <summary>
/// A part that can be longer than its room. The wheel moves it. Its bar stands in the margin of the page, and it is
/// there only when it has something to show, so the parts inside always have the whole width.
/// </summary>
internal sealed partial class ScrollPart : MarginContainer
{
    // The ground of a row and its ring for the keyboard can be wider than the words. The page has this room at each side.
    private const int Beside = 14;
    private const int Bar = 6;

    // The room below a part that the list moves to.
    private const int BelowEnd = 8;

    public ScrollPart()
        : this(new Control())
    {
    }

    private readonly ScrollContainer _scroll;
    private readonly Control _inside;
    private readonly MarginContainer _room;

    /// <param name="inside">What can be longer than its room.</param>
    /// <param name="beside">The margin at each side that the bar can use. It is smaller in a box.</param>
    public ScrollPart(Control inside, int beside = Beside)
    {
        Style.Quiet(this);
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("margin_left", -beside);
        AddThemeConstantOverride("margin_right", -beside);
        var scroll = _scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Reserve,
            FollowFocus = true,
        };
        var bar = scroll.GetVScrollBar();
        bar.CustomMinimumSize = new(Bar, 0);
        foreach (var (name, color) in ((string, Color)[])
            [
                ("scroll", new(Style.Bronze, 0.15f)), ("scroll_focus", new(Style.Bronze, 0.15f)), ("grabber", new(Style.Bronze, 0.6f)),
                ("grabber_highlight", Style.Accent), ("grabber_pressed", Style.BronzeDark),
            ])
        {
            var box = Style.Box(color, color, Bar / 2, 0);
            (box.ContentMarginLeft, box.ContentMarginRight) = (Bar / 2f, Bar / 2f);
            bar.AddThemeStyleboxOverride(name, box);
        }
        var room = _room = Style.Quiet(new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        room.AddThemeConstantOverride("margin_left", beside);
        room.AddThemeConstantOverride("margin_right", beside - Bar);
        _inside = inside;
        inside.MinimumSizeChanged += () => LeaveAtEnd(0);
        room.AddChild(inside);
        scroll.AddChild(room);
        AddChild(scroll);
    }

    /// <summary>Moves the list until this part, which just opened, stands at its top.</summary>
    public async void MoveTo(Control part)
    {
        // The list gets its new length after the next layout.
        for (var frame = 0; frame < 2; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        if (IsInstanceValid(this) && IsInstanceValid(part) && IsInsideTree())
        {
            _scroll.ScrollVertical += Mathf.RoundToInt((part.GlobalPosition.Y - _scroll.GlobalPosition.Y) / GetGlobalTransform().Scale.Y);
        }
    }

    /// <summary>Moves the list down until this part is in sight, for example after a new row above it.</summary>
    /// <param name="part">The part, with a little room below it.</param>
    /// <param name="stops">The list stops where one of them begins, so nothing at its top is cut.</param>
    public async void Follow(Control part, IEnumerable<Control> stops)
    {
        for (var frame = 0; frame < 2; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        if (IsInstanceValid(this) && IsInstanceValid(part) && IsInsideTree())
        {
            // The places on the list, whatever it shows now.
            float TopOf(Control control) => ((control.GlobalPosition.Y - _scroll.GlobalPosition.Y) / GetGlobalTransform().Scale.Y) + _scroll.ScrollVertical;
            var least = TopOf(part) + part.Size.Y + BelowEnd - _scroll.Size.Y;
            if (least > _scroll.ScrollVertical)
            {
                var stop = Mathf.CeilToInt(stops.Select(TopOf).Where(top => top >= least).DefaultIfEmpty(least).Min());
                LeaveAtEnd(Mathf.Max(0, stop + Mathf.CeilToInt(_scroll.Size.Y - _inside.GetCombinedMinimumSize().Y)));
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (IsInstanceValid(this))
                {
                    _scroll.ScrollVertical = stop;
                }
            }
        }
    }

    // Empty room at the end, so that the last stop of the list can stand at its top. It goes away with the next change.
    private void LeaveAtEnd(int high) => _room.AddThemeConstantOverride("margin_bottom", high);

    // A list can have nothing that takes the keyboard, and its end must be possible to read without a mouse.
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        var way = @event.IsActionPressed("ui_page_down", true) ? 1 : @event.IsActionPressed("ui_page_up", true) ? -1 : 0;
        if (way != 0 && IsVisibleInTree())
        {
            _scroll.ScrollVertical += (int)(way * _scroll.Size.Y * 0.8f);
            GetViewport().SetInputAsHandled();
        }
    }
}
