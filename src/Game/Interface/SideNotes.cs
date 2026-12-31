using Godot;
using Terra.Game.Audio;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Game.People;
using Terra.Play.Build;
using Terra.Play.Diplomacy;
using Terra.Play.Panels;
using Terra.Play.Stories;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Notices;
using Notice = Terra.Play.Words.Notice;

namespace Terra.Game.Interface;

/// <summary>The first hints, the next goal and then the wishes on the left, and the notices on the right.</summary>
internal sealed partial class SideNotes : Control
{
    private const float HintWidth = 270;
    private const float Side = 14;
    private const float Around = 10;
    private float _pageEnd;
    private const float LeastTop = 62;
    private const float FlagSize = 24;
    private const float PictureSize = 28;
    private const float FaceSize = 30;
    private const float SignSize = 20;

    // The corner of "Build" and some air.
    private const float CornerHigh = 130;

    private const int PauseLessons = 3;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly MarblePlate _hint = new(12);
    private readonly WishPlate _wishes;
    private readonly SlotButton _open;
    private readonly Fade _openFade;
    private readonly NoticeStack _notices;
    private readonly WordStrip _said = new(17, true);
    private string? _shownHint;
    private string _shownPause = "";
    private bool _hasPauseLesson;
    private bool _isPauseLesson;
    private readonly GoalList _goals = new();
    private Label? _words;
    private SeasonBar? _progress;
    private Tween? _fade;

    public SideNotes(PlayState play, IconStudio studio)
    {
        _play = play;
        _notices = new(play.Texts, play.Help, PictureOf, notice => play.NoticeRows.Dismiss(notice), notice => play.NoticeRows.TogglePin(notice));
        _studio = studio;
        _wishes = new(play, studio);
        _open = new(30, "", () => play.HasGoals = true, sign: Sign.Wish)
        {
            Name = "WishOpen",
            IsAlone = true,
            Visible = false,
            Tip = () => new(Texts["wish.open"], Texts["wish.open.help"]),
        };
        _openFade = new(_open);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_hint);
        AddChild(_wishes);
        AddChild(_open);
        AddChild(_notices);
        _hint.Visible = false;
        AddChild(_said);
        play.Said += Say;
    }

    public SideNotes()
        : this(null!, null!)
    {
    }

    private Texts Texts => _play.Texts;

    // With large letters, the bar has two rows.
    private static float Top => Mathf.Max(LeastTop, TopBar.End + 8);

    // A led body stands still in a pause, so the words must not promise orders.
    private string PauseText => Texts[_play.Mode == Mode.Leading ? "paused.leading" : _play.PausedWords];

    // The gold button says that the time stands still. The words are only a lesson for the first pauses of a player.
    private bool TellsPause => _play.Mode == Mode.Leading || _play.PausedWords != "paused" || _isPauseLesson;

    private bool IsPauseText => _said.Text.Length > 0 && _said.Text == _shownPause;

    /// <param name="pageEnd">The right end of an open page, or 0.</param>
    /// <param name="played">The seconds of play since the last look.</param>
    public void Refresh(float pageEnd, double played)
    {
        _pageEnd = pageEnd;
        ShowHint();
        ShowNotices(pageEnd, played);
        _notices.IsOpen = _play.Mode != Mode.Leading;
        _hint.Position = _wishes.Position = _open.Position = new(Side, Top);
        // The pages of the neighbor and of the city take the left side.
        var hasRoom = _play.Mode != Mode.Leading && !_play.IsPageOpen;
        _hint.IsOpen = hasRoom && _shownHint?.Length > 0;
        var isWishTime = _play.Hints.Key is null && _goals.Current < 0 && !Goals.IsLateAutumn(_play.World);
        _wishes.Refresh(isWishTime && _play.HasGoals, hasRoom);

        // A closed plate leaves a small button, so the choice is not for ever. With no goal and no wish, a click would show nothing.
        _openFade.IsOpen = hasRoom && _play.Hints.Key is null && !_play.HasGoals && (_goals.Current >= 0 || (isWishTime && _wishes.HasNews()));
        if (!_play.Clock.IsPaused)
        {
            _hasPauseLesson = _isPauseLesson = false;
        }
        else if (!_hasPauseLesson && !_play.IsMenuOpen && _play.Mode != Mode.Leading && _play.PausedWords == "paused")
        {
            // A menu and a led body stop the time too, but the player reads these words only here.
            (_hasPauseLesson, _isPauseLesson) = (true, Lesson.Take("pauses", PauseLessons));
        }
        if (_play.Problem is { } problem)
        {
            _fade?.Kill();
            (_said.Text, _said.Modulate) = (problem, Colors.White);
        }
        else if (_play.Clock.IsPaused && !_play.IsMenuOpen && TellsPause && (_said.Text.Length == 0 || (IsPauseText && _said.Text != PauseText)))
        {
            _fade?.Kill();
            _said.Modulate = Colors.White;
            _said.Text = _shownPause = PauseText;
        }
        else if ((!_play.Clock.IsPaused || _play.IsMenuOpen || !TellsPause) && IsPauseText)
        {
            _said.Text = "";
            if (!_play.Clock.IsPaused)
            {
                _play.PausedWords = "paused";
            }
        }
        PlaceWords();
    }

    /// <summary>Shows some words in the middle for a moment.</summary>
    public void Say(string text)
    {
        _fade?.Kill();
        _said.Text = text;
        _said.Modulate = Colors.White;
        _fade = CreateTween();
        _fade.TweenInterval(2.2);
        _fade.TweenProperty(_said, "modulate:a", 0f, 0.6f);
        _fade.TweenCallback(Callable.From(() => _said.Text = ""));

        // The next refresh can be some pictures away, and the words must not stand at the place of the last ones until then.
        PlaceWords();
    }

    // The hints come first. After them, the same plate shows the next goal. The plate is new only for a new step, so a
    // number that grows does not make it blink.
    private void ShowHint()
    {
        var step = _play.Hints.Key is { } key ? new Step("hint.title", Texts[key], _play.Hints.Current, Hints.Steps.Count, null) : NextGoal();
        var name = step is null ? "" : $"{step.Title}{step.At}";
        if (step is not null && name == _shownHint && _words is not null && _progress is not null)
        {
            Style.Say(_words, step.Words, HintWidth);
            _progress.Share = step.Share ?? 0;
            _hint.ResetSize();
        }
        if (name == _shownHint)
        {
            return;
        }
        _shownHint = name;
        if (step is null)
        {
            return;
        }
        Style.Clear(_hint);
        var skip = new SlotButton(24, "", step.Title == "hint.title" ? _play.Hints.Skip : () => _play.HasGoals = false, sign: Sign.Close)
        {
            IsBare = true,
            Name = step.Title == "hint.title" ? "HintSkip" : "GoalClose",
            Tip = () => new(Texts[step.Title == "hint.title" ? "hint.skip" : "wish.close"]),
        };
        var title = Style.Text(Texts[step.Title], Style.Name, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _words = Style.Sentence(step.Words, HintWidth, Style.Body);
        _progress = new SeasonBar { Share = step.Share ?? 0, Visible = step.Share is not null };
        var head = Style.Row(8, title, new HintDots(step.Done ?? step.At, step.Count), skip);
        head.CustomMinimumSize = new(HintWidth, 0);
        _hint.AddChild(Style.Column(7, head, _words, _progress));
        _hint.ResetSize();

        // Only the words are new. The plate stays, because a plate that goes and comes back would blink.
        var words = _hint.GetChild<Control>(0);
        words.Modulate = Colors.Transparent;
        words.CreateTween().TweenProperty(words, "modulate", Colors.White, 0.35f);
    }

    private Step? NextGoal()
    {
        // A closed plate looks too, because its button stands there only with something to show.
        var reached = _goals.Update(_play.World);
        if (!_play.HasGoals)
        {
            return null;
        }
        if (reached >= 0)
        {
            Say(Texts[_goals.IsOver ? "goal.all" : "goal.done", Goals.Name(_play.World, Texts, reached)]);
            Sounds.Play(CityLook.GoodNews);
        }
        if (_goals.Current is not (>= 0 and var goal))
        {
            return null;
        }
        float? share = Goals.IsWood(_play.World, goal) || Goals.Steps(_play.World)[goal].Count > 1 ? Goals.Share(_play.World, goal) : null;
        return new("goal.title", Goals.Words(_play.World, Texts, goal), goal, Goals.Steps(_play.World).Count, share, _goals.Done);
    }

    private sealed record Step(string Title, string Words, int At, int Count, float? Share, int? Done = null);

    private void ShowNotices(float pageEnd, double played)
    {
        // In summer, the goal of the wood already says it, with a bar.
        var hasWoodGoal = _shownHint?.StartsWith("goal.title", StringComparison.Ordinal) == true && _goals.Current >= 0 && Goals.IsWood(_play.World, _goals.Current);
        Notice[] all = [.. _play.NoticeRows.Update(_play.World, Texts, played)
            .Where(notice => !(hasWoodGoal && notice.Severity == Severity.Info && notice.Key == "notice.LittleFuel"))];
        _play.Notices = _play.NoticeRows.All;
        _notices.Show(all, new(Size.X - Side - Around - pageEnd, Size.Y - Top - CornerHigh));
        var (left, pointing) = (Size.X - _notices.Size.X - Side, _play.Pointing);
        _notices.Position = new(left, pointing.End.X > left ? Mathf.Max(Top, pointing.End.Y + Around) : Top);
    }

    // A face, a flag or a house says more than a sign.
    private Control? PictureOf(Notice notice)
    {
        var (world, thing) = (_play.World, new Entity(notice.Target));
        if (notice.City is { } city)
        {
            return new FlagSign(NeighborNews.FlagOf(world, city), FlagSize);
        }
        if (notice.Key is "notice.FamilyCame")
        {
            return TopBar.Picture(_studio.Of(new Design(Culture.PeopleOf(world).First(Role.Home))), PictureSize);
        }
        if (notice.Key is "notice.Birth" or StoryNews.Key && world.TryGet<Citizen>(thing, out var citizen))
        {
            return Style.Quiet(new Tile(_studio.Of(notice.Target, Looks.Of(world, notice.Target, citizen.Sex == Sex.Male, Body.Age(citizen, world.Now), Looks.IsWarm(world, notice.Target))), side: FaceSize));
        }
        if (world.TryGet<Grave>(thing, out var grave) && notice.Severity == Severity.Info)
        {
            return TopBar.Picture(_studio.Of(grave), PictureSize);
        }
        return SignOf(notice) is not Sign.None and var sign ? new Glyph(sign, SignSize, Style.TerracottaDark) { SizeFlagsVertical = SizeFlags.ShrinkCenter } : null;
    }

    // The two people of a wedding have no picture together, so it is a heart. A warning has its own sign.
    private static Sign SignOf(Notice notice) => notice switch
    {
        { Severity: not Severity.Info } => Sign.None,
        { Piece: not Piece.None } => Sign.Knowledge,
        { Key: "notice.Wedding" } => Sign.Remember,
        { Key: "notice.NewStage" } => Sign.Build,
        { Key: "notice.traveller" } => Sign.Person,
        _ => Sign.None,
    };

    // In the middle when no plate is there. Else beside the page, or below the notices when a page leaves no room there.
    private void PlaceWords()
    {
        var left = Mathf.Max(_pageEnd, _hint.IsOpen || _wishes.IsOpen ? Side + (_wishes.IsOpen ? _wishes : _hint).Size.X : 0) + Around;
        var end = Size.X - Around;
        _said.FitIn(end - left);
        var beside = WordPlace.Beside(Size.X, _said.Size.X, left, _notices.IsOpen && _notices.Size.Y > 0 ? _notices.Position.X - Around : end);
        _said.GoTo(new(beside ?? WordPlace.Beside(Size.X, _said.Size.X, left, end) ?? left, beside is null ? Top + _notices.Size.Y : Top));
    }
}

/// <summary>One dot for each hint or goal. The full ones are done.</summary>
internal sealed partial class HintDots : Control
{
    private readonly int _now;
    private readonly int _count;

    public HintDots()
        : this(0, 1)
    {
    }

    public HintDots(int now, int count)
    {
        (_now, _count) = (now, count);
        CustomMinimumSize = new(count * 12, 12);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        for (var i = 0; i < _count; i++)
        {
            var at = new Vector2((i * 12) + 6, Size.Y / 2);
            if (i <= _now)
            {
                DrawCircle(at, 4, i < _now ? Style.Good : Style.Terracotta, true, -1, true);
                continue;
            }
            DrawArc(at, 3.5f, 0, Mathf.Tau, 20, Style.Accent, 1, true);
        }
    }
}
