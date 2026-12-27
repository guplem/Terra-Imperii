using System.Globalization;
using Godot;
using Terra.Game.Curtains;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Keys;
using Terra.Play.Sight;

namespace Terra.Game.Camera;

/// <summary>What the camera looks at: a place in metres, the distance to it, and two angles in radians.</summary>
public readonly record struct CameraView(float X, float Z, float Zoom, float Turn, float Tilt)
{
    /// <summary>Reads "x,z,zoom,turn,tilt", with the angles in degrees.</summary>
    public static CameraView Parse(string text)
    {
        var parts = text.Split(',').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return parts.Length == 5
            ? new(parts[0], parts[1], parts[2], Mathf.DegToRad(parts[3]), Mathf.DegToRad(parts[4]))
            : throw new FormatException("A view needs five numbers: x,z,zoom,turn,tilt.");
    }

    /// <summary>The view of a save, or null when it is empty or not possible. The file can come from another person.</summary>
    public static CameraView? Saved(string text, float mapSize)
    {
        var numbers = text.Split(',').Select(part => float.TryParse(part, CultureInfo.InvariantCulture, out var number) ? number : float.NaN).ToArray();
        return numbers is [var x, var z, var zoom, var turn, var tilt] && numbers.All(float.IsFinite)
            && x >= 0 && x <= mapSize && z >= 0 && z <= mapSize && zoom is >= StrategyCamera.NearestZoom and <= StrategyCamera.FarthestZoom
            && Math.Abs(turn) < 1_000_000 && tilt is >= 0 and <= 90
            ? new(x, z, zoom, Mathf.DegToRad(turn), Mathf.DegToRad(tilt))
            : null;
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{X:F2},{Z:F2},{Zoom:F2},{Mathf.RadToDeg(Turn):F2},{Mathf.RadToDeg(Tilt):F2}");
}

/// <summary>
/// The camera of the strategy view. WASD or the arrows move it, Q and E turn it, the wheel or two fingers on a trackpad zoom,
/// and the middle button turns and tilts it.
/// </summary>
public sealed partial class StrategyCamera(LandView land, CameraView start) : Node3D
{
    internal const float NearestZoom = Zoom.Nearest;
    internal const float FarthestZoom = Zoom.Farthest;
    private const float Snap = 14f;

    /// <summary>The camera is over the ground at this many places between it and its focus.</summary>
    private const int Samples = 8;

    /// <summary>The camera never goes nearer to the ground than this.</summary>
    private const float EyeHeight = 1.6f;

    /// <summary>False while the letters mean something else, such as the buildings of a menu. The arrows always work.</summary>
    public bool HasLetters { get; set; } = true;

    /// <summary>
    /// The game leads the camera, such as in the start menu or on a trip. Then no key and no wheel moves it. The player has it back
    /// after <see cref="FlyTo"/>, and in a new city, which has a new camera.
    /// </summary>
    public bool IsLed { get; private set; }

    /// <summary>The game flies to the view of the player. Each movement of the player ends it.</summary>
    public bool IsFlying => _flight is not null;

    private (CameraView From, CameraView To, double Seconds, double Passed)? _flight;

    private readonly Camera3D _camera = new() { Fov = 42, Near = 0.2f, Far = 9000 };
    private Vector2 _focus = new(start.X, start.Z);
    private float _zoom = start.Zoom;
    private float _turn = start.Turn;
    private float _tilt = start.Tilt;
    private Vector3 _shownFocus;
    private Vector3 _shownView;

    /// <summary>What the picture shows now. It follows <see cref="View"/> a little later.</summary>
    internal CameraView Shown => new(_shownFocus.X, _shownFocus.Z, Mathf.Exp(_shownView.Z), _shownView.X, _shownView.Y);

    /// <summary>Where the player looks now.</summary>
    public CameraView View => new(_focus.X, _focus.Y, _zoom, _turn, _tilt);

    private Vector3 Angles => new(_turn, Mathf.Max(_tilt, LowestTilt(_zoom)), Mathf.Log(_zoom));

    private Vector3 Focus => new(_focus.X, land.SurfaceAt(_focus.X, _focus.Y) + Mathf.Min(EyeHeight, 20 / _zoom), _focus.Y);

    public override void _Ready()
    {
        AddChild(_camera);
        (_shownFocus, _shownView) = (Focus, Angles);
        Place();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Another camera shows the picture when the player leads a body. Then no gesture may change this one.
        if (IsLed || !_camera.Current)
        {
            return;
        }
        if (IsFlying && @event is InputEventGesture
            or InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.Middle })
        {
            _flight = null;
        }
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }:
                _zoom = Zoom.Scroll(_zoom, -1);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }:
                _zoom = Zoom.Scroll(_zoom, 1);
                break;
            // A Mac sends these for a trackpad, and no wheel.
            case InputEventPanGesture pan:
                _zoom = Zoom.Scroll(_zoom, pan.Delta.Y);
                break;
            case InputEventMagnifyGesture pinch:
                _zoom = Zoom.Pinch(_zoom, pinch.Factor);
                break;
            case InputEventMouseMotion motion when (motion.ButtonMask & MouseButtonMask.Middle) != 0:
                _turn -= motion.Relative.X * 0.005f;
                _tilt = Mathf.Clamp(Mathf.Max(_tilt, LowestTilt(_zoom)) + (motion.Relative.Y * 0.004f), LowestTilt(_zoom), 1.45f);
                break;
        }
    }

    public override void _Process(double delta)
    {
        if (!_camera.Current)
        {
            return;
        }
        var step = (float)delta;
        if (!IsLed)
        {
            Steer(step);
        }
        if (IsFlying)
        {
            Fly(delta);
            return;
        }
        if (IsFollowing)
        {
            // The people do not have their new place yet, so the picture waits for `Follow`.
            return;
        }
        var blend = 1 - Mathf.Exp(-Snap * step);
        _shownFocus = _shownFocus.Lerp(Focus, blend);
        _shownView = _shownView.Lerp(Angles, blend);
        Place();
    }

    // Asks for the keys that are down, so no menu can keep them away.
    private void Steer(float step)
    {
        if (Passage.IsBusy)
        {
            // The city opens at the place that the player left.
            return;
        }
        var letters = HasLetters ? 1 : 0;
        var side = Mathf.Clamp((letters * Keyboard.Axis(KeyActions.CameraRight, KeyActions.CameraLeft)) + Keyboard.Arrows.X, -1, 1);
        var back = Mathf.Clamp((letters * Keyboard.Axis(KeyActions.CameraBack, KeyActions.CameraAhead)) + Keyboard.Arrows.Y, -1, 1);
        var turn = letters * Keyboard.Axis(KeyActions.TurnRight, KeyActions.TurnLeft) * 1.8f * step;
        if (turn != 0 || side != 0 || back != 0)
        {
            _flight = null;
        }
        _turn += turn;
        var move = new Vector3(side, 0, back).Rotated(Vector3.Up, _turn) * _zoom * 0.9f * step;
        if (move != Vector3.Zero)
        {
            GoTo(_focus + new Vector2(move.X, move.Z));
        }
    }

    /// <summary>The game goes to a view, softly, and takes the camera from the player.</summary>
    public void Lead(CameraView view)
    {
        IsLed = true;
        Show(view);
    }

    /// <summary>
    /// Gives the camera back to the player with one calm curve to a view. It begins at the view of this picture, and not at
    /// the one that the camera still follows.
    /// </summary>
    public void FlyTo(CameraView view, double seconds)
    {
        IsLed = false;
        var now = Shown;
        _flight = (now with { Turn = view.Turn + Mathf.AngleDifference(view.Turn, now.Turn) }, view, seconds, 0);
    }

    private void Fly(double delta)
    {
        var (first, to, seconds, passed) = _flight!.Value;
        passed += delta;
        var share = (float)Mathf.Clamp(passed / seconds, 0, 1);
        share = share * share * share * ((share * ((share * 6) - 15)) + 10);
        Show(new(
            Mathf.Lerp(first.X, to.X, share),
            Mathf.Lerp(first.Z, to.Z, share),
            Mathf.Exp(Mathf.Lerp(Mathf.Log(first.Zoom), Mathf.Log(to.Zoom), share)),
            Mathf.Lerp(first.Turn, to.Turn, share),
            Mathf.Lerp(first.Tilt, to.Tilt, share)));
        (_shownFocus, _shownView) = (Focus, Angles);
        Place();
        _flight = passed < seconds ? (first, to, seconds, passed) : null;
    }

    /// <summary>Goes to a view, softly.</summary>
    public void Show(CameraView view)
    {
        (IsFollowing, _flight) = (false, null);
        (_focus, _zoom, _turn, _tilt) = (new(view.X, view.Z), view.Zoom, view.Turn, view.Tilt);
    }

    /// <summary>Goes to a view with no way to it.</summary>
    public void ShowAtOnce(CameraView view)
    {
        Show(view);
        (_shownFocus, _shownView) = (Focus, Angles);
        Place();
    }

    // From far, a flat view only shows the side of the nearest hill.
    private static float LowestTilt(float zoom) => Mathf.Lerp(0.02f, 0.35f, Mathf.Clamp(Mathf.Log(zoom / 4) / Mathf.Log(300f / 4), 0, 1));

    private void Place()
    {
        var direction = Basis.FromEuler(new Vector3(-_shownView.Y, _shownView.X, 0)).Z;
        var eye = _shownFocus + (direction * Mathf.Exp(_shownView.Z));
        for (var i = 1; i <= Samples; i++)
        {
            var place = _shownFocus.Lerp(eye, (float)i / Samples);
            eye.Y = Mathf.Max(eye.Y, land.SurfaceAt(place.X, place.Z) + EyeHeight);
        }
        _camera.Position = eye;
        _camera.LookAt(_shownFocus);
    }
}
