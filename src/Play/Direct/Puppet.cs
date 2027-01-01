using System.Numerics;
using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Transport;

namespace Terra.Play.Direct;

/// <summary>
/// The body that the player leads, as the screen shows it. The rules answer some ticks later, also over a network. So
/// the body on the screen goes first, with the same walls and the same speed, and it tells the rules where it wants to
/// be. The rules have the last word: a body that they stop comes back to their place.
/// </summary>
public sealed class Puppet
{
    // A part of a tick more than needed only makes more orders.
    private const float SecondsBetweenOrders = 0.1f;

    // Metres. The rules are always a few steps behind.
    private const float MostAhead = 1.6f;
    private const float SlowFrom = 1.1f;
    private const float Near = 0.02f;

    // After this time with no progress of the rules, their place is the right one.
    private const float Patience = 0.6f;
    private const float ReturnSpeed = 5;

    // The rules pass a corner so much later than the screen, also over a network.
    private const float Corner = 1;

    // Millimetres: the place that a player who holds the key wants to reach.
    private const int Ahead = 20_000;

    private readonly World _world;
    private readonly Entity _me;
    private readonly Ways _ways = new();
    private Vector2 _rules;
    private Position? _sent;
    private float _sinceTouch = Corner;

    // Where the body was when the wheels got their place.
    private Position? _pulled;
    private Act? _next;
    private Vector2? _goal;

    // Where the body was before the last picture. At a trunk, the rounding can send it there and back by one millimetre.
    private Vector2 _earlier;
    private float _sinceOrder;
    private float _stuck;

    public Puppet(World shown, int person)
    {
        (_world, _me) = (shown, new(person));
        Place = _rules = Metres(shown.Get<Position>(_me));
    }

    public int Person => _me.Id;

    /// <summary>The place of the body on the screen, in metres. Y is south.</summary>
    public Vector2 Place { get; private set; }

    /// <summary>The wheels of the cart that this body pulls, or null. They follow the body of the screen too.</summary>
    public Position? Wheels { get; private set; }

    /// <summary>The movement of this picture, in metres of a second.</summary>
    public Vector2 Speed { get; private set; }

    /// <summary>The body on the screen is before the one of the rules.</summary>
    public bool IsAhead { get; private set; }

    /// <summary>An action waits until the rules have the body at its place.</summary>
    public bool IsWaiting => _next is not null;

    public Position Exact => new((int)MathF.Round(Place.X * 1000), (int)MathF.Round(Place.Y * 1000));

    /// <summary>Does an action as soon as the rules have the body here. A step cancels it.</summary>
    /// <param name="act">The action.</param>
    /// <param name="from">The body goes there first, straight and as near as the walls let it.</param>
    public void Do(Act act, Vector2? from = null) => (_next, _goal) = (act, from);

    /// <summary>Moves the body for one picture.</summary>
    /// <param name="way">The direction, at most 1 long, or zero.</param>
    /// <param name="seconds">The time of the picture.</param>
    /// <param name="rules">Where the rules show the body now.</param>
    /// <returns>The orders for the rules.</returns>
    public IReadOnlyList<Act> Update(Vector2 way, float seconds, Vector2 rules)
    {
        var before = Place;
        _sinceOrder += seconds;
        _stuck = Vector2.Distance(rules, _rules) > 0.001f ? 0 : _stuck + seconds;
        _rules = rules;
        List<Act> orders = [];
        if (way.LengthSquared() > 0.0001f && seconds > 0)
        {
            (_next, _goal, IsAhead) = (null, null, true);
            Step(way, seconds);
        }
        else if (_goal is { } goal && seconds > 0)
        {
            way = goal - Place;
            var rest = way.Length();
            if (rest > Near)
            {
                IsAhead = true;
                Step(way / rest, seconds, rest);
            }

            // At the place, or at a wall before it. The rules can also be late, and then the body only waits.
            _goal = rest <= Near || ((Place == before || Place == _earlier) && Vector2.Distance(Place, rules) < SlowFrom) ? null : goal;
            way = _goal is null ? Vector2.Zero : way;
        }
        else if (IsAhead && Exact == _sent && Vector2.Distance(Place, rules) < Near)
        {
            IsAhead = false;
        }
        if (IsAhead && Exact != _sent && (_sinceOrder >= SecondsBetweenOrders || way == Vector2.Zero))
        {
            (_sent, _sinceOrder) = (Exact, 0);
            orders.Add(Act.StrideTo(Exact));
        }
        if (IsAhead && _stuck > Patience && Vector2.Distance(Place, rules) > Near)
        {
            // Something that the screen does not know holds the body, such as a new wall.
            (_goal, IsAhead) = (null, false);
        }
        if (!IsAhead)
        {
            Place = Toward(Place, rules, ReturnSpeed * seconds);
            if (_next is { } act && _goal is null && Vector2.Distance(Place, rules) < Near)
            {
                (_next, _sent) = (null, null);
                orders.Add(act);
            }
        }
        _earlier = before;
        Speed = seconds > 0 ? (Place - before) / seconds : Vector2.Zero;
        Pull();
        return orders;
    }

    private void Pull()
    {
        if (Carriers.Led(_world, _me) is not { } cart)
        {
            (Wheels, _pulled) = (null, null);
            return;
        }
        var kind = _world.Get<Carrier>(cart).Kind;
        Wheels = Hitch.Behind(_world, _ways.For(kind.Travel), Wheels ?? _world.Get<Position>(cart), _pulled ?? _world.Get<Carrier>(cart).Poles, Exact, kind);
        _pulled = Exact;
    }

    private void Step(Vector2 way, float seconds, float most = 1)
    {
        var from = Exact;
        var ways = Carriers.WaysOf(_world, _ways, _me);
        var pace = Stride.Pace(_world, _ways, _me, from) / 1000f * World.TicksPerSecond;
        var brake = Math.Clamp((MostAhead - Vector2.Distance(Place, _rules)) / (MostAhead - SlowFrom), 0, 1);

        // After a long picture, the step must still be shorter than a cell.
        var goal = Place + (way * Math.Min(most, pace * brake * seconds));
        if (Turned(ways, from, way, (int)(Vector2.Distance(Place, goal) * 1000)) is { } turn)
        {
            Place = Metres(turn);
            return;
        }
        var wish = new Position((int)MathF.Round(goal.X * 1000), (int)MathF.Round(goal.Y * 1000));
        var end = _goal is { } place ? new Position((int)MathF.Round(place.X * 1000), (int)MathF.Round(place.Y * 1000)) : Far(from, way);
        var next = Stride.Slide(_world, ways, _me, from, wish, end, SwimRules.Check(_world, _me) == Refusal.None);

        // Around a corner, the rules would go straight and stay in it. So the body waits until they come around it too.
        var isTouching = Math.Abs(next.X - wish.X) > 1 || Math.Abs(next.Z - wish.Z) > 1;
        _sinceTouch = isTouching ? 0 : _sinceTouch + seconds;
        if (_sinceTouch < Corner && !Stride.ComesTo(_world, ways, _me, new((int)MathF.Round(_rules.X * 1000), (int)MathF.Round(_rules.Y * 1000)), next))
        {
            return;
        }

        // The parts of a millimetre count, or a fast screen would make the body slow.
        Place = new(next.X == wish.X ? goal.X : next.X / 1000f, next.Z == wish.Z ? goal.Y : next.Z / 1000f);
    }

    // Who wants to go to the side of the own cart walks around it, as all people do. Nobody pushes it backward.
    private Position? Turned(Ways ways, Position from, Vector2 way, int step)
    {
        if (step == 0 || Wheels is not { } wheels || Carriers.Led(_world, _me) is not { } cart)
        {
            return null;
        }
        return Hitch.Around(wheels, from, Far(from, way), step, _world.Get<Carrier>(cart).Kind.Apart, place => Stride.HasRoom(_world, ways, place));
    }

    private static Position Far(Position from, Vector2 way) => new(from.X + (int)(way.X * Ahead), from.Z + (int)(way.Y * Ahead));

    private static Vector2 Toward(Vector2 from, Vector2 to, float most) =>
        Vector2.Distance(from, to) is var apart && apart <= most ? to : from + ((to - from) * (most / apart));

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
