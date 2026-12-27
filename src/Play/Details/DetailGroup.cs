using System.Numerics;

namespace Terra.Play.Details;

/// <summary>
/// What a copy of a thing shows. `Before` is the detail that goes away, or -1 when the copy does not change.
/// `Since` is the time when the change began.
/// </summary>
public readonly record struct Detail(int Now, int Before = -1, float Since = 0)
{
    public bool Changes => Before >= 0;
}

/// <summary>
/// Chooses the detail of many copies that stand together, such as the trees of one tile. Each copy changes at its own
/// distance, so no tile jumps as one block. A change takes a moment, so a fast camera also shows it softly.
/// </summary>
public sealed class DetailGroup
{
    /// <summary>A change takes this time. The shaders use the same number: see `Land/change.gdshaderinc`.</summary>
    public const float Seconds = 0.4f;

    /// <summary>A copy changes only when it is past a limit by this part, so nothing goes back and forth.</summary>
    public const float Margin = 0.03f;

    private readonly Vector3[] _places;
    private readonly float[] _limits;
    private readonly Detail[] _shown;
    private readonly Vector3 _middle;
    private readonly float _reach;
    private bool _isFirst = true;
    private Dictionary<Vector3, Detail>? _known;
    private int _changing;

    // All copies have a detail between these two when nothing changes.
    private int _least;
    private int _most;

    /// <param name="places">The place of each copy.</param>
    /// <param name="limits">The distances where the detail changes, from near to far. There is one detail more than limits.</param>
    public DetailGroup(Vector3[] places, float[] limits)
    {
        (_places, _limits, _shown) = (places, limits, new Detail[places.Length]);
        (_middle, _reach) = Around(places);
    }

    public ReadOnlySpan<Detail> Shown => _shown;

    /// <summary>The detail of all copies, or null when they have several or when one changes now.</summary>
    public int? Only => !_isFirst && _changing == 0 && _least == _most ? _least : null;

    /// <summary>The eye can move this far, in metres, and no copy changes. It is 0 when somebody must look each time.</summary>
    public float Still { get; private set; }

    /// <summary>The number of the copy at a place, or -1.</summary>
    public int IndexOf(Vector3 place) => Array.IndexOf(_places, place);

    /// <summary>The detail that the copy at a place shows now, or null when no copy is there or nobody looked yet.</summary>
    public int? At(Vector3 place) => !_isFirst && IndexOf(place) is >= 0 and var copy ? _shown[copy].Now : null;

    /// <summary>
    /// Takes the place of an older group, before the first look. A copy at the same place goes on with its detail and with
    /// its change, so a tree that falls does not end the changes of all trees around it.
    /// </summary>
    public void Keep(DetailGroup old)
    {
        if (!old._isFirst)
        {
            _known = [];
            for (var i = 0; i < old._places.Length; i++)
            {
                _known[old._places[i]] = old._shown[i];
            }
        }
    }

    /// <summary>
    /// Looks from the eye. It returns true when the detail of a copy began or ended a change. With a `reach` of 0.5, each
    /// detail changes at half of its usual distance.
    /// </summary>
    public bool Follow(Vector3 eye, float now, float reach = 1)
    {
        float Away(Vector3 place) => Vector3.Distance(eye, place) / reach;
        var middle = Away(_middle);
        if (_isFirst)
        {
            _isFirst = false;
            for (var i = 0; i < _places.Length; i++)
            {
                _shown[i] = _known?.TryGetValue(_places[i], out var shown) == true ? shown : new(Nearest(Away(_places[i])));
            }
            _known = null;
            Count();
            Still = Free(middle, reach);
            return true;
        }

        // Most groups are far from all limits, so they need no look at each copy.
        Still = Free(middle, reach);
        if (Still > 0)
        {
            return false;
        }
        var isNew = false;
        for (var i = 0; i < _places.Length; i++)
        {
            var shown = _shown[i];
            if (shown.Changes)
            {
                if (now - shown.Since < Seconds)
                {
                    continue;
                }
                (_shown[i], isNew) = (shown = new(shown.Now), true);
            }
            var next = Next(shown.Now, Away(_places[i]));
            if (next != shown.Now)
            {
                (_shown[i], isNew) = (new(next, shown.Now, now), true);
            }
        }
        if (isNew)
        {
            Count();
            Still = Free(middle, reach);
        }
        return isNew;
    }

    // The way from the group to the next limit on both sides, in metres.
    private float Free(float middle, float reach)
    {
        if (Only is not { } detail)
        {
            return 0;
        }
        var near = detail == 0 ? float.NegativeInfinity : _limits[detail - 1] * (1 - Margin);
        var far = detail == _limits.Length ? float.PositiveInfinity : _limits[detail] * (1 + Margin);
        return Math.Max((Math.Min(middle - near, far - middle) * reach) - _reach, 0);
    }

    /// <summary>The middle of some places, and a distance from it that has all of them.</summary>
    internal static (Vector3 Middle, float Reach) Around(Vector3[] places)
    {
        var (low, high) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var place in places)
        {
            (low, high) = (Vector3.Min(low, place), Vector3.Max(high, place));
        }
        return ((low + high) / 2, Vector3.Distance(low, high) / 2);
    }

    private void Count()
    {
        (_changing, _least, _most) = (0, int.MaxValue, 0);
        foreach (var shown in _shown)
        {
            _changing += shown.Changes ? 1 : 0;
            (_least, _most) = (Math.Min(_least, shown.Now), Math.Max(_most, shown.Now));
        }
    }

    private int Nearest(float distance)
    {
        var detail = 0;
        while (detail < _limits.Length && distance > _limits[detail])
        {
            detail++;
        }
        return detail;
    }

    private int Next(int detail, float distance)
    {
        while (detail < _limits.Length && distance > _limits[detail] * (1 + Margin))
        {
            detail++;
        }
        while (detail > 0 && distance < _limits[detail - 1] * (1 - Margin))
        {
            detail--;
        }
        return detail;
    }
}
