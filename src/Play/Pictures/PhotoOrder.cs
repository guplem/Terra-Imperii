namespace Terra.Play.Pictures;

/// <summary>
/// The order in which the studio takes the photos of the buttons, one at a time. What the player looks at now comes
/// first. The photos that nobody waits for yet come last.
/// </summary>
public sealed class PhotoOrder<T>
    where T : notnull
{
    /// <summary>The moment of a photo that nobody waits for yet. It comes after all others.</summary>
    public const long Never = long.MinValue;

    private readonly Dictionary<T, (long Moment, long Number)> _waiting = [];
    private long _number;

    public int Count => _waiting.Count;

    /// <summary>A part of the screen waits for a photo.</summary>
    public bool IsAsked => _waiting.Values.Any(place => place.Moment > Never);

    /// <summary>
    /// A part of the screen shows this photo at a moment, such as the number of the frame. A page that opens again asks
    /// again, so its photos go before those of the page that the player left.
    /// </summary>
    public void Ask(T photo, long moment)
    {
        if (!_waiting.TryGetValue(photo, out var place))
        {
            _waiting[photo] = (moment, _number++);
        }
        else if (moment > place.Moment)
        {
            _waiting[photo] = (moment, place.Number);
        }
    }

    /// <summary>The next photo to take, or false when none waits. The caller removes it with <see cref="Take"/>.</summary>
    public bool TryPeek(out T photo)
    {
        photo = default!;
        if (_waiting.Count == 0)
        {
            return false;
        }
        photo = _waiting.OrderByDescending(item => item.Value.Moment).ThenBy(item => item.Value.Number).First().Key;
        return true;
    }

    public void Take(T photo) => _waiting.Remove(photo);
}
