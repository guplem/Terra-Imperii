using Godot;
using Terra.Game.Audio;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Game.People;
using Terra.Play.Build;
using Terra.Play.Diplomacy;
using Terra.Play.Panels;
using Terra.Play.Stories;
using Terra.Play.Tutorial;
using Terra.Play.Wishes;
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

/// <summary>The lesson of this moment or the wishes on the left, and the notices on the right.</summary>
internal sealed partial class SideNotes : Control
{
    private const float LessonWidth = 270;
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
    private readonly MarblePlate _lesson = new(12);
    private readonly WishPlate _wishes;
    private readonly SlotButton _open;
    private readonly Fade _openFade;
    private readonly NoticeStack _notices;
    private readonly WordStrip _said = new(17, true);
    private string _shownLesson = "";
    private string _shownPause = "";
    private bool _hasPauseLesson;
    private bool _isPauseLesson;
    private Tween? _fade;

    public SideNotes(PlayState play, IconStudio studio)
    {
        _play = play;
        _notices = new(play.Texts, play.Help, PictureOf, notice => play.NoticeRows.Dismiss(notice), notice => play.NoticeRows.TogglePin(notice));
        _studio = studio;
        _wishes = new(play, studio);
        _open = new(30, "", () => play.ShowWishes(true), sign: Sign.Wish)
        {
            Name = "WishOpen",
            IsAlone = true,
            Visible = false,
            Tip = () => new(Texts["wish.open"], Texts["wish.open.help"]),
        };
        _openFade = new(_open);
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_lesson);
        AddChild(_wishes);
        AddChild(_open);
        AddChild(_notices);
        _lesson.Visible = false;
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
    /// <param name="played">The seconds since the last look while the time went on.</param>
    /// <param name="seconds">The seconds since the last look, also in a pause.</param>
    public void Refresh(float pageEnd, double played, double seconds)
    {
        _pageEnd = pageEnd;
        ShowLesson(seconds);
        ShowNotices(pageEnd, played);
        _notices.IsOpen = _play.Mode != Mode.Leading;
        _lesson.Position = _wishes.Position = _open.Position = new(Side, Top);
        // The pages of the neighbor and of the city take the left side.
        var hasRoom = _play.Mode != Mode.Leading && !_play.IsPageOpen;
        _lesson.IsOpen = !_play.IsPageOpen && _play.Tutor.Current is not null;
        var isWishTime = _play.Tutor.Current is null && WishList.IsTime(_play.World);
        _wishes.Refresh(isWishTime && _play.HasWishes, hasRoom);

        // A closed plate leaves a small button, so the choice is not for ever. With no wish, a click would show nothing.
        _openFade.IsOpen = hasRoom && !_play.HasWishes && isWishTime && _wishes.HasNews();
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

    // The plate is new only for a new lesson, so nothing blinks.
    private void ShowLesson(double seconds)
    {
        var isLeading = _play.Mode == Mode.Leading;
        _play.Tutor.Look(
            new(_play.World, _play.Whole, _play.Selection.Items)
            {
                HasMoved = _play.HasMoved,
                HasWalked = _play.HasWalked,
                IsPaused = _play.Clock.IsPaused && !_play.IsMenuOpen && _play.PausedWords == "paused",
                IsChestOpen = _play.IsChestOpen,
                IsDealOpen = _play.IsDealsOpen,
                IsLeading = isLeading,
                HasRoom = !_play.IsPageOpen && !_play.IsMenuOpen,
                HasEnemies = LessonMoment.AreEnemiesNear(_play.World),
            },
            seconds);
        _play.HasMoved = _play.HasWalked = false;
        var words = _play.Tutor.Words(Texts);
        if (_play.Tutor.Current is not { } lesson || words == _shownLesson)
        {
            return;
        }
        _shownLesson = words;
        Style.Clear(_lesson);
        var isFirst = _play.Tutor.IsFirst;
        var close = new SlotButton(24, "", _play.Tutor.PutAway, sign: Sign.Close)
        {
            IsBare = true,
            Name = "LessonClose",

            // Inside a person, the mouse turns the head, so nobody could click.
            Visible = !isLeading,
            Tip = () => new(Texts[isFirst ? "tutorial.skip" : "tutorial.close"]),
        };
        var title = Style.Text(LessonRows.Title(Texts, lesson), Style.Name, Style.TerracottaDark, true);
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var head = Style.Row(8, title, close);
        head.CustomMinimumSize = new(LessonWidth, 0);
        _lesson.AddChild(Style.Column(7, head, Style.Sentence(words, LessonWidth, Style.Body)));
        _lesson.ResetSize();
    }

    private void ShowNotices(float pageEnd, double played)
    {
        var all = _play.NoticeRows.Update(_play.World, Texts, played);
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
        var left = Mathf.Max(_pageEnd, _lesson.IsOpen || _wishes.IsOpen ? Side + (_wishes.IsOpen ? _wishes : _lesson).Size.X : 0) + Around;
        var end = Size.X - Around;
        _said.FitIn(end - left);
        var beside = WordPlace.Beside(Size.X, _said.Size.X, left, _notices.IsOpen && _notices.Size.Y > 0 ? _notices.Position.X - Around : end);
        _said.GoTo(new(beside ?? WordPlace.Beside(Size.X, _said.Size.X, left, end) ?? left, beside is null ? Top + _notices.Size.Y : Top));
    }
}
