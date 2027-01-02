using Godot;
using Terra.Game.Camera;
using Terra.Game.Curtains;
using Terra.Game.Interface;
using Terra.Game.Net;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Game.Updates;
using Terra.Play.Loading;
using Terra.Play.Saves;
using Terra.Play.Words;

namespace Terra.Game.Saves;

/// <summary>The first screen. The last city lives behind it, and the camera goes slowly around.</summary>
internal sealed partial class StartMenu(StrategyCamera camera, GameView game) : MenuLayer
{
    private const float TurnInSecond = 0.012f;
    private const float HighestCredits = 580;

    // The work for the play in one picture, in seconds: while the player reads, and after the click.
    private const double Turn = 0.004;
    private const double TurnOnTheWay = 0.012;
    private const double FadeSeconds = 0.3;
    private const double FlightSeconds = 1.5;
    private const float FadeWay = 90;

    private CameraView _view;
    private CameraView _saved;
    private StepRun? _play;
    private bool _isReady;
    private bool _isLeaving;
    private bool _isBroken;
    private string _leavesTo = "";

    public StartMenu()
        : this(null!, null!)
    {
    }

    public override void _Ready()
    {
        base._Ready();
        var view = camera.View;
        _saved = view;
        _view = view with { Zoom = Mathf.Clamp(view.Zoom, 45, 110), Tilt = Mathf.Clamp(view.Tilt, 0.28f, 0.6f) };
        camera.Lead(_view);
        var version = new VersionMark(() => Go(ShowVersion));
        Root.AddChild(version.InCorner());
        Root.MoveChild(version, 0);
        var studio = new StudioMark("menu.studio", Credits.Studio.Names[0], true);
        Root.AddChild(studio.InCorner());
        Root.MoveChild(studio, 0);
        Go(ShowFirst);
        Say(Together.TakeLastWords() is { Length: > 0 } last ? last : Keyboard.TakeLost());
    }

    public override void _Process(double delta)
    {
        if (game.Waits && !Passage.IsBusy && !_isReady && !_isBroken)
        {
            _play ??= new(game.Prepare(), () => Time.GetTicksUsec() / 1e6);
            try
            {
                _isReady = _play.Go(_isLeaving ? TurnOnTheWay : Turn);
            }
            catch (Exception error)
            {
                // The curtain still leads to the city.
                GD.PushError($"The play did not come behind the menu: {error}");
                _isBroken = true;
                if (_isLeaving)
                {
                    Open(_leavesTo);
                }
            }
        }
        if (_isLeaving)
        {
            if (_isReady)
            {
                game.Begin();
                Film.Mark("begun");
                SetProcess(false);

                // The fade needs its time.
                CreateTween().TweenCallback(Callable.From(QueueFree)).SetDelay(FadeSeconds);
            }
            return;
        }
        _view = _view with { Turn = _view.Turn + (TurnInSecond * (float)delta) };
        camera.Lead(_view);
    }

    protected override float CloseTime => (float)FadeSeconds;

    protected override Start? Current() => null;

    public override void _ExitTree() => _play?.Dispose();

    // The city behind the menu is the one of the save, so the player goes into it with no other scene.
    private void Continue(string save)
    {
        if (_isLeaving || Passage.IsBusy)
        {
            return;
        }
        if (_isBroken || !game.IsCityOf(save))
        {
            Open(save);
            return;
        }
        (_isLeaving, _leavesTo) = (true, save);
        Film.Mark("continue");
        IsOpen = false;
        camera.FlyTo(_saved, FlightSeconds);
        var way = CreateTween();
        way.TweenProperty(Root, "position:x", -FadeWay, FadeSeconds).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
    }

    protected override void ShowFirst()
    {
        List<Control> parts = [Style.Text("Terra Imperii", Style.Great, Style.TerracottaDark, true), new Ornament(true)];
        if (Session.Folder.Newest is { Header: { } header } save)
        {
            parts.Add(Centered(Style.Text(SaveWords.Name(header), Style.Part, Style.Ink)));
            parts.Add(Choice("menu.continue", () => Continue(save.Path), Style.Start, true));
            parts.Add(Centered(Style.Text($"{SaveWords.When(header)} · {SaveWords.About(Texts, header)}", Style.Body, Style.SoftInk)));
            if (Session.Folder.HidesNewer)
            {
                // The player remembers a later moment, so the screen must say why it is not here.
                parts.Add(Style.Sentence(Texts["saves.skipped"], PageWidth, Style.Body, Style.Bad));
            }
        }
        else
        {
            parts.Add(Choice("menu.new", () => Go(ShowNew), Style.Start, true));
            if (Session.Folder.HidesNewer)
            {
                parts.Add(Style.Sentence(Texts["saves.none-good"], PageWidth, Style.Body, Style.Bad));
            }
        }
        List<Control> items = Session.Folder.Newest is { Header: not null } ? [Item("menu.new", () => Go(ShowNew))] : [];
        items.AddRange(
        [
            Item("menu.together", () => Lend(new TogetherMenu())),
            Item("menu.load", () => Go(ShowLoad)),
            Item("menu.achievements", () => Go(() => ShowAchievements(null))),
            Item("menu.options", () => Go(ShowOptions)),
            Item("menu.report", () => Go(ShowReport)),
            Item("menu.credits", () => Go(ShowCredits)),
            Item("menu.quit", () => Closing.Quit(GetTree())),
        ]);
        parts.Add(Style.Column(0, [.. items]));
        Page("", [.. parts]);
    }

    private void ShowCredits()
    {
        var high = Mathf.Min(PageRoom.Y - TitleHeight - FooterHeight, HighestCredits);
        var (list, footer) = (new CreditList(Texts), Footer());
        Page(Texts["menu.credits"], new ScrollPart(list) { CustomMinimumSize = new(CreditList.Whole + 20, high) }, footer);

        // "Back" stands at the left, so the nearest link above it would not be the last one.
        footer.FindChildren("*", owned: false).OfType<StoneButton>().First().FocusNeighborTop = list.End.GetPath();
    }
}
