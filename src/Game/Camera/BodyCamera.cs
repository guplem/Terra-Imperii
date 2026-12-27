using Godot;
using Terra.Play.Direct;
using Plain = System.Numerics.Vector3;

namespace Terra.Game.Camera;

/// <summary>
/// The camera at a body that the player leads: behind the shoulder, or at the eyes. It flies from the camera of the
/// city to the body, and back.
/// </summary>
public sealed partial class BodyCamera(StrategyCamera city, Func<Vector3, float, float> free) : Node3D
{
    private const float FlightSeconds = 1.1f;
    /// <summary>The turn for one pixel of the mouse.</summary>
    public const float Sensitivity = 0.0024f;
    private const float Lowest = -1.2f;
    private const float Highest = 1.1f;
    private const float Shoulder = 0.6f;
    private const float Behind = 3.1f;

    // In a house, the camera looks over the walls, because the roof is open.
    private const float BehindInside = 5.5f;
    private const float LeastTiltInside = 1.02f;
    private const float SecondsToInside = 0.7f;
    private const float FaceSoft = 4;

    // During the work, the camera goes to the side, so that the body does not hide its own hands.
    private const float WorkShoulder = 1.5f;
    private const float WorkTurn = 0.5f;
    private const float WorkBehind = 2.5f;
    private const float KneeDrop = 0.5f;
    private const float SecondsToKnee = 0.6f;
    private const float KickSeconds = 0.22f;
    private const float KickTurn = 0.011f;

    private readonly Camera3D _camera = new() { Fov = 62, Near = 0.06f, Far = 9000 };
    private float _turn;
    private float _tilt;
    private float _shownTilt;
    private readonly CameraArm _arm = new();
    private float _over;
    private float _flight;
    private float _work;
    private float _kick;
    private float _down;
    private bool _isLeaving;
    private float? _goal;
    private float _goalTilt;
    private Transform3D _from = Transform3D.Identity;
    private float _fromFov;

    public BodyCamera()
        : this(null!, (_, most) => most)
    {
    }

    /// <summary>At the eyes of the body.</summary>
    public bool IsFirstPerson { get; set; }

    /// <summary>The body is on one knee, so its eyes are lower.</summary>
    public bool IsDown { get; set; }

    /// <summary>The camera is at the eyes now, so the head of the body would be in the way.</summary>
    public bool IsAtEyes => IsFirstPerson && _arm.Distance < 0.5f && !_isLeaving && _flight > 0.8f;

    public bool IsActive => _camera.Current;

    /// <summary>The turn around the vertical axis. At 0, the camera looks to the north.</summary>
    public float Turn => _turn;

    /// <summary>The direction on the ground to the front of the camera. Y is south.</summary>
    public Vector2 Front => new(-Mathf.Sin(_turn), -Mathf.Cos(_turn));

    /// <summary>The direction on the ground from the body to the camera, 1 long.</summary>
    public Vector3 Back => new(Mathf.Sin(_turn), 0, Mathf.Cos(_turn));

    /// <summary>From the eyes to the camera, in metres, without the way from and to the camera of the city.</summary>
    public float Distance => _arm.Distance;

    /// <summary>The place of the eyes of a body.</summary>
    /// <param name="feet">The place of the body.</param>
    /// <param name="tall">The height of the body.</param>
    /// <param name="afloat">From 0 for a body that stands to 1 for one that swims, with only the head over the water.</param>
    public static Vector3 EyesOf(Vector3 feet, float tall, float afloat) => feet + (Vector3.Up * tall * Mathf.Lerp(0.93f, 0.47f, afloat));

    public override void _Ready() => AddChild(_camera);

    /// <summary>Leaves the camera of the city and flies to the body.</summary>
    public void Enter()
    {
        (_from, _fromFov) = _camera.Current ? (_camera.GlobalTransform, _camera.Fov) : (city.Eye.GlobalTransform, city.Eye.Fov);
        (_turn, _tilt, _shownTilt) = (city.Pose.X, 0.22f, 0.22f);
        (_flight, _isLeaving, _work, _over, _goal, _down) = (0, false, 0, 0, null, 0);
        _arm.Restart();
        _camera.GlobalTransform = _from;
        _camera.MakeCurrent();
    }

    /// <summary>Flies back to the camera of the city.</summary>
    public void Leave()
    {
        (_from, _fromFov) = (_camera.GlobalTransform, _camera.Fov);
        (_flight, _isLeaving) = (0, true);
    }

    /// <summary>Turns softly to a direction on the ground, until the player moves the mouse. Y is south.</summary>
    /// <param name="way">The direction.</param>
    /// <param name="tilt">How far down to look, in radians, or null for no change.</param>
    public void Face(Vector2 way, float? tilt = null) => (_goal, _goalTilt) = (Mathf.Atan2(-way.X, -way.Y), tilt ?? _tilt);

    /// <summary>A small push of the head, for a blow of the own tool.</summary>
    public void Kick() => _kick = 1;

    /// <summary>Turns with the mouse, in pixels.</summary>
    public void Look(Vector2 pixels)
    {
        _goal = pixels == Vector2.Zero ? _goal : null;
        _turn = Mathf.Wrap(_turn - (pixels.X * Sensitivity), -Mathf.Pi, Mathf.Pi);
        _tilt = Mathf.Clamp(_tilt + (pixels.Y * Sensitivity), Lowest, Highest);
    }

    /// <summary>Follows the body for one picture.</summary>
    /// <param name="feet">The place of the body.</param>
    /// <param name="tall">The height of the body.</param>
    /// <param name="afloat">See `EyesOf`.</param>
    /// <param name="isInside">The camera must look into a house from above.</param>
    /// <param name="isWorking">The hands are at work.</param>
    /// <param name="seconds">The time of the picture.</param>
    public void Follow(Vector3 feet, float tall, float afloat, bool isInside, bool isWorking, float seconds)
    {
        if (!_camera.Current)
        {
            return;
        }
        _flight = Mathf.Min(1, _flight + (seconds / FlightSeconds));
        var share = Mathf.SmoothStep(0, 1, _flight);
        if (_isLeaving)
        {
            Blend(city.Eye.GlobalTransform, city.Eye.Fov, share);
            if (_flight >= 1)
            {
                city.Eye.MakeCurrent();
            }
            return;
        }
        if (_goal is { } goal)
        {
            _turn = Mathf.Wrap(Mathf.LerpAngle(_turn, goal, 1 - Mathf.Exp(-FaceSoft * seconds)), -Mathf.Pi, Mathf.Pi);
            _tilt = Mathf.Lerp(_tilt, _goalTilt, 1 - Mathf.Exp(-FaceSoft * seconds));
            _goal = Mathf.Abs(Mathf.AngleDifference(_turn, goal)) < 0.01f && Mathf.Abs(_tilt - _goalTilt) < 0.01f ? null : goal;
        }
        _over = Mathf.MoveToward(_over, isInside && !IsFirstPerson ? 1 : 0, seconds / SecondsToInside);
        var over = Mathf.SmoothStep(0, 1, _over);
        _shownTilt = Mathf.Lerp(_shownTilt, _tilt, 1 - Mathf.Exp(-22 * seconds));
        _work = Mathf.Lerp(_work, isWorking && !isInside && !IsFirstPerson ? 1 : 0, 1 - Mathf.Exp(-3.5f * seconds));
        _kick = Mathf.Max(0, _kick - (seconds / KickSeconds));
        var tilt = Mathf.Lerp(_shownTilt, Mathf.Max(_shownTilt, LeastTiltInside), over);
        var basis = Basis.FromEuler(new(-tilt - (_kick * _kick * KickTurn), _turn + (_work * WorkTurn), 0));
        var aside = Mathf.Lerp(Mathf.Lerp(Shoulder, WorkShoulder, _work), 0, over);
        var behind = Mathf.Lerp(Mathf.Lerp(Behind, WorkBehind, _work), BehindInside, over);
        _arm.Follow(
            Plainly(basis.X), Plainly(basis.Z), aside, IsFirstPerson ? 0 : behind,
            (way, most) => free(new(way.X, way.Y, way.Z), most), seconds);
        _down = Mathf.MoveToward(_down, IsDown && IsFirstPerson ? 1 : 0, seconds / SecondsToKnee);
        var knee = Vector3.Down * (KneeDrop * Mathf.SmoothStep(0, 1, _down));
        var way = new Vector3(_arm.Way.X, _arm.Way.Y, _arm.Way.Z);
        Blend(new(basis, EyesOf(feet, tall, afloat) + knee + (way * _arm.Distance)), 62, share);
    }

    private static Plain Plainly(Vector3 place) => new(place.X, place.Y, place.Z);

    private void Blend(Transform3D to, float fov, float share)
    {
        _camera.GlobalTransform = share >= 1 ? to : new(
            new Basis(_from.Basis.GetRotationQuaternion().Slerp(to.Basis.GetRotationQuaternion(), share)),
            _from.Origin.Lerp(to.Origin, share));
        _camera.Fov = Mathf.Lerp(_fromFov, fov, share);
    }
}
