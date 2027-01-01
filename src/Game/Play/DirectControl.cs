using Godot;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Play.Direct;
using Terra.Play.Keys;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>
/// The player is one of the people. Keys walk, the mouse looks, a key or the left button works, the wheel chooses
/// another work, a key changes the view and Esc leaves. It takes each key first, so the keys of the city do nothing.
/// </summary>
internal sealed partial class DirectControl(PlayState play, LandView land, PeopleView people, GoodsView goods) : Node
{
    // After an action, the answer of the rules needs a moment. The same press must not take the next thing.
    private const float Rest = 0.45f;
    private const float SecondsToWork = 0.7f;
    private const float SecondsBetweenLooks = 0.1f;
    private const float SecondsToFloat = 0.8f;
    private const float NearHead = 0.4f;
    private const float MostInHead = 0.3f;
    private const float NearWell = 4.5f;
    private const float LongestArm = (Reach.Arm - 60) / 1000f;

    private readonly MouseHand _hand = new();
    private BodyCamera _camera = null!;
    private CameraRoom _room = null!;
    private int _house;
    private int _well;
    private bool _isAtWell;
    private bool _isAtWork;
    private float _toWork;
    private Lead? _lead;
    private string _wanted = "";
    private Vector3 _feet;
    private float _tall = 1.7f;
    private float _afloat;
    private float _rest;
    private bool _isLong;
    private float _sinceLook;

    public DirectControl()
        : this(null!, null!, null!, null!)
    {
    }

    /// <summary>The number of the person, or 0.</summary>
    public int Person => _lead?.Puppet.Person ?? 0;

    /// <summary>The place of the body, in metres. Y is south.</summary>
    public Vector2 Place => _lead?.Puppet is { } puppet ? new(puppet.Place.X, puppet.Place.Y) : default;

    public Vector2 Front => _camera.Front;

    public Hand Hand { get; private set; } = new([], "", false);

    /// <summary>The number of the choice that the key does now, or -1.</summary>
    public int Pick { get; private set; } = -1;

    /// <summary>How far the work of this moment is, or null.</summary>
    public float? Progress { get; private set; }

    /// <summary>From the eyes of the body to the camera, in metres.</summary>
    public float CameraDistance => _camera.Distance;

    /// <summary>The body fills the picture, because the camera is in its head.</summary>
    public bool IsInHead => _lead is not null && !_camera.IsAtEyes && _camera.Distance < NearHead && people.ShownOf(Person) > MostInHead;

    public bool IsFirstPerson => _camera.IsFirstPerson;

    public override void _Ready()
    {
        _room = new CameraRoom(land, goods, play.City);
        AddChild(_camera = new BodyCamera(play.Camera, _room.Free));
        play.Led += person => Start(person, _camera.IsFirstPerson);
    }

    public override void _ExitTree() => _hand.Release();

    /// <summary>The player becomes this person.</summary>
    public void Start(int person, bool isFirstPerson)
    {
        if (_lead is not null || !play.World.Has<Citizen>(new(person)) || play.World.IsForeign(person))
        {
            return;
        }
        if (play.Party?.LedBy(person) is { } leader)
        {
            play.Say(play.Texts["together.led", leader]);
            return;
        }
        _lead = new(play.Clock, play.Texts, person);
        play.SetMode(Mode.Leading);
        BeginFight(person);
        _camera.IsFirstPerson = isFirstPerson;
        _house = 0;
        _camera.Enter();
        (_wanted, _rest, _sinceLook, _isLong, Progress) = ("", 0, 1, false, null);
        _hand.Take();
    }

    /// <summary>The person of the player can die or go away. Then the city comes back.</summary>
    public void AfterTick()
    {
        if (_lead is { IsOver: true })
        {
            Leave();
        }
        else if (_lead is not null && play.Party?.LedBy(Person) is { } leader)
        {
            // Another player took the same body a moment earlier.
            Leave();
            play.Say(play.Texts["together.led", leader]);
        }
    }

    /// <summary>A blow of a tool. The player feels the own ones.</summary>
    public void Feel(int person)
    {
        if (person == Person)
        {
            _camera.Kick();
        }
    }

    public override void _Notification(int what)
    {
        if (what == (int)NotificationApplicationFocusOut)
        {
            _hand.Release();
            _wantsShield = false;
        }
        else if (what == (int)NotificationApplicationFocusIn && _lead is not null)
        {
            // The click that brings the window back is no work.
            _hand.Take();
            _rest = Rest;
        }
    }

    public override void _Input(InputEvent @event)
    {
        // The line and its question take each key and click.
        if (_lead is null || Keyboard.IsWriting)
        {
            return;
        }
        switch (@event)
        {
            case InputEventMouseMotion motion:
                var pixels = _hand.Read(motion);
                _toWork = pixels == Vector2.Zero ? _toWork : 0;
                _camera.Look(pixels);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                if (!Strike())
                {
                    Act();
                }
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } shield:
                Shield(shield.Pressed);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                Choose(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
                break;
            case InputEventMouseButton:
                break;
            case InputEventKey { Pressed: true } key when !Press(key):
            case InputEventKey { Pressed: false }:
            case not InputEventKey:
                return;
        }
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Moves the body of this picture, before the people are drawn.</summary>
    public void Move(double delta)
    {
        if (_lead?.Puppet is not { } puppet)
        {
            people.Led = null;
            return;
        }
        if (play.Clock.Failure is not null)
        {
            Leave();
            return;
        }
        var seconds = play.Clock.IsPaused ? 0 : (float)delta;
        _rest -= seconds;
        KeepFight(puppet, seconds);
        var way = play.Clock.IsPaused || Stands ? Vector2.Zero : Wish();
        play.HasWalked |= way != Vector2.Zero;
        var rules = people.PlaceOf(new(puppet.Person));
        foreach (var act in puppet.Update(new(way.X, way.Y), seconds, new(rules.X, rules.Y)))
        {
            play.Clock.Give(new Perform(puppet.Person, act));
        }
        people.Led = new(
            puppet.Person, new(puppet.Place.X, puppet.Place.Y), new(puppet.Speed.X, puppet.Speed.Y),
            _camera.IsFirstPerson ? _camera.Turn + Mathf.Pi : null, _camera.IsAtEyes,
            puppet.Wheels is { } wheels ? new(wheels.X / 1000f, wheels.Z / 1000f) : null);
        StrokePet(seconds);
        _sinceLook += (float)delta;
        if (_sinceLook >= SecondsBetweenLooks)
        {
            _sinceLook = 0;
            See(puppet);
        }
    }

    /// <summary>Follows the body with the camera, after the people are drawn.</summary>
    public void Look(double delta)
    {
        if (_lead?.Puppet is { } puppet)
        {
            foreach (var figure in people.Figures)
            {
                if (figure.Id == puppet.Person)
                {
                    (_feet, _tall) = (figure.Place, figure.Look.Height);
                    // The camera behind the body stays high: so near the water, it would have no room to go back.
                    _afloat = Mathf.MoveToward(_afloat, _camera.IsFirstPerson && figure.Move is (People.Move.Swim or People.Move.Tread) ? 1 : 0, (float)delta / SecondsToFloat);
                    LookAtTheWork(figure, (float)delta);
                    break;
                }
            }
            play.Camera.Jump(new(_feet.X, _feet.Z));
        }
        if (_lead is not null)
        {
            // From the eyes, a house is whole. From behind, its roof would hide the body.
            LookAtTheWell();
            _house = HouseToSee();
            play.City.OnlyOpen = _camera.IsFirstPerson ? 0 : Math.Max(_house, _well);
        }
        if (_lead is not null && !_camera.IsFirstPerson)
        {
            // Only the camera behind a body asks for the way.
            _room.Look(BodyCamera.EyesOf(_feet, _tall, _afloat), _house);
        }
        _camera.Follow(_feet, _tall, _afloat, _house != 0, _isLong, (float)delta);
        people.Camera = (_camera.IsActive, _camera.IsActive && !_camera.IsAtEyes);
    }

    /// <summary>Gives the body back. The person goes on with the own work.</summary>
    private void Leave()
    {
        if (_lead is not { } lead)
        {
            return;
        }
        LetPetGo();
        play.LedTarget = 0;
        (_lead, people.Led, play.City.OnlyOpen) = (null, null, null);
        play.SetMode(Mode.Normal);
        play.Say(lead.End());
        _camera.Leave();
        _hand.Release();
    }

    private bool Press(InputEventKey key)
    {
        if (Keyboard.IsScreen(key))
        {
            return false;
        }
        if (key.Keycode == Key.Escape)
        {
            Leave();
            return true;
        }
        var action = Keyboard.Choice.At(Keyboard.NameOf(key), KeyTime.Body);
        if (action == KeyActions.Music || action == KeyActions.Save)
        {
            // These work always, and others wait for them.
            return false;
        }
        if (key.Echo)
        {
            return true;
        }
        if (action == KeyActions.Work)
        {
            Act();
        }
        else if (action == KeyActions.Dodge)
        {
            Dodge();
        }
        else if (action == KeyActions.ChangeView)
        {
            _camera.IsFirstPerson = !_camera.IsFirstPerson;
        }
        else if (action == KeyActions.Pause)
        {
            play.TogglePause();
        }
        return true;
    }

    // At the start of a work, the eyes turn to it with the body. Then the player looks where the player wants.
    private void LookAtTheWork(PersonView figure, float seconds)
    {
        var isAtWork = _camera.IsFirstPerson && figure.IsAtWork;
        _toWork = isAtWork && !_isAtWork ? SecondsToWork : _toWork - seconds;
        if (isAtWork && _toWork > 0)
        {
            _camera.Face(new(Mathf.Sin(figure.Turn), Mathf.Cos(figure.Turn)), Swing.Tilt(figure.Move));
        }
        _isAtWork = isAtWork;
    }

    private void See(Puppet puppet)
    {
        var front = _camera.Front;
        Hand = WithPet(_lead!.Work.Look(puppet.Exact, new(front.X, front.Y)), front);
        // A blow is no work: the prompt of the fight stays.
        Progress = _fight is { IsFighting: true } ? null : _stroked?.Share ?? _lead.Work.Progress();

        // To take a log is too short for a move of the camera.
        _isLong = Progress is not null && play.World.TryGet<Doing>(new(puppet.Person), out var doing) && doing.Until == 0;
        var wanted = Hand.Choices.ToList().FindIndex(choice => choice.Text == _wanted);
        _wanted = wanted < 0 ? "" : _wanted;
        Pick = wanted >= 0 ? wanted : Hand.IsSure ? 0 : -1;
        play.LedTarget = Progress is null ? Hand.Target : 0;
    }

    private void Choose(int step)
    {
        if (Hand.Choices.Count > 0)
        {
            Pick = Pick < 0 ? (step > 0 ? 0 : Hand.Choices.Count - 1) : (Pick + step + Hand.Choices.Count) % Hand.Choices.Count;
            _wanted = Hand.Choices[Pick].Text;
        }
    }

    private void Act()
    {
        if (_lead?.Puppet is not { } puppet || _rest > 0 || puppet.IsWaiting || play.Clock.IsPaused || Progress is not null)
        {
            return;
        }
        See(puppet);
        if (Pick >= 0)
        {
            if (Hand.Choices[Pick].Pet is < 0 and var pet)
            {
                BeginStroke(pet);
                return;
            }
            var act = Hand.Choices[Pick].Act;
            var stand = people.StandFor(act, Place, _camera.IsFirstPerson);
            if (stand is { } place && play.World.TryGet<Position>(new(act.Target), out var at))
            {
                // The arm of the rules is short. The rest of the way is only for the picture.
                var target = new Vector2(at.X / 1000f, at.Z / 1000f);
                stand = target + (place - target).LimitLength(LongestArm);
            }
            puppet.Do(act, stand is { } goal ? new(goal.X, goal.Y) : null);
            (_rest, _wanted) = (Rest, "");
        }
    }

    private Vector2 Wish()
    {
        var side = Mathf.Clamp(Keyboard.Axis(KeyActions.WalkRight, KeyActions.WalkLeft) + Keyboard.Arrows.X, -1, 1);
        var ahead = Mathf.Clamp(Keyboard.Axis(KeyActions.WalkAhead, KeyActions.WalkBack) - Keyboard.Arrows.Y, -1, 1);
        var front = _camera.Front;
        return ((front * ahead) + (new Vector2(-front.Y, front.X) * side)).LimitLength();
    }
}
