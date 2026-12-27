using Terra.Play.Setup;

namespace Terra.Play.Maps;

/// <summary>One small map that the player sees now.</summary>
/// <param name="Key">Which one.</param>
/// <param name="Room">Its corner of the sheet, from 0 to 1.</param>
/// <param name="Clear">How clear it is, from 0 to 1.</param>
public readonly record struct RegionLayer<T>(T Key, Box Room, float Clear);

/// <summary>
/// The soft way from one small map to the next. In the same corner, the new one comes over the old one, so the paper stays
/// and only the mark or the paint changes. In another corner, the old one goes while the new one comes.
/// </summary>
public sealed class RegionChange<T>
    where T : class
{
    private (T Key, Box Room)? _old;
    private (T Key, Box Room)? _new;
    private float _share = 1;

    /// <summary>What the player sees, from below to above.</summary>
    public IReadOnlyList<RegionLayer<T>> Layers
    {
        get
        {
            List<RegionLayer<T>> layers = [];
            if (_share < 1 && _old is { } old)
            {
                layers.Add(new(old.Key, old.Room, _new?.Room == old.Room ? 1 : 1 - _share));
            }
            if (_new is { } now)
            {
                layers.Add(new(now.Key, now.Room, _share));
            }
            return layers;
        }
    }

    /// <summary>The one that the player sees clearly, or null.</summary>
    public T? Clear => _share >= 1 ? _new?.Key : null;

    /// <summary>Goes a step to this small map. A change that began goes to its end first, so nothing jumps.</summary>
    /// <param name="key">Null for none.</param>
    /// <param name="room">Its corner.</param>
    /// <param name="step">How much of a change happens now, from 0 to 1.</param>
    /// <returns>False when nothing changed.</returns>
    public bool Follow(T? key, Box room, float step)
    {
        if (_share >= 1)
        {
            if (Equals(_new?.Key, key))
            {
                return false;
            }
            (_old, _new, _share) = (_new, key is null ? null : (key, room), 0);
        }
        return Wait(step);
    }

    /// <summary>Goes a step in the change that began, and begins no other one. The next small map is not ready.</summary>
    /// <returns>False when nothing changed.</returns>
    public bool Wait(float step)
    {
        if (_share >= 1)
        {
            return false;
        }
        _share = MathF.Min(1, _share + step);
        return true;
    }
}
