using Godot;
using Terra.Play.Words;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Interface;

/// <summary>
/// One notice in one line: a picture, a few words, and an arrow, because a click goes there. The whole sentence is in its tip.
/// A danger is a red plate with a triangle.
/// </summary>
internal sealed partial class NoticePlate : PanelContainer
{
    private const float ComeSeconds = 0.35f;
    private const float LeaveSeconds = 0.2f;
    private const float SignSize = 20;
    private const float ArrowSize = 13;
    private const float StarSize = 15;
    private const float Side = 9;
    private const float Gap = 8;
    private readonly Texts _texts;
    private readonly Action<Notice> _press;
    private readonly NoticeMark _remove;
    private readonly NoticeMark? _pin;
    private readonly float _around;
    private readonly Glyph? _sign;
    private readonly Glyph _arrow = new(Sign.Right, ArrowSize, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    // Beside the words, and not in place of the face: it says that this matters to you.
    private readonly Glyph _star = new(Sign.Remember, StarSize, Style.Gold) { Visible = false, SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _text;
    private Tween? _fade;

    public NoticePlate()
        : this(null!, new("", 0), null, _ => { }, _ => { }, _ => { })
    {
    }

    /// <param name="texts">The words of the player.</param>
    /// <param name="first">What it says at the start.</param>
    /// <param name="picture">A flag or a face. It takes the place of the sign when nothing is wrong.</param>
    /// <param name="press">Selects its thing.</param>
    /// <param name="remove">Takes the row away.</param>
    /// <param name="pin">Keeps the row, or lets it go again.</param>
    public NoticePlate(Texts texts, Notice first, Control? picture, Action<Notice> press, Action<Notice> remove, Action<Notice> pin)
    {
        (_texts, _press) = (texts, press);
        var severity = first.Severity;
        _remove = new(Sign.Close, () => Act(remove), () => new(_texts[Notice?.Key == "notice.MessengerWaits" ? "notice.remove.messenger" : "notice.remove"]));
        _pin = first.CanPin ? new(Sign.Pin, () => Act(pin), () => new(_texts[Notice?.IsPinned == true ? "notice.unpin" : "notice.pin"])) : null;
        _text = Style.Paragraph("", 0, Style.Body);
        (_text.SizeFlagsHorizontal, _text.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        _sign = picture is null || severity != Severity.Info ? new Glyph(Sign.News, SignSize) { SizeFlagsVertical = SizeFlags.ShrinkCenter } : null;
        Control[] parts = [.. ((Control?[])[_sign, picture]).OfType<Control>(), _star, _text, _arrow];
        // A row with no pin keeps its room, so the arrows of all rows stand in one line.
        Control[] marks = [(Control?)_pin ?? Style.Quiet(new Control { CustomMinimumSize = new(NoticeMark.Wide, 0) }), _remove];
        AddChild(Style.Row(0, Style.Row((int)Gap, parts), Style.Row(0, marks)));
        _around = (2 * Side) + (Gap * (parts.Length - 2)) + ArrowSize + (marks.Length * NoticeMark.Wide) + (_sign is null ? 0 : SignSize) + (picture?.CustomMinimumSize.X ?? 0);

        // A plate that says all has no tip.
        MouseEntered += () => TipLayer.Show(_text.Text == Notice?.Text ? null : () => new(_text.Text, Notice?.Text ?? ""), this);
        MouseExited += () => TipLayer.Show(null, this);
    }

    /// <summary>Where it goes in the stack.</summary>
    public float Place { get; set; }

    /// <summary>What it says now.</summary>
    public Notice? Notice { get; private set; }

    /// <summary>It is no longer true, but it keeps its place while the mouse is on the list.</summary>
    public bool IsOver
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }
            field = value;
            _fade?.Kill();
            Modulate = value ? new Color(1, 1, 1, 0.45f) : Colors.White;
            MouseDefaultCursorShape = CanPress ? CursorShape.PointingHand : CursorShape.Arrow;

            // It goes nowhere any more.
            _arrow.Modulate = value ? Colors.Transparent : Colors.White;

            // What is over has nothing to remove, so a second click at the same place does nothing.
            _remove.IsOff = value;
            if (_pin is not null)
            {
                _pin.IsOff = value;
            }
        }
    }

    /// <summary>The pointer is on the row.</summary>
    public bool IsNear { get; set; }

    /// <summary>The place of its ✕. The robot clicks it.</summary>
    public Vector2 RemoveAt => _remove.GetGlobalRect().GetCenter();

    /// <summary>The place of its pin, or null for a row with none.</summary>
    public Vector2? PinAt => _pin?.GetGlobalRect().GetCenter();

    private bool CanPress => !IsOver && Notice?.HasPlace == true;

    /// <summary>It speaks of the same thing, maybe with another number.</summary>
    public bool IsFor(Notice notice) =>
        Notice is not null && (Notice.Id, Notice.Target, Notice.City, Notice.Severity) == (notice.Id, notice.Target, notice.City, notice.Severity);

    /// <summary>The same row with the same flag. Only the person can be another one, such as the hungriest.</summary>
    public bool IsStill(Notice notice) => Notice is not null && (Notice.Id, Notice.City, Notice.Severity) == (notice.Id, notice.City, notice.Severity);

    public void Show(Notice notice, float width)
    {
        _star.Visible = notice.IsFavorite;
        _text.CustomMinimumSize = new(width - _around - (notice.IsFavorite ? StarSize + Gap : 0), 0);
        if (notice == Notice)
        {
            return;
        }
        var isNew = Notice is null;
        Notice = notice;
        var isDanger = notice.Severity == Severity.Danger;
        var ink = isDanger ? Style.Marble : Style.TerracottaDark;
        _remove.Show(ink, false);
        _pin?.Show(isDanger ? Style.Marble : notice.IsPinned ? Style.TerracottaDark : Style.SoftInk, notice.IsPinned);
        _star.Color = isDanger ? Style.Marble : Style.Gold;
        _text.Text = notice.Line.Length > 0 ? notice.Line : notice.Text;

        // The arrow is a promise. With nothing true to show, the row has none.
        _arrow.Visible = notice.HasPlace;
        MouseDefaultCursorShape = CanPress ? CursorShape.PointingHand : CursorShape.Arrow;
        AccessibilityName = notice.Text;
        if (!isNew)
        {
            return;
        }
        var (fill, border) = isDanger ? (new Color("9e3320"), new Color("5f1a0f")) : (new Color(Style.Marble, 0.97f), new Color(Style.BronzeDark, 0.55f));
        var box = Style.Box(fill, border);
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(Style.Shadow, 0.25f), 6, new(0, 2));
        box.SetContentMarginAll(5);
        box.ContentMarginLeft = box.ContentMarginRight = Side;
        AddThemeStyleboxOverride("panel", box);
        _text.AddThemeColorOverride("font_color", isDanger ? Style.Marble : Style.Ink);
        _arrow.Color = isDanger ? Style.Marble : Style.SoftInk;
        if (_sign is not null)
        {
            (_sign.Sign, _sign.Color) = notice.Severity switch
            {
                Severity.Danger => (Sign.Danger, new Color("ffd9a0")),
                Severity.Warning => (Sign.Warning, Style.Care),
                _ => (Sign.News, Style.Accent),
            };
        }
        Modulate = Colors.Transparent;
        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate", Colors.White, ComeSeconds);
    }

    /// <summary>It is no longer true.</summary>
    public void Leave()
    {
        Name = $"Leaving{GetInstanceId()}";
        MouseBehaviorRecursive = MouseBehaviorRecursiveEnum.Disabled;
        _fade?.Kill();
        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate", new Color(1, 1, 1, 0), LeaveSeconds);
        _fade.TweenCallback(Callable.From(QueueFree));
    }

    private void Act(Action<Notice> act)
    {
        if (Notice is not null && !IsOver)
        {
            act(Notice);
        }
    }

    // The pin comes with the pointer. It stays in sight when it is set, and its room is always there, so no word moves.
    public override void _Process(double delta)
    {
        _remove.Strength = _remove.IsNear ? 1 : IsNear ? 0.75f : 0.4f;
        if (_pin is not null)
        {
            _pin.Strength = Notice?.IsPinned == true || _pin.IsNear ? 1 : IsNear ? 0.75f : 0;
        }
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && CanPress && Notice is not null)
        {
            _press(Notice);
        }
        if (@event is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }
}
