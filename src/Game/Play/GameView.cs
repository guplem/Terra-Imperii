using Godot;
using Terra.Play.Cheats;
using Terra.Sim.Cheats;
using Terra.Game.Achievements;
using Terra.Game.Audio;
using Terra.Game.Borders;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Game.Falls;
using Terra.Game.Water;
using Terra.Game.Farms;
using Terra.Game.Goods;
using Terra.Game.Graves;
using Terra.Game.Interface;
using Terra.Game.Lamps;
using Terra.Game.Land;
using Terra.Game.Life;
using Terra.Game.Moments;
using Terra.Game.Net;
using Terra.Game.People;
using Terra.Game.Pets;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Game.Transport;
using Terra.Game.World;
using Terra.Play.Achievements;
using Terra.Play.Cities;
using Terra.Play.Loading;
using Terra.Play.Orders;
using Terra.Play.Sight;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// The living city: it runs the rules beside the picture, and draws the buildings, the fields, the goods and the
/// people. Add it after the land and the camera.
/// </summary>
public sealed partial class GameView(Start start, GameClock clock, LandView land, StrategyCamera camera, LampLight light, WildLife life, DayLight day) : Node3D
{
    private readonly SimWorld world = start.World;

    private readonly GameClock _clock = clock;

    private Paints _paints = null!;
    private CityView _city = null!;
    private FarmsView _farms = null!;
    private CanalView _canals = null!;
    private RoadView _roads = null!;
    private GraveView _graves = null!;
    private GoodsView _goods = null!;
    private CoinsView _coins = null!;
    private PeopleView _people = null!;
    private Crowd _crowd = null!;
    private WildHerdsView _herds = null!;
    private CartsView _carts = null!;
    private const float FarBark = 22; // metres

    private PetsView _pets = null!;
    private Waders _waders = null!;
    private GiftView? _gifts;
    private Placer _placer = null!;
    private PlayState _play = null!;
    private DirectControl _direct = null!;
    private Pointer _pointer = null!;
    private CityLamps _lamps = null!;
    private HearthSmoke _smoke = null!;
    private StageFires _fires = null!;
    private FinishedRoads _finished = null!;
    private Vector3 _firstPose;
    private Vector2 _firstTarget;
    private int _lastRefusal = start.World.All<RefusedOrder>().Select(item => item.Entity.Id).DefaultIfEmpty().Max();
    private int _lastCheat = start.World.All<CheatNews>().Select(item => item.Entity.Id).DefaultIfEmpty().Max();
    private PauseMenu? _menu;
    private RewardView? _rewards;
    private bool _isBroken;
    private ulong _quietUntil;

    internal GameClock Clock => _clock;

    internal CityView City => _city;

    /// <summary>The tick of this picture, with its part. The sky moves with it.</summary>
    public double Ticks => _clock.Before.Now + ((_clock.Shown.Now - _clock.Before.Now) * (double)_clock.Blend);

    /// <summary>
    /// The clock of a city, on any thread. It is held until <see cref="GameClock.Release"/>. A video has a fixed time for each
    /// picture, so there the rules must wait for the pictures.
    /// </summary>
    internal static GameClock ClockOf(Start start, Veil? veil) =>
        new(start.World, GameRules.Systems(), !Arguments.IsSteady, start.Waits ? 1 : start.Header.Speed, start.Turns, veil, isHeld: true);

    /// <summary>Makes the city, the people and the panels, in small steps. The view must be in the scene.</summary>
    internal IEnumerable<WorkStep> Build()
    {
        const string part = LoadingBar.City;
        var models = PeopleModels.Load();
        var paints = _paints = new Paints(land);
        yield return part;
        AddChild(_city = new CityView(world, land, paints));
        AddChild(_farms = new FarmsView(world, land, paints));
        yield return part;
        AddChild(_roads = new RoadView(world, land, paints));
        AddChild(_graves = new GraveView(world, land, paints));
        yield return part;
        AddChild(_canals = new CanalView(world, land, paints));
        yield return part;
        var goods = Beside.Run(() => new GoodsView(world, land, _city, paints));
        AddChild(_smoke = new HearthSmoke(world, _city));
        AddChild(_fires = new StageFires(world, land, paints));
        yield return new(part, goods);
        AddChild(_goods = goods.Result);
        yield return part;
        AddChild(new FlockView(_clock, land, _city));
        AddChild(_herds = new WildHerdsView(_clock, land, () => _people?.Figures ?? []));
        AddChild(new SpearsView(_clock, land, paints));
        yield return new(part, models);

        var crowd = _crowd = new Crowd(models.Result);
        yield return part;
        AddChild(crowd);
        AddChild(_coins = new(world, _city, crowd));
        yield return part;
        if (PeopleDemo.CloudsOf(land) is { } clouds)
        {
            crowd.UseClouds(clouds);
        }
        _people = new PeopleView(_clock, land, _city, crowd, new FightView(_clock));
        AddChild(_carts = new CartsView(_clock, land, _people, _city, paints));
        AddChild(_pets = new PetsView(_clock, land, _city, _people));
        yield return part;
        var chips = new Chips();
        AddChild(chips);
        AddChild(new Stones(_clock, land));
        var sounds = new PeopleSounds(_clock, land);
        _people.Worked += sounds.Work;
        crowd.Stepped += sounds.Step;
        AddChild(_waders = new Waders(land));
        crowd.Stepped += _waders.Step;
        _people.Struck += (blow, place) =>
        {
            chips.Fly(blow, place.Y);
            _direct.Feel(blow.Person);
        };
        _city.Covered += land.ClearPlants;
        _farms.Covered += land.ClearPlants;
        _roads.Covered += land.ClearPlants;
        _graves.Covered += land.ClearPlants;
        _canals.Covered += land.ClearForWater;
        _city.Covered += life.LeaveTo;
        _farms.Covered += life.LeaveTo;
        _roads.Covered += life.LeaveTo;
        _canals.Covered += life.LeaveTo;
        life.Watch(_people.Figures);
        yield return part;
        _pets.Barked += place => life.Frighten(place, FarBark);
        var falls = Beside.Run(() => new FallsView(_clock, land, life, paints).Prepare());
        yield return new(part, falls);
        AddChild(falls.Result);
        yield return part;
        (_lamps, _finished) = (new(world, _city, land, light), new(world, land));
        AddChild(new RoomLights(_city, light, day));
        foreach (var step in AddCity(crowd))
        {
            yield return step;
        }

        if (!start.IsMenu)
        {
            foreach (var step in AddPlay())
            {
                yield return step;
            }
            _isPlayed = true;
        }

        // The same as after each tick, one view after another.
        foreach (var follow in Followers)
        {
            follow();
            yield return part;
        }
    }

    // What a city behind a menu needs too.
    private IEnumerable<WorkStep> AddCity(Crowd crowd)
    {
        const string part = LoadingBar.City;
        _play = new PlayState(world, _clock, _city, camera, Language.Texts) { Pets = _pets, Imperium = SaveWords.Name(start.Header) };
        yield return part;
        AddChild(_direct = new DirectControl(_play, land, _people, _goods));
        yield return part;
        _city.IsSelected = _play.Selection.Has;
        var pointer = _pointer = new Pointer(world, land, _city, _people, _carts, _pets, _herds);
        yield return part;
        if (Arguments.Value("robot") is { } script)
        {
            AddChild(new Robot(script, _play, land, pointer, _direct, crowd.PlaceOf));
        }
        (_firstPose, _firstTarget) = (camera.Pose, camera.Target);
        if (Arguments.Value("duel") is not null && Arguments.Value("lead") is null)
        {
            AddChild(new DuelScene(_clock, land));
        }
        yield return part;
    }

    // The control and the panels. A panel comes after the controls, so it gets each click first.
    private IEnumerable<WorkStep> AddPlay()
    {
        const string part = LoadingBar.City;
        var rewards = new Rewards(world, start.Header.Wins);
        var keeper = new SaveKeeper(_play, start, rewards);
        AddChild(keeper);
        var placer = new Placer(_play, land, _paints);
        var marks = new Marks(_play, land, _people, _carts, _pets, _herds);
        AddChild(placer);
        var petals = new Petals(land);
        AddChild(petals);
        AddChild(new StageEvening(_clock, petals));
        _play.Granted += place =>
        {
            Moments.Moments.Show(Moment.GoodNews, new(place.X, land.SurfaceAt(place.X, place.Y), place.Y));
            petals.Fall(place);
            _people.Feast.Begin(place);
        };
        _play.Turned += degrees => placer.Degrees = degrees;
        AddChild(marks);
        yield return part;
        AddChild(new StoneGuide(_play, land));
        AddChild(_gifts = new GiftView(_play.World, _play.Wood, _play.Wild, _herds));
        _placer = placer;
        AddChild(new BorderView(_play, land));
        var controls = new Controls(_play, _pointer, placer, marks);
        AddChild(controls);

        // The box of the mouse belongs to the city. Without this, it would wait for the player and follow the mouse.
        _play.Led += _ => controls.Cancel();
        AddChild(new Shortcuts(_play, placer, controls));
        yield return part;
        var studio = Closing.Work(() => new IconStudio(_paints, _people.Models));
        yield return new(part, studio);
        var panels = new PlayInterface(_play, controls, placer, _direct, _people, studio.Result, place => land.SurfaceAt(place.X, place.Y));
        yield return part;
        AddChild(panels);
        foreach (var step in panels.Build())
        {
            yield return step;
        }
        if (Arguments.Value("signs") is { } goods)
        {
            AddChild(new CanvasLayer { Layer = 50 });
            GetChild(-1).AddChild(new SignSheet(studio.Result, goods));
        }
        _play.Answered += (answer, _, _) =>
        {
            // One horn is enough when a player tries a few places.
            var now = Time.GetTicksMsec();
            if (answer == Answer.No && now > _quietUntil)
            {
                _quietUntil = now + 8_000;
                Sounds.Play(CityLook.Warning);
            }
        };
        AddChild(_menu = new PauseMenu(_play, keeper));
        yield return part;
        if (_play.Party is { } party)
        {
            AddChild(new TogetherView(_play, party, keeper));
        }
        AddChild(_rewards = new RewardView(_play, rewards, _menu, _play.Imperium, place => land.SurfaceAt(place.X, place.Y)));
        AddInspect();
        if (Arguments.Value("lead") is { } view)
        {
            // `--lead=first` or `--lead=third` starts in the body of a person, for a picture or a measure.
            _direct.Start(DuelScene.Mine ?? world.Ours<Citizen>().First(item => Body.IsAdult(item.Component, world.Now)).Entity.Id, view == "first");
        }
    }

    // One own building, selected with nothing in the hand.
    private (Building, Entity)? LookedAt()
    {
        if (_play.Mode != Mode.Normal || _play.Selection.Active(_play.World) is not [var id])
        {
            return null;
        }
        var entity = new Entity(id);
        return _play.World.TryGet<Building>(entity, out var building) && !_play.World.IsForeign(id) ? (building, entity) : null;
    }

    public override void _Process(double delta)
    {
        if (_clock.Update(delta))
        {
            Follow();
            After();
        }
        if (_clock.Failure is { } failure && !_isBroken)
        {
            _isBroken = true;
            Report(failure);
        }
        _city.Speed = _clock.IsPaused ? 0 : _clock.Speed;
        _direct.Move(delta);
        PassCalm(delta);
        _people.Show(delta);
        _carts.Show((float)delta, _clock.IsPaused ? 0 : _clock.Speed);
        _pets.Show((float)delta);
        _direct.Look(delta);
        _play.Follow(_people, _pets, (float)delta);
        land.Wet.IsHelp = _play is { Mode: Mode.Placing } && BuildingKinds.RoleOf(_play.Type) is Role.Farm or Role.Canal;
        if (_gifts is { } gifts)
        {
            gifts.Held = _play.Mode == Mode.Placing ? _play.Type : null;
            gifts.Plan = _placer.Draft is { Fits: true } draft ? draft.Building : null;
            gifts.Looked = LookedAt();
        }
        _waders.Show(_people.Figures, _people.Led is { IsAtEyes: true } led ? led.Person : 0, _clock.IsPaused ? 0 : (float)delta);
        if (camera.IsFlying)
        {
            // The game moves the camera, so the player learned nothing.
            (_firstPose, _firstTarget) = (camera.Pose, camera.Target);
        }
        else if (_isPlayed && (camera.Pose.DistanceTo(_firstPose) > 0.25f || camera.Target.DistanceTo(_firstTarget) > 12))
        {
            (_play.HasMoved, _firstPose, _firstTarget) = (true, camera.Pose, camera.Target);
        }
    }

    public override void _ExitTree() => _clock.Dispose();

    /// <summary>The player closes the window, so the city goes to the disk first.</summary>
    public void Quit()
    {
        if (!_isPlayed || _menu is null)
        {
            Closing.Quit(GetTree());
            return;
        }
        _menu.Quit();
    }

    // The rules stopped. The player gets one calm message, and we get a file that says why.
    private void Report(Exception failure)
    {
        const string name = "user://error.txt";
        GD.PushError($"The rules stopped: {failure}");
        using (var file = Godot.FileAccess.Open(name, Godot.FileAccess.ModeFlags.Write))
        {
            file?.StoreString($"Terra Imperii {Hud.Version}\n{Time.GetDatetimeStringFromSystem(true)} UTC, tick {world.Now}\n{failure}\n");
        }
        _play.Break(ProjectSettings.GlobalizePath(name));
    }

    // What the player must know after a tick: an order that the rules refused.
    private void After()
    {
        if (!_isPlayed)
        {
            return;
        }
        _play.AfterTick();
        _direct.AfterTick();
        _rewards?.Follow();
        foreach (var (entity, news) in world.All<CheatNews>())
        {
            // All players of a shared city read who used which cheat.
            if (entity.Id > _lastCheat)
            {
                _lastCheat = entity.Id;
                _play.Say(CheatLine.Used(_play.Texts, news.Kind, news.By));
            }
        }
        foreach (var (entity, refused) in world.All<RefusedOrder>())
        {
            if (entity.Id > _lastRefusal)
            {
                _lastRefusal = entity.Id;
                if (_play.Party?.IsOwn(refused.Order) ?? true)
                {
                    _play.Refused(refused);
                }
            }
        }
    }

    // A tree under an axe that is gone after the tick fell.
    private void Follow()
    {
        foreach (var follow in Followers)
        {
            follow();
        }
    }

    // Each one reads the world again after a change.
    private Action[] Followers => field ??= [_city.Follow, _farms.Follow, _roads.Follow, _graves.Follow, _canals.Follow, _goods.Follow, _coins.Follow, _lamps.Follow, _smoke.Follow, _fires.Follow, _finished.Follow];
}
