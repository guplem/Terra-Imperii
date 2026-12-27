using System.Numerics;

namespace Terra.Play.Life;

/// <summary>A round thing on the ground that nobody can walk through: a trunk, a rock or another animal. In metres.</summary>
public readonly record struct Round(Vector2 Middle, float Radius);

/// <summary>
/// Keeps each animal on its own ground, so that none stands in another one or in a trunk. `room` is the radius of the
/// animal that asks. X is east and Y is south.
/// </summary>
public static class OwnGround
{
    /// <summary>An animal that runs looks along its way, so it needs only this part of its room.</summary>
    public const float Slim = 0.45f;

    private const int Tries = 40;

    // An animal looks this far for a thing in its way.
    private const float Ahead = 4;

    // It passes a thing with this much air, so that it does not rub along it.
    private const float Air = 1.15f;

    /// <summary>The first random place where the animal touches nothing, or null.</summary>
    public static Vector2? Find(Func<Vector2> any, float room, IReadOnlyList<Round> taken)
    {
        for (var i = 0; i < Tries; i++)
        {
            var place = any();
            if (IsFree(place, room, taken))
            {
                return place;
            }
        }
        return null;
    }

    /// <summary>Where to walk now to come to the goal: the goal itself, or a point beside the first thing in the way.</summary>
    public static Vector2 Toward(Vector2 from, Vector2 goal, float room, IReadOnlyList<Round> taken)
    {
        var way = goal - from;
        var far = way.Length();
        if (far < 1e-3f)
        {
            return goal;
        }
        way /= far;
        var side = new Vector2(-way.Y, way.X);
        var (nearest, next) = (Math.Min(far, Ahead), goal);
        foreach (var round in taken)
        {
            var to = round.Middle - from;
            var (ahead, aside, apart) = (Vector2.Dot(to, way), Vector2.Dot(to, side), round.Radius + room);
            if (ahead <= 0 || ahead - apart > nearest || MathF.Abs(aside) >= apart || Vector2.Distance(round.Middle, goal) < apart)
            {
                continue;
            }

            // On the shorter side. For a thing exactly ahead, everybody goes to the same side, so two animals pass each other.
            nearest = ahead - apart;
            next = round.Middle + (side * (aside > 0 ? -apart : apart) * Air);
        }
        return next;
    }

    /// <summary>The end of a step: the wish, moved out of all things. When there is no way out, the animal stays.</summary>
    public static Vector2 Step(Vector2 from, Vector2 wish, float room, IReadOnlyList<Round> taken)
    {
        var at = wish;
        for (var i = 0; i < 4; i++)
        {
            var isFree = true;
            foreach (var round in taken)
            {
                var (away, apart) = (at - round.Middle, round.Radius + room);
                if (away.LengthSquared() < apart * apart)
                {
                    at = round.Middle + ((away.LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(away)) * (apart + 0.001f));
                    isFree = false;
                }
            }
            if (isFree)
            {
                return at;
            }
        }
        return IsFree(from, room, taken) ? from : at;
    }

    private static bool IsFree(Vector2 at, float room, IReadOnlyList<Round> taken)
    {
        foreach (var round in taken)
        {
            if (Vector2.DistanceSquared(at, round.Middle) < (round.Radius + room) * (round.Radius + room))
            {
                return false;
            }
        }
        return true;
    }
}
