using Godot;
using Terra.Game.Interface;
using Terra.Play.Cities;

namespace Terra.Game.Play;

/// <summary>What the robot sees of the notices, and while the camera follows a person.</summary>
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

        // So many rows of the list are about this, and with 0 none.
        "notice" => NoticeRows(parts[1]).Count is var rows && (number == 0 ? rows == 0 : rows >= number),

        // The selected one is the thing of this row, and the row says the name of the city: `row:MessengerWaits:1`.
        "row" => NoticeRows(parts[1]).ElementAtOrDefault(number)?.Notice is { } notice && play.Selection.Items is [var only] && only == notice.Target
            && notice.Line.Contains(play.World.CityName(only), StringComparison.Ordinal),
        _ => null,
    };

    private IReadOnlyList<NoticePlate> NoticeRows(string kind) =>
        GetParent().FindChildren("*", owned: false).OfType<NoticeStack>().FirstOrDefault(stack => stack.IsVisibleInTree())?.PlatesOf(kind) ?? [];

    // A row, or a mark of the first row of a kind: `notice:NoHome:1`, `close:NoHome` or `pin:FamilyCame`. Else null.
    private Vector2? NoticePlace(string text) => text.Split(':') switch
    {
        ["notice", var kind, .. var place] => NoticeRows(kind).ElementAtOrDefault(place is [var row] ? (int)Number(row) : 0)?.GetGlobalRect().GetCenter()
            ?? throw new InvalidOperationException($"No row says {kind}."),
        ["close", var kind] => FirstRow(kind).RemoveAt,
        ["pin", var kind] => FirstRow(kind).PinAt ?? throw new InvalidOperationException($"The row {kind} has no pin."),
        _ => null,
    };

    private NoticePlate FirstRow(string kind) => NoticeRows(kind) is [var first, ..] ? first : throw new InvalidOperationException($"No row says {kind}.");

    private static float Tell(float beside)
    {
        GD.Print($"ROBOT   the person was {beside:F2} m from the middle at most");
        return beside;
    }
}
