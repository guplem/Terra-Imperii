using Godot;
using Terra.Game.Audio;
using Terra.Game.Shell;
using Terra.Play.Words;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Interface;

/// <summary>
/// The right side of the screen. First one line for each thing that needs the player, then one small plate with the signs
/// of the news. Each notice keeps its own plate. A plate that is no longer true fades, and the ones below it slide up.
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
    private readonly NewsPlate _news;
    private List<NoticePlate> _plates = [];
    private HashSet<string> _dangers = [];
    private string[] _hidden = [];
    private string[] _untold = [];
    private bool _hasAll;

    public NoticeStack()
        : this(null!, _ => { }, _ => null)
    {
    }

    /// <param name="texts">The words of the player.</param>
    /// <param name="press">Goes to the place of a notice.</param>
    /// <param name="pictureOf">The flag or the face of a notice, or null for the sign of its weight.</param>
    public NoticeStack(Texts texts, Action<Notice> press, Func<Notice, Control?> pictureOf)
    {
        (_texts, _press, _pictureOf) = (texts, press, pictureOf);
        _fade = new(this);
        _news = new NewsPlate(texts, pictureOf);
        Style.Quiet(this);
        Visible = false;
        AddChild(TipLayer.For(_more, () => new(_more.Text, string.Join('\n', _hidden))));
        AddChild(TipLayer.For(_rest, () => new(_rest.Text, string.Join('\n', _untold))));
        _more.MouseDefaultCursorShape = CursorShape.PointingHand;
        _more.GuiInput += input =>
        {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            {
                _hasAll = !_hasAll;
                _more.AcceptEvent();
            }
        };
        AddChild(_news);
    }

    public bool IsOpen
    {
        get => _fade.IsOpen;
        set => _fade.IsOpen = value;
    }

    /// <summary>Shows what needs the player, then the signs of the news. A click on the signs opens the list of the news.</summary>
    /// <param name="board">All notices.</param>
    /// <param name="most">So many problems have a line. A click on the words for the rest shows them all.</param>
    /// <param name="room">The width beside an open page, and the height over the corner of "Build".</param>
    public void Show(NoticeBoard board, int most, Vector2 room)
    {
        var width = Mathf.Min(Wide, room.X);
        var hasMore = board.Needs.Count > most;
        _hasAll &= hasMore;
        most = _hasAll ? int.MaxValue : most;
        List<NoticePlate> now = [];
        var y = 0f;
        void Put(Notice notice, bool isLine)
        {
            var plate = _plates.Find(old => old.IsFor(notice) && !now.Contains(old));
            if (plate is null)
            {
                plate = new NoticePlate(_press, _pictureOf(notice) ?? (isLine ? null : NewsPlate.Picture(NoticeBoard.GroupOf(notice))), notice.Severity, isLine) { Position = new(0, y) };
                AddChild(plate);
            }
            plate.Show(notice, width);
            plate.ResetSize();
            now.Add(plate);
            plate.Place = y;
            y += plate.Size.Y + Gap;
        }
        foreach (var notice in board.Needs.Take(most))
        {
            Put(notice, true);
        }
        _hidden = [.. board.Needs.Skip(most).Select(notice => notice.Text)];
        _more.Text = _hasAll ? _texts["notice.fewer"] : hasMore ? _texts["notice.more", _hidden.Length] : "";
        _more.GoTo(new(width - _more.Size.X, y));
        y += hasMore ? _more.Size.Y + Gap : 0;
        _news.Show(board.News);
        _news.Place = new(width - _news.Size.X, y);
        y += board.News.Count > 0 ? _news.Size.Y + Gap : 0;
        var told = 0;
        foreach (var notice in _news.HasList ? board.Told : [])
        {
            // The first one always has room. The rest never comes over the corner.
            if (told > 0 && y > room.Y)
            {
                break;
            }
            Put(notice, false);
            told++;
        }
        _untold = _news.HasList ? [.. board.Told.Skip(told).Select(notice => notice.Text)] : [];
        _rest.Text = _untold.Length > 0 ? _texts["notice.more", _untold.Length] : "";
        _rest.GoTo(new(width - _rest.Size.X, y));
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
        Warn(board.Needs.Where(notice => notice.Severity == Severity.Danger).Select(notice => notice.Key).ToHashSet());
        Size = new(width, y);
    }

    public override void _Process(double delta)
    {
        foreach (var plate in _plates)
        {
            plate.Position = new(0, Mathf.Lerp(plate.Position.Y, plate.Place, 1 - Mathf.Exp(-Swiftness * (float)delta)));
        }
        _news.Position = _news.IsNew ? _news.Place : new(_news.Place.X, Mathf.Lerp(_news.Position.Y, _news.Place.Y, 1 - Mathf.Exp(-Swiftness * (float)delta)));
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
/// One notice. What needs the player is one line: a picture, a few words, and an arrow, because a click goes there. The
/// whole sentence is in its tip. A danger is a red plate with a triangle, and it says all.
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
    private readonly bool _isLine;
    private readonly float _around;
    private readonly Glyph? _sign;
    private readonly Glyph _arrow = new(Sign.Right, ArrowSize, Style.SoftInk) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
    private readonly Label _text;
    private Notice? _notice;
    private Tween? _fade;

    public NoticePlate()
        : this(_ => { }, null, Severity.Info, true)
    {
    }

    /// <param name="press">Goes to its place.</param>
    /// <param name="picture">A flag or a face. It takes the place of the sign when nothing is wrong.</param>
    /// <param name="severity">A warning and a danger always have their sign.</param>
    /// <param name="isLine">It has only a few words. The list of the news shows whole sentences.</param>
    public NoticePlate(Action<Notice> press, Control? picture, Severity severity, bool isLine)
    {
        (_press, _isLine) = (press, isLine);
        _text = Style.Paragraph("", 0, Style.Body);
        (_text.SizeFlagsHorizontal, _text.SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        _sign = picture is null || severity != Severity.Info ? new Glyph(Sign.News, SignSize) { SizeFlagsVertical = SizeFlags.ShrinkCenter } : null;
        Control[] parts = [.. ((Control?[])[_sign, picture]).OfType<Control>(), _text, _arrow];
        AddChild(Style.Row((int)Gap, parts));
        _around = (2 * Side) + (Gap * (parts.Length - 1)) + ArrowSize + (_sign is null ? 0 : SignSize) + (picture?.CustomMinimumSize.X ?? 0);

        // A plate that says all has no tip.
        MouseEntered += () => TipLayer.Show(_text.Text == _notice?.Text ? null : () => new(_text.Text, _notice?.Text ?? ""), this);
        MouseExited += () => TipLayer.Show(null, this);
    }

    /// <summary>Where it goes in the stack.</summary>
    public float Place { get; set; }

    /// <summary>It speaks of the same thing, maybe with another number.</summary>
    public bool IsFor(Notice notice) =>
        _notice is not null && (_notice.Key, _notice.Target, _notice.Severity) == (notice.Key, notice.Target, notice.Severity);

    public void Show(Notice notice, float width)
    {
        _text.CustomMinimumSize = new(width - _around, 0);
        if (notice == _notice)
        {
            return;
        }
        var isNew = _notice is null;
        _notice = notice;
        var isDanger = notice.Severity == Severity.Danger;
        _text.Text = _isLine && !isDanger && notice.Line.Length > 0 ? notice.Line : notice.Text;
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
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && _notice is not null)
        {
            _press(_notice);
        }
        if (@event is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }
}
