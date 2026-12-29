using System.Numerics;

namespace Terra.Play.Herding;

/// <summary>
/// The sheep of one sheepfold in the picture. The rules know only the middle of the flock. Here each sheep has its own
/// place around it, walks there with its own pace, and keeps out of walls, trees and water.
/// </summary>
public sealed class Herd
{
    // In metres and seconds.
    private const float Apart = 1;

    /// <summary>One that found no way passes side by side with the others.</summary>
    private const float Narrow = 0.6f;

    /// <summary>The room for a body with its neck down, between two places on the grass.</summary>
    private const float Room = 1.5f;
    private const float FastestWalk = 4.2f;
    private const float Growth = 3;
    private const float TurnSpeed = 5;
    private const float NearEnough = 0.12f;
    private const float FarEnough = 0.7f;
    private const float TrailStep = 0.6f;

    /// <summary>More than the room around a trunk, because the way can lead through one.</summary>
    private const float Reached = 1;

    /// <summary>Two points of the trail that are so near belong to one way, there and back. The later one counts.</summary>
    private const float SameWay = 0.5f;
    private const int TrailLength = 90;
    private const float LongestLag = 3.5f;

    /// <summary>A sheep that is farther away was never in the picture, so it does not walk.</summary>
    private const float Lost = 40;

    /// <summary>In a longer step, a sheep could pass through a wall.</summary>
    private const float LongestStep = 0.1f;

    private readonly Random _random;
    private readonly Sheep[] _sheep;

    // Where the middle was. The rules walked there, so it is a way with no wall in it.
    private readonly List<Vector2> _trail = [];
    private int _forgotten;
    private float _moving;
    private float _fromHome;
    private bool _leaves;

    /// <param name="count">The number of sheep.</param>
    /// <param name="number">Makes the places different in each flock, but the same in each game.</param>
    public Herd(int count, int number)
    {
        _random = new(number);
        _sheep = [.. Enumerable.Range(0, count).Select(i =>
        {
            // The turn of a sunflower: each one has the same room.
            var turn = (i * 2.4f) + number;
            return new Sheep
            {
                Place = new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * (0.85f * MathF.Sqrt(i + 0.6f)),
                Lag = LongestLag * i / count,
                Wait = Any(0, 6),
                Eats = i % 3 != 0,
            };
        })];
    }

    public IReadOnlyList<Sheep> Sheep => _sheep;

    /// <summary>Moves each sheep for a part of the time.</summary>
    /// <param name="middle">The middle of the flock in the rules, in metres.</param>
    /// <param name="pen">The yard of the sheepfold.</param>
    /// <param name="ground">The land outside the yard.</param>
    /// <param name="step">The seconds since the last picture, at the speed of the game.</param>
    public void Move(Vector2 middle, Pen pen, UsedGround ground, float step)
    {
        for (; step > LongestStep; step -= LongestStep)
        {
            MoveOnce(middle, pen, ground, LongestStep);
        }
        MoveOnce(middle, pen, ground, step);
    }

    private void MoveOnce(Vector2 middle, Pen pen, UsedGround ground, float step)
    {
        bool IsFree(Vector2 at) => pen.Covers(at) ? pen.IsFree(at) : ground.IsFree(at);
        var isNew = _trail.Count == 0;
        if (isNew || Vector2.Distance(_trail[^1], middle) > TrailStep)
        {
            if (!isNew && Vector2.Distance(_trail[^1], middle) > Lost)
            {
                _trail.Clear();
                isNew = true;
            }
            _trail.Add(middle);
            _moving = 1;
            if (_trail.Count > TrailLength)
            {
                _trail.RemoveAt(0);
                _forgotten++;
            }
        }
        _moving = MathF.Max(0, _moving - (step / 2));
        var fromHome = Vector2.Distance(middle, pen.Middle);
        if (MathF.Abs(fromHome - _fromHome) > 0.05f)
        {
            (_leaves, _fromHome) = (!isNew && fromHome > _fromHome, fromHome);
        }

        // In the morning they go with the first step of the shepherd, and not only when the middle is outside.
        var isHome = pen.Covers(middle) && !_leaves;
        for (var i = 0; i < _sheep.Length; i++)
        {
            var sheep = _sheep[i];
            sheep.From = sheep.At;
            var goal = isHome ? pen.Spot(i) : Goal(sheep, middle, IsFree);
            if (isNew || Vector2.Distance(sheep.At, goal) > Lost)
            {
                (sheep.At, sheep.Speed) = (goal, 0);
                sheep.Ahead = Turned(Vector2.UnitY, Any(0, MathF.Tau));
            }
            else if (step > 0)
            {
                Walk(sheep, goal, middle, pen, IsFree, step);
                Live(sheep, isHome, step);
            }
        }
        if (step > 0)
        {
            Part(IsFree, step);
            foreach (var sheep in _sheep)
            {
                sheep.At = ground.Beside(sheep.At, sheep.Speed * step);

                // One that cannot go forward does not run.
                var real = Vector2.Distance(sheep.At, sheep.From) / step;
                sheep.Speed = real < sheep.Speed * 0.5f ? MathF.Max(real, MathF.Min(sheep.Speed, 0.5f)) : sheep.Speed;
            }
        }
    }

    // On the way, the flock is long. On the grass, it is round.
    private Vector2 Goal(Sheep sheep, Vector2 middle, Func<Vector2, bool> isFree)
    {
        var anchor = _moving > 0 ? Behind(middle, sheep.Lag) : middle;
        for (var part = 1f; part > 0.1f; part -= 0.25f)
        {
            // Beside a wall or a tree, all go to the other side.
            for (var turn = 0; turn < 4; turn++)
            {
                var place = anchor + (Turned(sheep.Place, turn * MathF.PI / 2) * part);
                if (!IsTaken(sheep, place) && IsClear(anchor, place, isFree))
                {
                    return place;
                }
            }
        }
        return anchor;
    }

    // Another one stands there.
    private bool IsTaken(Sheep sheep, Vector2 place)
    {
        foreach (var other in _sheep)
        {
            if (other != sheep && !IsGoing(other) && Vector2.DistanceSquared(other.At, place) < Apart * Apart)
            {
                return true;
            }
        }
        return false;
    }

    private Vector2 Behind(Vector2 middle, float lag)
    {
        var (from, left) = (middle, lag);
        for (var i = _trail.Count - 1; i >= 0; i--)
        {
            var length = Vector2.Distance(from, _trail[i]);
            if (length >= left)
            {
                return Vector2.Lerp(from, _trail[i], left / MathF.Max(length, 0.001f));
            }
            (from, left) = (_trail[i], left - length);
        }
        return from;
    }

    private void Walk(Sheep sheep, Vector2 goal, Vector2 middle, Pen pen, Func<Vector2, bool> isFree, float step)
    {
        var far = Vector2.Distance(sheep.At, goal);
        sheep.Look(middle, isNear: !pen.Covers(goal) && _moving <= 0 && far < 2, step);
        sheep.Goes = sheep.Stays <= 0 && far > (sheep.Goes ? NearEnough : FarEnough) && !(far < Apart + 0.3f && !pen.Covers(goal) && IsTaken(sheep, goal));
        if (!sheep.MayGo)
        {
            sheep.Speed = 0;
            return;
        }
        var wanted = sheep.Goes ? Math.Clamp(far * 0.9f, 0.5f, FastestWalk) : 0;
        sheep.Speed += Math.Clamp(wanted - sheep.Speed, -Growth * step * 2, Growth * step);
        if (!sheep.Goes)
        {
            return;
        }
        var mustPass = isFree(sheep.At);
        bool Sees(Vector2 from, Vector2 to) => IsClear(from, to, isFree);
        var next = goal;
        if (!Sees(sheep.At, goal))
        {
            // The way of the flock is always open, also where it is too narrow for this check.
            var inYard = pen.Toward(sheep.At, goal, Sees);
            next = inYard ?? Along(sheep, middle, pen);
            mustPass = mustPass && inYard != null;
        }
        else
        {
            sheep.Point = -1;
        }
        var way = next - sheep.At;
        var length = way.Length();
        if (length < 0.01f)
        {
            return;
        }
        way /= length;
        sheep.Ahead = Toward(sheep.Ahead, way, TurnSpeed * step);
        var to = sheep.At + (way * MathF.Min(sheep.Speed * step, length));
        if (!mustPass || isFree(to))
        {
            sheep.At = to;
        }
        else
        {
            // Along the thing that is in the way.
            foreach (var turn in (float[])[0.6f, -0.6f, 1.2f, -1.2f, 1.8f, -1.8f])
            {
                var aside = sheep.At + (Turned(way, turn) * MathF.Min(sheep.Speed * step, length));
                if (isFree(aside))
                {
                    sheep.At = aside;
                    return;
                }
            }
        }
    }

    // The next point of the way that the middle of the flock took.
    private Vector2 Along(Sheep sheep, Vector2 middle, Pen pen)
    {
        var next = sheep.Point - _forgotten;
        if (sheep.Point < 0 || next < 0)
        {
            (next, var nearest) = (_trail.Count, float.MaxValue);
            for (var i = 0; i < _trail.Count; i++)
            {
                // A sheep that came out of the gate does not go back into it.
                var far = Vector2.Distance(sheep.At, _trail[i]);
                (next, nearest) = far <= nearest + SameWay && !pen.Covers(_trail[i]) ? (i, MathF.Min(far, nearest)) : (next, nearest);
            }
        }

        // Only forward: the flock often comes and goes on the same way, and then two points are near. The last one counts, or
        // the sheep runs the whole way out again while the others go home.
        for (var i = _trail.Count - 1; i >= next; i--)
        {
            if (Vector2.Distance(sheep.At, _trail[i]) < Reached)
            {
                next = i + 1;
                break;
            }
        }
        sheep.Point = next + _forgotten;
        return next < _trail.Count ? _trail[next] : middle;
    }

    // A sheep eats, looks up, and takes some steps to other grass.
    private void Live(Sheep sheep, bool isHome, float step)
    {
        sheep.Wait -= step;
        if (sheep.Goes || sheep.Wait > 0)
        {
            return;
        }
        sheep.Wait = Any(4, 12);
        sheep.Eats = Any(0, 1) < (isHome ? 0.35f : 0.75f);
        sheep.Rests = isHome && !sheep.Eats && Any(0, 1) < 0.35f;
        if (!isHome && Any(0, 1) < 0.4f)
        {
            var place = sheep.Place + (Turned(Vector2.UnitX, Any(0, MathF.Tau)) * Any(0.8f, 1.6f));
            place = Herding.Sheep.Held(place);
            sheep.Place = _sheep.All(other => other == sheep || Vector2.Distance(other.Place, place) > Room) ? place : sheep.Place;
        }
    }

    // Two that go both give way. One that stands or lies does not move, so the other one takes the whole way.
    private void Part(Func<Vector2, bool> isFree, float step)
    {
        foreach (var bothGo in (ReadOnlySpan<bool>)[true, false])
        {
            for (var i = 0; i < _sheep.Length; i++)
            {
                for (var j = 0; j < i; j++)
                {
                    var (one, other) = (_sheep[i], _sheep[j]);
                    var (way, far) = (one.At - other.At, Vector2.Distance(one.At, other.At));
                    var apart = one.Squeezes > 0 || other.Squeezes > 0 ? Narrow : Apart;
                    if (far >= apart || (IsGoing(one) && IsGoing(other)) != bothGo)
                    {
                        continue;
                    }
                    way = far < 0.01f ? Vector2.UnitX : way / far;
                    var deep = bothGo ? (apart - far) / 2 : apart - far;
                    GoAround(one, way, deep, isFree, step);
                    GoAround(other, -way, deep, isFree, step);
                }
            }
        }
    }

    private static bool IsGoing(Sheep sheep) => sheep.MayGo && sheep.Goes;

    // It goes away from the other one, and to the side where it looks.
    private static void GoAround(Sheep sheep, Vector2 away, float deep, Func<Vector2, bool> isFree, float step)
    {
        if (!IsGoing(sheep))
        {
            return;
        }
        var side = new Vector2(-away.Y, away.X);
        side *= Vector2.Dot(side, sheep.Ahead) < 0 ? -1 : 1;
        var most = (0.8f + sheep.Speed) * step;
        var back = away * MathF.Min(deep, most);
        foreach (var to in (ReadOnlySpan<Vector2>)[back + (side * sheep.Speed * step * 0.7f), back, side * most])
        {
            if (isFree(sheep.At + to))
            {
                sheep.At += to;
                return;
            }
        }
    }

    private static bool IsClear(Vector2 from, Vector2 to, Func<Vector2, bool> isFree)
    {
        // The way of the flock can be narrow, and a sheep there must see the way out of it.
        var isOut = isFree(from);
        var steps = (int)MathF.Ceiling(Vector2.Distance(from, to) / 0.35f);
        for (var i = 1; i <= steps; i++)
        {
            var free = isFree(Vector2.Lerp(from, to, (float)i / steps));
            if (!free && (isOut || i > 3))
            {
                return false;
            }
            isOut |= free;
        }
        return isOut;
    }

    private static Vector2 Toward(Vector2 from, Vector2 to, float most)
    {
        var turn = MathF.Atan2((from.X * to.Y) - (from.Y * to.X), Vector2.Dot(from, to));
        return Turned(from, Math.Clamp(turn, -most, most));
    }

    private static Vector2 Turned(Vector2 way, float turn) => Vector2.Transform(way, Matrix3x2.CreateRotation(turn));

    private float Any(float low, float high) => low + (_random.NextSingle() * (high - low));
}
