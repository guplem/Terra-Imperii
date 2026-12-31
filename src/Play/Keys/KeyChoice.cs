namespace Terra.Play.Keys;

/// <summary>What changes when an action gets a key.</summary>
/// <param name="Come">These get the new key: the action, and all that must go with it.</param>
/// <param name="Go">These had the new key, and get the old one.</param>
public sealed record KeySwap(IReadOnlyList<KeyAction> Come, IReadOnlyList<KeyAction> Go);

/// <summary>The keys that the player chose. No two actions that work at the same moment ever share one.</summary>
public sealed class KeyChoice
{
    private readonly IReadOnlyDictionary<KeyAction, string> _changed;

    private KeyChoice(IReadOnlyDictionary<KeyAction, string> changed) => _changed = changed;

    /// <summary>
    /// The keys of the text of each action that has another key now, because a new version put two of them in one place: what
    /// could not keep the key of the player, and what had to move for it. The game must say it.
    /// </summary>
    public IReadOnlyList<string> Lost { get; private init; } = [];

    public static KeyChoice Default { get; } = new(new Dictionary<KeyAction, string>());

    public bool IsDefault => _changed.Count == 0;

    public string this[KeyAction action] => _changed.GetValueOrDefault(action, action.Key);

    /// <summary>What this key does at this moment, or null.</summary>
    public KeyAction? At(string key, KeyTime now) => KeyActions.All.FirstOrDefault(action => (action.At & now) != 0 && this[action] == key);

    /// <summary>
    /// Who must change when the action gets this key. An action that loses the key gets the old one. There it can meet
    /// others that had the old key too, and then these also change.
    /// </summary>
    public KeySwap Swap(KeyAction action, string key)
    {
        var old = this[action];
        List<KeyAction> come = [action];
        List<KeyAction> go = [];
        if (old == key)
        {
            return new(come, go);
        }
        bool Grow(List<KeyAction> these, string from, List<KeyAction> others)
        {
            KeyAction[] more = [.. KeyActions.All.Where(next => this[next] == from && !these.Contains(next) && others.Any(next.Meets))];
            these.AddRange(more);
            return more.Length > 0;
        }
        while (Grow(go, key, come) | Grow(come, old, go))
        {
        }
        return new(come, go);
    }

    /// <summary>The action gets this key, and the others swap when they must.</summary>
    public KeyChoice With(KeyAction action, string key)
    {
        var (old, swap) = (this[action], Swap(action, key));
        var all = KeyActions.All.ToDictionary(item => item, item => this[item]);
        foreach (var next in swap.Go)
        {
            all[next] = old;
        }
        foreach (var next in swap.Come)
        {
            all[next] = key;
        }
        return Of(all);
    }

    /// <summary>
    /// A key that is missing or broken gives the default. When a new version has another action on a key of the player, both swap,
    /// so the player keeps the choice. A cell of the menu takes the key that one of its buildings had before.
    /// </summary>
    public static KeyChoice Read(Func<string, string> value)
    {
        string Free(string name) => value(name) is var key && KeyNames.IsFree(key) ? key : "";
        var wanted = KeyActions.All
            .Select(action => (Action: action, Key: KeyActions.Before(action).Select(old => Free(old.Name)).Prepend(Free(action.Name)).FirstOrDefault(key => key.Length > 0, "")))
            .Where(item => item.Key.Length > 0).ToArray();
        var all = KeyActions.All.ToDictionary(action => action, action => wanted.FirstOrDefault(item => item.Action == action).Key ?? action.Key);

        // A later key is newer than the keys of the player, so it waits outside until all others have theirs. A swap with it would
        // move whole types.
        KeyAction[] waits = [.. KeyActions.Later.Where(late => wanted.All(item => item.Action != late))];
        foreach (var late in waits)
        {
            all[late] = "";
        }
        var choice = Of(all);
        if (KeyActions.All.Any(action => KeyActions.All.Any(other => action.Meets(other) && all[action].Length > 0 && all[action] == all[other])))
        {
            // The cells come last, so an action of the whole game moves all of them, as it did before.
            choice = wanted.OrderBy(item => item.Action.Group == KeyGroup.Menu).Aggregate(Of(waits.ToDictionary(late => late, _ => "")), (now, item) => now.With(item.Action, item.Key));
        }
        foreach (var late in waits)
        {
            var now = choice;
            bool IsAlone(string key) => KeyActions.All.All(other => !late.Meets(other) || now[other] != key);
            var free = wanted.Select(item => item.Action.Key).Prepend(late.Key).Concat(KeyNames.All).FirstOrDefault(IsAlone, late.Key);
            choice = Of(KeyActions.All.ToDictionary(action => action, action => action == late ? free : now[action]));
        }
        var moved = KeyActions.All.Where(action => !KeyActions.Later.Contains(action) && choice[action] != action.Key && wanted.All(item => item.Action != action));
        string[] lost =
        [
            .. wanted.Where(item => choice[item.Action] != item.Key).Select(item => item.Action.Words),
            .. KeyActions.All.SelectMany(action => KeyActions.Before(action).Where(old => Free(old.Name) is { Length: > 0 } key && key != choice[action]).Select(old => old.Words)),
            // F3 was free before, so an action can still have it on the disk.
            .. KeyActions.All.Where(action => value(action.Name) == KeyNames.Inspect).Select(action => action.Words),
            .. moved.SelectMany(action => KeyActions.Before(action).Select(old => old.Words).DefaultIfEmpty(action.Words)),
        ];
        return lost.Length == 0 ? choice : new(choice._changed) { Lost = [.. lost.Distinct()] };
    }

    /// <summary>An action with its first key has an empty value. So a better default of a new version reaches the player.</summary>
    public void Write(Action<string, string> set)
    {
        foreach (var action in KeyActions.All)
        {
            set(action.Name, _changed.GetValueOrDefault(action, ""));
            foreach (var (old, _) in KeyActions.Before(action))
            {
                set(old, "");
            }
        }
    }

    private static KeyChoice Of(Dictionary<KeyAction, string> all) =>
        new(all.Where(item => item.Value != item.Key.Key).ToDictionary(item => item.Key, item => item.Value));
}
