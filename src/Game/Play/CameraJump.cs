using Godot;
using Terra.Play.Direct;

namespace Terra.Game.Camera;

/// <summary>What the controls of the play need from the camera: a quick jump, and a push from the edge of the screen.</summary>
public sealed partial class StrategyCamera
{
    /// <summary>The place that the camera looks at, in metres. Y is south.</summary>
    public Vector2 Target => _focus;

    /// <summary>The turn, the tilt and the distance, to see that the player moved the camera.</summary>
    public Vector3 Pose => Angles;

    /// <summary>Goes to a place, softly. It keeps the angle and the distance.</summary>
    public void GoTo(Vector2 place)
    {
        (IsFollowing, _flight) = (false, null);
        _focus = Inside(place);
    }

    private readonly Glide _glide = new();

    /// <summary>The camera goes with people. Each movement of the camera to another place ends it, and the zoom and the turn do not.</summary>
    public bool IsFollowing { get; private set; }

    public void StartFollowing()
    {
        (IsFollowing, _flight) = (true, null);
        _glide.Begin(new(_shownFocus.X, _shownFocus.Z), new(_focus.X, _focus.Y));
    }

    public void StopFollowing() => IsFollowing = false;

    /// <summary>The people of <see cref="StartFollowing"/> are here in this picture, in metres.</summary>
    /// <param name="isOther">One of them is gone, so their middle did not walk there.</param>
    public void Follow(Vector3 place, bool isOther, float seconds)
    {
        _focus = Inside(new(place.X, place.Z));
        if (isOther)
        {
            _glide.Move(new(_focus.X, _focus.Y));
        }
        var shown = _glide.Follow(new(_focus.X, _focus.Y), seconds);
        var blend = 1 - Mathf.Exp(-Snap * seconds);

        // On a bridge or a floor, the feet are over the ground.
        var high = Focus.Y + Mathf.Max(0, place.Y - land.SurfaceAt(_focus.X, _focus.Y));
        _shownFocus = new(shown.X, Mathf.Lerp(_shownFocus.Y, high, blend), shown.Y);
        _shownView = _shownView.Lerp(Angles, blend);
        Place();
    }

    private Vector2 Inside(Vector2 place) => place.Clamp(Vector2.Zero, Vector2.One * land.MapSize);

    /// <summary>The camera itself. Another camera can take its place for some time.</summary>
    public Camera3D Eye => _camera;

    /// <summary>Goes to a place at once, while nobody looks through this camera.</summary>
    public void Jump(Vector2 place)
    {
        GoTo(place);
        (_shownFocus, _shownView) = (Focus, Angles);
        Place();
    }

    /// <summary>Moves over the ground as the keys do. X is to the right and Y is to the back.</summary>
    public void Push(Vector2 way, float seconds)
    {
        var move = new Vector3(way.X, 0, way.Y).Rotated(Vector3.Up, _turn) * _zoom * 0.9f * seconds;
        GoTo(_focus + new Vector2(move.X, move.Z));
    }
}
