using Godot;
using Terra.Game.Achievements;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.History;
using Terra.Game.Knowledge;
using Terra.Game.Money;
using Terra.Game.People;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Game.Updates;
using Terra.Play.Diplomacy;
using Terra.Play.Loading;
using Terra.Play.Panels;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Knowledge;

namespace Terra.Game.Interface;

/// <summary>All panels over the world. It reads the world some times in a second, and it never changes it.</summary>
internal sealed partial class PlayInterface : CanvasLayer
{
    private const double SecondsBetweenLooks = 0.1;
    // A page that ends higher than this over the bottom leaves the message its place in the middle.
    private const float MessageRoom = 70;

    private const float Near = 4;
    private const float ComeWay = 260;
    private const double ComeSeconds = 0.7;

    private readonly PlayState _play;
    private readonly IconStudio _studio;
    private readonly CityPlates _plates;
    private readonly HealthBars _bars;
    private readonly LackSigns _lacks;
    private readonly TopBar _top;
    private readonly GroupList _list;
    private readonly SelectionPanel _selection;
    private readonly CheatPanel _line;
    private readonly Func<Vector2, float> _height;
    private readonly VersionMark _version;
    private readonly Fade _versionFade;
    private readonly CommandCard _commands;
    private readonly SideNotes _notes;
    private readonly PointerWords _words;
    private readonly DeedList _deeds;
    private readonly HandPrompt _hand;
    private readonly RelationPage _relation;
    private readonly DealPage _deals;
    private readonly LifePanel _life;
    private readonly KnowledgePanel _knowledge;
    private readonly ChestPanel _chest;
    private readonly AchievementPanel _achievements;
    private int _visitor;
    private int? _known;
    private int? _stage;
    private bool _wasPageOpen;
    private double _sinceLook = 1;
    private double _played;
    private double _seconds;
    private int _seenSelection = -1;
    private Mode _seenMode;
    private bool _isHalfDone;

    public PlayInterface(PlayState play, Controls controls, Placer placer, DirectControl direct, PeopleView people, IconStudio studio, Func<Vector2, float> height)
    {
        _play = play;
        _studio = studio;
        _plates = new CityPlates(play, height);
        _bars = new HealthBars(play, people);
        _lacks = new LackSigns(play, studio, height);
        _list = new GroupList(play, _studio);
        _top = new TopBar(play, _studio, _list);
        _selection = new SelectionPanel(play, _studio);
        _commands = new CommandCard(play, _studio);
        _notes = new SideNotes(play, _studio);
        _words = new PointerWords(play, _studio, controls, placer, height) { Menu = _commands };
        _deeds = new DeedList(play, controls);
        _hand = new HandPrompt(play, direct);
        _relation = new RelationPage(play, _studio);
        _deals = new DealPage(play, _studio);
        _life = new LifePanel(play, _studio);
        _knowledge = new KnowledgePanel(play, _studio);
        _chest = new ChestPanel(play, _studio);
        _achievements = new AchievementPanel(play, _studio);
        _line = new CheatPanel(play, _top, _selection, _commands);
        _height = height;
        _version = new VersionMark(() => _play.AskVersion()).InCorner();
        _versionFade = new(_version);
        if (_selection is { } card)
        {
            // The line of the cheats comes below the top bar when it has no room beside the card.
            card.StepsEnd = () => _commands.IsOpen ? _commands.Whole.Position.X : float.MaxValue;
            card.StepsTop = () => Mathf.Max(_notes.LessonEnd, _line.IsOpen && _line.Position.X < card.Whole.End.X && _line.GetRect().End.Y < card.Position.Y ? _line.GetRect().End.Y + 8 : 0);
        }
    }

    public PlayInterface()
        : this(null!, null!, null!, null!, null!, null!, _ => 0)
    {
    }

    /// <summary>Puts the panels on the screen, one after another. The interface must be in the scene.</summary>
    public IEnumerable<WorkStep> Build()
    {
        const string part = LoadingBar.City;
        Visible = Arguments.HasPanels;
        // Behind the start menu, the panels sleep, but their photos already come.
        _studio.ProcessMode = ProcessModeEnum.Always;
        AddChild(_studio);
        yield return part;
        foreach (var panel in (Control[])[_plates, _lacks, _bars, new StepSigns(_play, _height), _top, _notes, _selection, _selection.Steps, _commands, _words, _hand, _relation, _deals, _life, _knowledge, _chest, _achievements, _deeds, _line])
        {
            AddChild(panel);
            yield return part;
        }

        if (Arguments.Value("capture") is null)
        {
            // A single picture opens no menu, and a machine with no graphics card needs seconds for each photo.
            _selection.Prepare();
            yield return part;
            _commands.Prepare();
            yield return part;
        }

        AddChild(_version);
        _versionFade.IsOpen = true;

        // Above the card of an achievement, which comes at any moment, also while the player reads a tip.
        var tips = new CanvasLayer { Layer = 3 };
        tips.AddChild(_list);
        tips.AddChild(new TipLayer { IsOfCity = true, Studio = _studio });
        AddChild(tips);
    }

    /// <summary>
    /// The panels come in from the nearest edge of the screen, after the start menu. Only their picture moves, so each one
    /// already has its place.
    /// </summary>
    public void ComeIn()
    {
        var screen = _top.GetViewportRect().Size;
        foreach (var panel in GetChildren().OfType<Control>())
        {
            var middle = panel.GetGlobalRect().GetCenter() / screen;
            var isTop = panel == _top || middle.Y < 0.2f;
            var from = isTop ? new Vector2(0, -ComeWay) : middle.Y > 0.7f ? new(0, ComeWay) : new(middle.X < 0.5f ? -ComeWay : ComeWay, 0);
            (panel.OffsetTransformEnabled, panel.OffsetTransformPosition) = (true, from);
            var way = panel.CreateTween();
            way.TweenProperty(panel, "offset_transform_position", Vector2.Zero, ComeSeconds).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
            way.TweenCallback(Callable.From(() => panel.OffsetTransformEnabled = false));
        }
    }

    // One soft horn when a messenger arrives. The notice stays, so the player can finish the work first.
    private void Greet()
    {
        var now = MessengerWords.Waiting(_play.World) ?? 0;
        if (now != 0 && now != _visitor)
        {
            Sounds.Play(CityLook.GoodNews);
        }
        _visitor = now;
    }

    // The same horn when the city learned something or became larger. A loaded city does not tell its old news again.
    private void Celebrate()
    {
        // A piece that sleeps is no news, and on the day of its stage it is.
        var world = _play.World;
        var now = KnowledgeRules.Of(world)?.Pieces.Items.Count(item => !Sleepers.IsHidden(world, Ownership.FirstCity, item.Piece));
        var stage = StageRules.Last(world);
        if (now > _known || stage > _stage)
        {
            Sounds.Play(CityLook.GoodNews);
        }
        (_known, _stage) = (now, stage);
    }

    public override void _Process(double delta)
    {
        // A click shows its panel at once. The numbers can wait a little.
        _sinceLook += delta;

        // The notices count the time of play, and they look only from time to time.
        _seconds += _play.IsMenuOpen ? 0 : delta;
        _played += _play.Clock.IsPaused ? 0 : delta;
        if (_isHalfDone)
        {
            RefreshRest();
            return;
        }
        if (_sinceLook < SecondsBetweenLooks && _play.Selection.Version == _seenSelection && _play.Mode == _seenMode && _play.IsPageOpen == _wasPageOpen)
        {
            return;
        }
        _isHalfDone = _play.Selection.Version != _seenSelection;
        (_sinceLook, _seenSelection, _seenMode) = (0, _play.Selection.Version, _play.Mode);
        _top.Refresh();
        _top.FitIn(_top.GetViewportRect().Size.X);

        // A new selection closes the page of the city, so the pages come first.
        _relation.Refresh();
        _deals.Refresh();
        _life.Refresh();
        _knowledge.Refresh();
        _chest.Refresh();
        _achievements.Refresh();
        _play.LookAtSteps();
        _selection.Refresh();
        if (!_isHalfDone)
        {
            RefreshRest();
        }
    }

    // A new selection makes two large panels new. The second one comes one picture later, so none of them waits for both.
    private void RefreshRest()
    {
        _isHalfDone = false;
        var (width, height) = _top.GetViewportRect().Size;
        var page = ((MarblePlate[])[_relation, _deals, _life, _knowledge, _chest, _achievements]).FirstOrDefault(page => page.IsOpen);
        _words.Cover = page;
        var pageEnd = page is null ? 0 : page.Position.X + (page.Size.X * page.Scale.X);
        _commands.Refresh();
        _notes.Refresh(pageEnd, _played, _seconds);
        (_played, _seconds) = (0, 0);
        _wasPageOpen = _play.IsPageOpen;
        Greet();
        Celebrate();

        var pageFoot = page is null ? 0 : page.Position.Y + (page.Size.Y * page.Scale.Y);
        Hud.PageEnd = pageFoot > height - MessageRoom ? pageEnd : 0;
        // The panels of a selection and of a led body need the same corner. They matter more.
        var corner = _version.GetRect().Grow(Near);
        _versionFade.IsOpen = pageFoot < corner.Position.Y && !_selection.Plates.Concat(_hand.Plates).Any(plate => plate.Visible && plate.GetRect().Intersects(corner));

        // A panel that fades still counts. The message comes down when the panel is gone.
        Hud.Panels = [.. _hand.Plates.Concat(_selection.Plates).Append(_commands).Where(plate => plate.Visible)
            .Select(plate => plate is MarblePlate marble ? marble.Whole : plate.GetRect()).Select(box => new PanelBox(box.Position.X, box.End.X, box.Position.Y))];
    }

    public override void _ExitTree() => (Hud.Panels, Hud.PageEnd) = ([], 0);
}
