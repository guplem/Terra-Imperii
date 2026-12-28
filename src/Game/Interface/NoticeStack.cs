using Godot;
using Terra.Game.Audio;
using Terra.Game.Shell;
using Terra.Play.Words;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Interface;

/// <summary>
/// The right side of the screen: one row for each notice. Each notice keeps its own plate. A plate that is no longer true
/// fades, and the ones below it slide up. Below the mouse, all rows stand still.
/// </summary>
internal sealed partial class NoticeStack : Control
{
    private const float Wide = 270;
    private const float Gap = 6;
    private const float Swiftness = 14;

    private readonly Action<Notice> _press;
    private readonly Func<Notice, Control?> _pictureOf;
    private readonly Fade _fade;
    private readonly Texts _texts;
    private readonly WordStrip _more = new(Style.Mark);
    private readonly WordStrip _rest = new(Style.Mark);
    private List<NoticePlate> _plates = [];
    private HashSet<string> _dangers = [];
    private string[] _hidden = [];
    private string[] _untold = [];
    private bool _hasAll;
    private bool _isAsked;

    public NoticeStack()
        : this(null!, _ => { }, _ => null)
    {
    }

    /// <param name="texts">The words of the player.</param>
    /// <param name="press">Selects the thing of a notice.</param>
    /// <param name="pictureOf">The flag or the face of a notice, or null for the sign of its weight.</param>
    public NoticeStack(Texts texts, Action<Notice> press, Func<Notice, Control?> pictureOf)
    {
        (_texts, _press, _pictureOf) = (texts, press, pictureOf);
        _fade = new(this);
        Style.Quiet(this);
        Visible = false;
        _more.Name = "NoticeMore";
        AddChild(TipLayer.For(_more, () => new(_more.Text, string.Join('\n', _hidden))));
        AddChild(TipLayer.For(_rest, () => new(_rest.Text, string.Join('\n', _untold))));
        _more.MouseDefaultCursorShape = CursorShape.PointingHand;
        _more.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                (_hasAll, _isAsked) = (!_hasAll, true);
                _more.AcceptEvent();
            }
        };
    }

    public bool IsOpen
    {
        get => _fade.IsOpen;
        set => _fade.IsOpen = value;
    }

    // The player wants to click on a row, so no other row may come below the mouse.
    private bool IsUnderMouse => IsOpen && _plates.Count > 0 && GetGlobalRect().HasPoint(GetGlobalMousePosition());

    /// <summary>The rows of this kind, such as <c>NoHome</c>. The robot clicks them.</summary>
    /// <param name="key">The end of the key of the notice.</param>
    public IReadOnlyList<NoticePlate> PlatesOf(string key) => _plates.FindAll(plate => plate.Notice?.Key == $"notice.{key}");

    /// <summary>Shows the rows.</summary>
    /// <param name="all">All notices in their order.</param>
    /// <param name="room">The width beside an open page, and the height over the corner of "Build".</param>
    public void Show(IReadOnlyList<Notice> all, Vector2 room)
    {
        var width = Mathf.Min(Wide, room.X);
        if (IsUnderMouse && !_isAsked)
        {
            Hold(all, width);
        }
        else
        {
            Set(all, width, room.Y);
        }
        Warn(NoticeList.Dangers(all));
    }

    // The rows keep their places. One that is no longer true is pale, and a click on it does nothing. Only a new danger comes
    // at once, below the others.
    private void Hold(IReadOnlyList<Notice> all, float width)
    {
        foreach (var plate in _plates)
        {
            // The worst person can be another one now. The row still says the truth, and a click finds that person.
            var now = all.FirstOrDefault(plate.IsStill);
            plate.IsOver = now is null;
            if (now is not null)
            {
                plate.Show(now, width);
            }
        }
        var y = Size.Y;
        foreach (var notice in all.Where(notice => notice.Severity == Severity.Danger && !_plates.Exists(plate => plate.IsStill(notice))))
        {
            var plate = Put(notice, width, y);
            _plates.Add(plate);
            plate.Name = $"Notice{_plates.Count - 1}";
            y += plate.Size.Y + Gap;
        }
        Size = new(width, y);
    }

    private void Set(IReadOnlyList<Notice> all, float width, float high)
    {
        _isAsked = false;
        var first = NoticeList.Shown(all);
        var hasMore = first.Count < all.Count;
        _hasAll &= hasMore;
        List<NoticePlate> now = [];
        var y = 0f;
        List<string> untold = [];
        foreach (var notice in _hasAll ? all : first)
        {
            // What the short list shows always has room. The rest never comes over the corner.
            if (y > high && !first.Contains(notice))
            {
                untold.Add(notice.Text);
                continue;
            }
            var plate = Put(notice, width, y, now);
            now.Add(plate);
            y += plate.Size.Y + Gap;
        }
        _untold = [.. untold];
        _rest.Text = _untold.Length > 0 ? _texts["notice.more", _untold.Length] : "";
        _rest.GoTo(new(width - _rest.Size.X, y));
        y += _untold.Length > 0 ? _rest.Size.Y + Gap : 0;
        _hidden = _hasAll ? [] : [.. all.Except(first).Select(notice => notice.Text)];
        _more.Text = _hasAll ? _texts["notice.fewer"] : hasMore ? _texts["notice.more", _hidden.Length] : "";
        _more.GoTo(new(width - _more.Size.X, y));
        y += hasMore ? _more.Size.Y + Gap : 0;
        if (!now.SequenceEqual(_plates))
        {
            foreach (var old in _plates.Except(now))
            {
                old.Leave();
            }
            // The robots ask for a plate by its place. Two parts can never have the same name, also not for a moment.
            now.ForEach(plate => plate.Name = $"Moving{plate.GetInstanceId()}");
            for (var i = 0; i < now.Count; i++)
            {
                now[i].Name = $"Notice{i}";
            }
            _plates = now;
        }
        Size = new(width, y);
    }

    private NoticePlate Put(Notice notice, float width, float y, List<NoticePlate>? taken = null)
    {
        var plate = _plates.Find(old => old.IsFor(notice) && taken?.Contains(old) != true);
        if (plate is null)
        {
            plate = new NoticePlate(_press, _pictureOf(notice), notice.Severity) { Position = new(0, y) };
            AddChild(plate);
        }
        plate.IsOver = false;
        plate.Show(notice, width);
        plate.ResetSize();
        plate.Place = y;
        return plate;
    }

    public override void _Process(double delta)
    {
        foreach (var plate in _plates)
        {
            plate.Position = new(0, Mathf.Lerp(plate.Position.Y, plate.Place, 1 - Mathf.Exp(-Swiftness * (float)delta)));
        }
    }

    // One horn for each new danger, and not again while it goes on.
    private void Warn(HashSet<string> dangers)
    {
        if (!dangers.IsSubsetOf(_dangers))
        {
            Sounds.Play(CityLook.Warning);
        }
        _dangers = dangers;
    }
}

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
    private const float Side = 9;
    private const float Gap = 8;
    private readonly Action<Notice> _press;
    private readonly float _around;
    private readonly Glyph? _sign;
    private readonly Glyph _arrow = new(Sign.Right, ArrowSize, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _text;
    private Tween? _fade;

    public NoticePlate()
        : this(_ => { }, null, Severity.Info)
    {
    }

    /// <param name="press">Selects its thing.</param>
    /// <param name="picture">A flag or a face. It takes the place of the sign when nothing is wrong.</param>
    /// <param name="severity">A warning and a danger always have their sign.</param>
    public NoticePlate(Action<Notice> press, Control? picture, Severity severity)
    {
        _press = press;
        _text = Style.Paragraph("", 0, Style.Body);
        (_text.SizeFlagsHorizontal, _text.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        _sign = picture is null || severity != Severity.Info ? new Glyph(Sign.News, SignSize) { SizeFlagsVertical = SizeFlags.ShrinkCenter } : null;
        Control[] parts = [.. ((Control?[])[_sign, picture]).OfType<Control>(), _text, _arrow];
        AddChild(Style.Row((int)Gap, parts));
        _around = (2 * Side) + (Gap * (parts.Length - 1)) + ArrowSize + (_sign is null ? 0 : SignSize) + (picture?.CustomMinimumSize.X ?? 0);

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
        }
    }

    private bool CanPress => !IsOver && Notice?.HasPlace == true;

    /// <summary>It speaks of the same thing, maybe with another number.</summary>
    public bool IsFor(Notice notice) =>
        Notice is not null && (Notice.Id, Notice.Target, Notice.City, Notice.Severity) == (notice.Id, notice.Target, notice.City, notice.Severity);

    /// <summary>The same row with the same flag. Only the person can be another one, such as the hungriest.</summary>
    public bool IsStill(Notice notice) => Notice is not null && (Notice.Id, Notice.City, Notice.Severity) == (notice.Id, notice.City, notice.Severity);

    public void Show(Notice notice, float width)
    {
        _text.CustomMinimumSize = new(width - _around, 0);
        if (notice == Notice)
        {
            return;
        }
        var isNew = Notice is null;
        Notice = notice;
        var isDanger = notice.Severity == Severity.Danger;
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
