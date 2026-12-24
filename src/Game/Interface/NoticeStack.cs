using Godot;
using Terra.Game.Audio;
using Terra.Game.Shell;
using Terra.Play.Words;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Interface;

/// <summary>
/// The calm warnings on the right. Each notice keeps its own plate. A plate that is no longer true fades, and the ones
/// below it slide up.
/// </summary>
internal sealed partial class NoticeStack : Control
{
    private const float Wide = 308;
    private const float Gap = 6;
    private const float Swiftness = 14;

    private readonly Action<Notice> _press;
    private readonly Fade _fade;
    private readonly WordStrip _more = new(13);
    private List<NoticePlate> _plates = [];
    private HashSet<string> _dangers = [];
    private string[] _hidden = [];

    public NoticeStack()
        : this(null!, _ => { })
    {
    }

    public NoticeStack(Texts texts, Action<Notice> press)
    {
        _press = press;
        _fade = new(this);
        Style.Quiet(this);
        Visible = false;
        AddChild(TipLayer.For(_more, () => new(texts["notice.more", _hidden.Length], string.Join('\n', _hidden))));
    }

    public bool IsOpen
    {
        get => _fade.IsOpen;
        set => _fade.IsOpen = value;
    }

    /// <summary>Shows the first notices, and says how many more there are.</summary>
    /// <param name="all">All notices, with the most important one first.</param>
    /// <param name="most">So many have a plate.</param>
    /// <param name="room">The width beside an open page. With less than usual, the words get more lines.</param>
    /// <param name="more">The words for the rest.</param>
    public void Show(IReadOnlyList<Notice> all, int most, float room, Func<int, string> more)
    {
        var width = Mathf.Min(Wide, room);
        List<NoticePlate> now = [];
        var y = 0f;
        foreach (var notice in all.Take(most))
        {
            var plate = _plates.Find(old => old.IsFor(notice) && !now.Contains(old));
            if (plate is null)
            {
                plate = new NoticePlate(_press) { Position = new(0, y) };
                AddChild(plate);
            }
            plate.Show(notice, width);
            plate.ResetSize();
            now.Add(plate);
            plate.Place = y;
            y += plate.Size.Y + Gap;
            Size = new(plate.Size.X, y);
        }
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
        _hidden = [.. all.Skip(most).Select(notice => notice.Text)];
        _more.Text = _hidden.Length > 0 ? more(_hidden.Length) : "";
        _more.GoTo(new(Size.X - _more.Size.X, y));
        Warn(all.Where(notice => notice.Severity == Severity.Danger).Select(notice => notice.Key).ToHashSet());

        // The width stays also with no notice, because the last one still fades there.
        Size = new(Size.X, y + (_hidden.Length > 0 ? _more.Size.Y + Gap : 0));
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
/// One notice. A remark is quiet marble, a warning has an amber sign, and a danger is a red plate with a triangle. A
/// click goes to the place.
/// </summary>
internal sealed partial class NoticePlate : PanelContainer
{
    private const float ComeSeconds = 0.35f;
    private const float LeaveSeconds = 0.2f;
    private const float AroundText = 46;
    private readonly Action<Notice> _press;
    private readonly Glyph _sign = new(Sign.News, 18);
    private readonly Label _text;
    private Notice? _notice;
    private Tween? _fade;

    public NoticePlate()
        : this(_ => { })
    {
    }

    public NoticePlate(Action<Notice> press)
    {
        _press = press;
        _text = Style.Paragraph("", 0, Style.Body);
        MouseDefaultCursorShape = CursorShape.PointingHand;
        AddChild(Style.Row(8, _sign, _text));
    }

    /// <summary>Where it goes in the stack.</summary>
    public float Place { get; set; }

    /// <summary>It speaks of the same thing, maybe with another number.</summary>
    public bool IsFor(Notice notice) =>
        _notice is not null && (_notice.Key, _notice.Target, _notice.Severity) == (notice.Key, notice.Target, notice.Severity);

    public void Show(Notice notice, float width)
    {
        _text.CustomMinimumSize = new(width - AroundText, 0);
        if (notice == _notice)
        {
            return;
        }
        var isNew = _notice is null;
        _notice = notice;
        _text.Text = notice.Text;
        if (!isNew)
        {
            return;
        }
        var isDanger = notice.Severity == Severity.Danger;
        var (fill, border) = isDanger ? (new Color("9e3320"), new Color("5f1a0f"))
            : (new Color(Style.Marble, notice.Severity == Severity.Warning ? 0.97f : 0.9f), new Color(Style.BronzeDark, 0.55f));
        var box = Style.Box(fill, border);
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(Style.Shadow, 0.25f), 6, new(0, 2));
        box.SetContentMarginAll(6);
        box.ContentMarginLeft = box.ContentMarginRight = 10;
        AddThemeStyleboxOverride("panel", box);
        _text.AddThemeColorOverride("font_color", isDanger ? Style.Marble : Style.Ink);
        (_sign.Sign, _sign.Color) = notice.Severity switch
        {
            Severity.Danger => (Sign.Danger, new Color("ffd9a0")),
            Severity.Warning => (Sign.Warning, Style.Care),
            _ => (Sign.News, Style.Accent),
        };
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
