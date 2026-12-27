using System.Numerics;

namespace Terra.Play.Details;

/// <summary>
/// Knows which copies of a group are in the picture, because the card draws each copy that it gets. A new choice gives the
/// card all numbers of the group again. So a choice keeps some room around the picture, and it stays until the camera
/// used up this room.
/// </summary>
public sealed class SeenCopies
{
    /// <summary>The space around the picture, in metres, where a copy already counts as seen.</summary>
    private const float Room = 2;

    // The last number is -1, so one product with a side gives the distance to it.
    private readonly Vector4[] _middles;
    private readonly Vector2[] _halves;
    private readonly bool[] _seen;
    private readonly Vector3 _middle;
    private readonly float _reach;

    // True or false when all copies have the same answer.
    private bool? _all = false;

    /// <param name="middles">The middle of each copy.</param>
    /// <param name="halves">Half of the width and half of the height of each copy. It can turn, so it is an upright cylinder.</param>
    public SeenCopies(Vector3[] middles, Vector2[] halves)
    {
        (_middles, _halves, _seen) = ([.. middles.Select(middle => new Vector4(middle, -1))], halves, new bool[middles.Length]);
        (_middle, _reach) = DetailGroup.Around(middles);
        _reach += halves.Max(half => half.Length());
    }

    public bool this[int copy] => _seen[copy];

    /// <summary>The whole group is outside the picture.</summary>
    public bool IsNone => _all == false;

    /// <summary>
    /// Looks at the sides of the picture, or of the space of the shadows. It returns true when another copy is seen now.
    /// A group beyond `farthest` stays whole.
    /// </summary>
    public bool Follow(ReadOnlySpan<Vector4> planes, Vector3 eye, float farthest)
    {
        var (middle, away) = (new Vector4(_middle, -1), float.MinValue);
        foreach (var plane in planes)
        {
            away = MathF.Max(away, Vector4.Dot(plane, middle));
        }
        if (away > _reach + Room)
        {
            return SetAll(false);
        }
        if (away < -_reach || Vector3.Distance(eye, _middle) - _reach > farthest)
        {
            return SetAll(true);
        }
        Span<Vector2> slopes = stackalloc Vector2[planes.Length];
        for (var i = 0; i < planes.Length; i++)
        {
            slopes[i] = new(new Vector2(planes[i].X, planes[i].Z).Length(), MathF.Abs(planes[i].Y));
        }
        if (!IsOld(planes, slopes))
        {
            return false;
        }
        _all = null;
        var isNew = false;
        for (var i = 0; i < _seen.Length; i++)
        {
            var seen = IsIn(planes, slopes, i, Room);
            isNew |= seen != _seen[i];
            _seen[i] = seen;
        }
        return isNew;
    }

    // A copy came into the picture, or the card draws one that is far outside.
    private bool IsOld(ReadOnlySpan<Vector4> planes, ReadOnlySpan<Vector2> slopes)
    {
        for (var i = 0; i < _seen.Length; i++)
        {
            if (IsIn(planes, slopes, i, _seen[i] ? 3 * Room : 0) != _seen[i])
            {
                return true;
            }
        }
        return false;
    }

    private bool SetAll(bool seen)
    {
        if (_all == seen)
        {
            return false;
        }
        _all = seen;
        Array.Fill(_seen, seen);
        return true;
    }

    // A part of the cylinder of a copy is nearer to the space than this room. This runs for 20,000 copies in each picture,
    // so it stops at the first side that has the whole copy behind it.
    private bool IsIn(ReadOnlySpan<Vector4> planes, ReadOnlySpan<Vector2> slopes, int copy, float room)
    {
        var (middle, half) = (_middles[copy], _halves[copy]);
        for (var i = 0; i < planes.Length; i++)
        {
            if (Vector4.Dot(planes[i], middle) - Vector2.Dot(slopes[i], half) >= room)
            {
                return false;
            }
        }
        return true;
    }
}
