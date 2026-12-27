using System.Numerics;
using Terra.Play.Life;
using Terra.Sim.Core;
using Terra.Sim.Herding;

namespace Terra.Play.Herding;

/// <summary>One animal of a wild herd in the picture. Lengths are metres.</summary>
public sealed class WildAnimal
{
    public Vector2 At { get; internal set; }

    /// <summary>The direction of its nose, with the length 1.</summary>
    public Vector2 Ahead { get; internal set; } = Vector2.UnitY;

    /// <summary>Metres in a second.</summary>
    public float Speed { get; internal set; }

    /// <summary>It goes to its place in the herd, and not to the danger or to nowhere.</summary>
    public bool Goes { get; internal set; }

    public bool Runs { get; internal set; }

    /// <summary>It stands up before it goes. The picture says when its legs are free.</summary>
    public bool MayGo { get; set; } = true;

    internal bool IsNew { get; set; } = true;

    internal Patience Patience { get; } = new();

    internal Vector2 Waits { get; set; } = new(float.NaN);
}

/// <summary>
/// The animals of one wild herd in the picture. The rules say where each one stands, and here it walks or runs there on its own
/// legs, around the trunks and the other animals. So the player sees the same animals as the hunter.
/// </summary>
public sealed class WildGroup
{
    // An animal leaves its place only when the next one is this far. Else its feet would never rest.
    private const float NearEnough = 0.3f;
    private const float FarEnough = 0.8f;

    // With a faster clock, or after a break, it catches up in about so many seconds.
    private const float CatchUp = 2.5f;

    /// <summary>One that is so far away was not in the picture, so it does not run through the land.</summary>
    private const float Lost = 45;

    /// <summary>In a longer step, it could pass through a trunk.</summary>
    private const float LongestStep = 0.05f;
    private const int MostSteps = 12;

    private readonly WildAnimal[] _animals;
    private readonly HerdKind _kind;
    private readonly List<Round> _near = [];

    public WildGroup(HerdType type)
    {
        _kind = HerdKinds.Of(type);
        _animals = [.. Enumerable.Range(0, _kind.Most).Select(_ => new WildAnimal())];
    }

    public IReadOnlyList<WildAnimal> Animals => _animals;

    /// <summary>The room of a body around its middle.</summary>
    public float Room => _kind.Wild!.IsSmall ? 0.3f : 0.75f;

    /// <summary>One picture. It leads each animal that lives to its place in the rules.</summary>
    /// <param name="herd">The herd of this tick.</param>
    /// <param name="now">This tick.</param>
    /// <param name="blend">The part of the tick that is gone, from 0 to 1.</param>
    /// <param name="solid">The trunks and rocks around.</param>
    /// <param name="seconds">The time since the last picture, with the speed of the game.</param>
    public void Move(WildHerd herd, long now, float blend, IReadOnlyList<Round> solid, float seconds)
    {
        foreach (var number in Herds.Numbers(herd))
        {
            var goal = Vector2.Lerp(Metres(Herds.Spot(herd, number, now - 1)), Metres(Herds.Spot(herd, number, now)), blend);
            Lead(number, goal, herd.IsRunning(now) && now >= herd.Since, solid, seconds);
        }
    }

    /// <summary>One animal goes to a place. The hunt also uses it, for the last steps before the spear lands.</summary>
    public void Lead(int number, Vector2 goal, bool flees, IReadOnlyList<Round> solid, float seconds)
    {
        var animal = _animals[number];
        if (animal.IsNew || Vector2.DistanceSquared(animal.At, goal) > Lost * Lost)
        {
            var turn = number * 2.1f;
            (animal.IsNew, animal.At, animal.Speed) = (false, goal, 0);
            animal.Ahead = new(MathF.Sin(turn), MathF.Cos(turn));
            return;
        }
        var steps = Math.Clamp((int)MathF.Ceiling(seconds / LongestStep), 1, MostSteps);
        for (var i = 0; i < steps && seconds > 0; i++)
        {
            Step(animal, goal, flees, solid, seconds / steps);
        }
    }

    /// <summary>The number is free again, so the next young one with it begins at its own place.</summary>
    public void Forget(int number) => _animals[number].IsNew = true;

    private void Step(WildAnimal animal, Vector2 goal, bool flees, IReadOnlyList<Round> solid, float step)
    {
        var far = Vector2.Distance(animal.At, goal);
        if (Vector2.Distance(animal.Waits, goal) < FarEnough)
        {
            // A trunk stands there. It stays beside it until the herd goes on.
            far = 0;
        }
        else if (animal.Goes && animal.Patience.Ends(far, step))
        {
            (animal.Waits, far) = (goal, 0);
        }
        var goes = far > (animal.Goes ? NearEnough : FarEnough);
        if (goes && !animal.Goes)
        {
            animal.Patience.Forget();
        }
        animal.Goes = goes;
        var (pace, run) = (_kind.Pace * World.TicksPerSecond / 1000f, _kind.Run * World.TicksPerSecond / 1000f);
        animal.Runs = goes && (flees || (animal.Runs ? far > 2 : far > 9));
        var wish = !goes || !animal.MayGo ? 0 : animal.Runs ? Math.Max(run * 1.12f, far / CatchUp) : Math.Min(pace * 1.6f, Math.Max(pace * 0.7f, far * 0.8f));
        var change = (animal.Runs || animal.Speed > pace * 2 ? 24 : 1.8f) * step;
        animal.Speed += Math.Clamp(wish - animal.Speed, -change, change);
        if (animal.Speed < 0.02f || far < 0.05f)
        {
            return;
        }
        _near.Clear();
        foreach (var thing in solid)
        {
            Add(animal.At, thing);
        }
        foreach (var other in _animals)
        {
            if (other != animal && !other.IsNew)
            {
                Add(animal.At, new(other.At, Room * 0.6f));
            }
        }
        var room = Room * (animal.Runs ? OwnGround.Slim : 0.8f);
        var way = OwnGround.Toward(animal.At, goal, room, _near) - animal.At;
        if (way.LengthSquared() < 1e-6f)
        {
            return;
        }
        animal.Ahead = Turn(animal.Ahead, Vector2.Normalize(way), step * (animal.Runs ? 7 : 2.6f));

        // It goes where its nose points, but a sharp turn makes it slow and never leads it in a circle.
        var straight = Math.Max(0.25f, Vector2.Dot(animal.Ahead, Vector2.Normalize(way)));
        var next = animal.At + (Vector2.Normalize(Vector2.Lerp(Vector2.Normalize(way), animal.Ahead, 0.6f)) * Math.Min(far, animal.Speed * straight * step));
        animal.At = OwnGround.Step(animal.At, next, room, _near);
    }

    private void Add(Vector2 at, Round thing)
    {
        const float near = 9;
        if (Vector2.DistanceSquared(thing.Middle, at) < near * near)
        {
            _near.Add(thing);
        }
    }

    private static Vector2 Turn(Vector2 from, Vector2 to, float most)
    {
        var angle = MathF.Atan2((from.X * to.Y) - (from.Y * to.X), Vector2.Dot(from, to));
        return Vector2.Normalize(Vector2.Transform(from, Matrix3x2.CreateRotation(Math.Clamp(angle, -most, most))));
    }

    private static Vector2 Metres(Position at) => new(at.X / 1000f, at.Z / 1000f);
}
