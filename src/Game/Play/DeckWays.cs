using Godot;
using Terra.Game.Buildings;
using Terra.Game.People;
using Terra.Play.Build;

namespace Terra.Game.Play;

/// <summary>What the body of a builder on a bridge does in this picture. It has no height when the body is on the ground again.</summary>
internal readonly record struct DeckFigure(Vector2 Place, float? High, Move Motion, Load Load, float Pace, Vector2? Face, float? Beat);

/// <summary>
/// The builders of a bridge. In the rules, a builder stands at its first cell, on the bank. The picture shows the builder
/// with the logs and the boards, so the crew of the bridge has the body until the person comes back to the bank.
/// </summary>
internal sealed class DeckWays(CityView city)
{
    // A person who brings the last piece back runs after the rules.
    private const float Speed = 3.2f;

    private readonly Dictionary<int, BridgeView> _on = [];

    // The way of a person in the rules, since the end of the work.
    private readonly Dictionary<int, List<Vector2>> _trails = [];

    // The bridge on which the player took a body.
    private readonly Dictionary<int, BridgeView> _led = [];

    /// <summary>This person is no more.</summary>
    public void Forget(int person)
    {
        _trails.Remove(person);
        _led.Remove(person);
        if (_on.Remove(person, out var bridge) && GodotObject.IsInstanceValid(bridge))
        {
            bridge.Drop(person);
        }
    }

    /// <summary>The floor below a led body that still comes back from a bridge, or null.</summary>
    public float? HighOf(int person, Vector2 at)
    {
        if (_led.TryGetValue(person, out var bridge) && GodotObject.IsInstanceValid(bridge) && bridge.Local(at).Y > 0.2f)
        {
            return bridge.StandAt(at);
        }
        _led.Remove(person);
        return null;
    }

    /// <summary>The body of this person on a bridge, or null for a person who does not build one.</summary>
    /// <param name="person">The number of the person.</param>
    /// <param name="isLed">The player has the body of this person.</param>
    /// <param name="target">The building of the work, or 0 for a person who does not hammer.</param>
    /// <param name="at">The place of the body in the last picture.</param>
    /// <param name="rules">The place in the rules.</param>
    /// <param name="waits">The person does nothing now in the rules.</param>
    /// <param name="walked">The body walked in the last picture.</param>
    /// <param name="size">The height of the body, as a part of the usual one.</param>
    /// <param name="seconds">The time since the last picture, or 0 in a pause.</param>
    public DeckFigure? Of(int person, bool isLed, int target, Vector2 at, Vector2 rules, bool waits, bool walked, float size, float seconds)
    {
        if (isLed)
        {
            if (_on.TryGetValue(person, out var left))
            {
                Forget(person);
                _led[person] = left;
            }
            return null;
        }
        if (city.Bridges.TryGetValue(target, out var bridge) && IsAtWork(bridge, rules))
        {
            if (_on.TryGetValue(person, out var other) && other != bridge && GodotObject.IsInstanceValid(other))
            {
                other.Drop(person);
            }
            _on[person] = bridge;
            _trails.Remove(person);
            bridge.Join(person, at, size);
        }
        else if (!_on.TryGetValue(person, out bridge))
        {
            return null;
        }
        else if (GodotObject.IsInstanceValid(bridge) && !(waits && IsAtWork(bridge, rules)))
        {
            bridge.Quit(person);
            Trail(person, rules);
        }
        if (!GodotObject.IsInstanceValid(bridge) || bridge.BodyOf(person) is not { } body)
        {
            if (_trails.TryGetValue(person, out var trail) && After(trail, at, rules, seconds) is { } next)
            {
                return new(next, null, Move.Walk, Load.None, seconds > 0 ? at.DistanceTo(next) / seconds : 0, next - at, null);
            }
            Forget(person);
            return null;
        }
        var made = body.At - at;
        var pace = seconds > 0 ? made.Length() / seconds : 0;
        var walks = seconds > 0 ? pace > 0.15f : walked;
        var load = body.Hands switch
        {
            DeckHands.Hold or DeckHands.Down or DeckHands.Arms or DeckHands.Lower => Load.LongInArms,
            DeckHands.Shoulder or DeckHands.Rope => Load.LongOnShoulder,
            DeckHands.Basket => Load.StoneBasket,
            DeckHands.Empty => Load.EmptyBasket,
            _ => Load.None,
        };
        var motion = walks ? Move.Walk : body.Hands switch
        {
            DeckHands.Hammer when body.Beat is not null => Move.Hammer,

            // A board lies at the feet, so the hammer comes down as a hoe does.
            DeckHands.Nail when body.Beat is not null => Move.Hoe,
            DeckHands.Down => Move.Put,
            _ => Move.Idle,
        };
        return new(body.At, bridge.StandAt(body.At), motion, load, pace, body.Face ?? (walks && pace > 0 ? made : null), walks ? null : motion == Move.Put ? 0.5f : body.Beat);
    }

    private void Trail(int person, Vector2 rules)
    {
        if (!_trails.TryGetValue(person, out var trail))
        {
            _trails[person] = trail = [];
        }
        if (trail.Count == 0 || trail[^1].DistanceTo(rules) > 0.3f)
        {
            trail.Add(rules);
        }
    }

    // The next place on the way of the rules, or null when the body is there.
    private static Vector2? After(List<Vector2> trail, Vector2 at, Vector2 rules, float seconds)
    {
        if (trail.Count == 0 || trail[^1].DistanceTo(rules) > 0.3f)
        {
            trail.Add(rules);
        }
        for (var far = Speed * seconds; far > 0 && trail.Count > 0;)
        {
            var made = Mathf.Min(far, at.DistanceTo(trail[0]));
            (at, far) = (at.MoveToward(trail[0], far), far - made);
            if (at.DistanceTo(trail[0]) < 0.001f)
            {
                trail.RemoveAt(0);
            }
        }
        return trail.Count > 0 ? at : null;
    }

    // In the rules, the builders stand at the first cell of the bridge.
    private static bool IsAtWork(BridgeView bridge, Vector2 rules) => bridge.Local(rules) is { Y: > -0.1f and < 2.1f } at && Mathf.Abs(at.X) < bridge.Half + 0.1f;
}
