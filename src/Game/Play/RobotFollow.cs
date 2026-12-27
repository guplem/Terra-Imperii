using Godot;

namespace Terra.Game.Play;

/// <summary>What the robot sees while the camera follows a person.</summary>
internal sealed partial class Robot
{
    // A person of 1.7 m stays far inside this, so nobody sees the distance.
    private const float MostBeside = 0.6f;

    private float _beside;
    private float _walked;
    private Vector2? _lastPlace;

    // The camera comes to the person in the first moment. So a script waits a second and then says `watch`.
    private void WatchFollowed()
    {
        if (play.Following.Things is not [var person, ..] || shown(person) is not { } feet)
        {
            _lastPlace = null;
            return;
        }
        var place = new Vector2(feet.X, feet.Z);
        var seen = play.Camera.Shown;
        _beside = Mathf.Max(_beside, place.DistanceTo(new(seen.X, seen.Z)));
        _walked += _lastPlace is { } last ? place.DistanceTo(last) : 0;
        _lastPlace = place;
    }

    // `followed` or `followed:0`, `middle` for a person who stayed there since `watch`, and `walked:20` in metres.
    private bool? Followed(string[] parts, int number) => parts[0] switch
    {
        "followed" => play.Following.IsOn == (number != 0) && play.Camera.IsFollowing == (number != 0),
        "middle" => Tell(_beside) < MostBeside,
        "walked" => _walked >= number,
        _ => null,
    };

    private static float Tell(float beside)
    {
        GD.Print($"ROBOT   the person was {beside:F2} m from the middle at most");
        return beside;
    }
}
