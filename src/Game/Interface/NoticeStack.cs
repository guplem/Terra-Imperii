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
    private const float Wide = 300;
    private const float Gap = 6;
    private const float Swiftness = 14;

    private readonly Action<Notice> _press;
    private readonly Action<Notice> _remove;
    private readonly Action<Notice> _pin;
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

    // Where the last event of the mouse was. A robot moves no real pointer, so the engine cannot say it.
    private Vector2 _pointer = new(-1, -1);

    public NoticeStack()
        : this(null!, _ => { }, _ => null, _ => { }, _ => { })
    {
    }

    /// <param name="texts">The words of the player.</param>
    /// <param name="press">Selects the thing of a notice.</param>
    /// <param name="pictureOf">The flag or the face of a notice, or null for the sign of its weight.</param>
    /// <param name="remove">The ✕ of a row.</param>
    /// <param name="pin">The pin of a row.</param>
    public NoticeStack(Texts texts, Action<Notice> press, Func<Notice, Control?> pictureOf, Action<Notice> remove, Action<Notice> pin)
    {
        (_texts, _press, _pictureOf, _remove, _pin) = (texts, press, pictureOf, remove, pin);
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
    private bool IsUnderMouse => IsOpen && _plates.Count > 0 && GetGlobalRect().HasPoint(_pointer);

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse mouse)
        {
            _pointer = mouse.Position;
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseExit)
        {
            _pointer = new(-1, -1);
        }
    }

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
            plate = new NoticePlate(_texts, notice, _pictureOf(notice), _press, _remove, _pin) { Position = new(0, y) };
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
            plate.IsNear = plate.GetGlobalRect().HasPoint(_pointer);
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
