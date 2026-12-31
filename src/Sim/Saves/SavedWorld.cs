using System.IO.Compression;
using System.Runtime.CompilerServices;
using Terra.Sim.Core;

namespace Terra.Sim.Saves;

/// <summary>A record or an enum in a save, with its names from the time when the save was written.</summary>
internal sealed class SavedKind(string name, bool isEnum)
{
    public string Name { get; set; } = name;

    public bool IsEnum => isEnum;

    /// <summary>The fields of a record, or the values of an enum.</summary>
    public List<string> Fields { get; } = [];

    public List<(Form Form, Form Inner)> Forms { get; } = [];
}

/// <summary>
/// One record of a save, before it becomes a record of the rules. A number is a long, a value of an enum is a
/// <see cref="SavedName"/>, and a list is an array.
/// </summary>
internal sealed class SavedThing(SavedKind kind)
{
    public SavedKind Kind => kind;

    public List<object?> Values { get; } = [];

    public object? this[string field]
    {
        get => Values[SavedWorld.Find(kind, field)];
        set => Values[SavedWorld.Find(kind, field)] = value;
    }
}

/// <summary>A value of an enum. It keeps the place in the list, so a step can give the value another name.</summary>
internal sealed record SavedName(SavedKind Kind, int At)
{
    public override string ToString() => Kind.Fields[At];
}

/// <summary>The numbers of a <see cref="ByNameAttribute"/> field.</summary>
internal sealed record SavedAmounts(IReadOnlyList<(SavedName Name, long Amount)> Items);

/// <summary>
/// A save that is open but not yet a world. The steps of <see cref="SaveSteps"/> change it, so they never need the code of
/// an old version.
/// </summary>
/// <param name="Now">The tick.</param>
/// <param name="NextId">The number of the next entity.</param>
/// <param name="Random">The state of the random numbers.</param>
internal sealed record SavedWorld(long Now, int NextId, ulong Random)
{
    private readonly List<string> _unknown = [];

    /// <summary>The number of the next entity. A step that adds one takes it.</summary>
    public int NextId { get; set; } = NextId;

    /// <summary>The tick. A step can move it when the calendar changes.</summary>
    public long Now { get; set; } = Now;

    public List<SavedKind> Kinds { get; } = [];

    public Dictionary<SavedKind, List<SavedThing>> Things { get; } = [];

    public List<(List<int> Ids, List<SavedThing> Things)> Stores { get; } = [];

    /// <summary>The kinds that a step wanted and the save does not have. A test finds a wrong name with it.</summary>
    public IReadOnlyList<string> Unknown => _unknown;

    public static SavedWorld Of(byte[] payload)
    {
        using var packed = new BrotliStream(new MemoryStream(payload), CompressionMode.Decompress);
        using var stream = new BufferedStream(packed, 1 << 16);
        return new WorldReader(stream).Read();
    }

    public void AddField(string kind, string field, Func<SavedThing, object?> value)
    {
        foreach (var known in Of(kind, false))
        {
            foreach (var thing in Things[known])
            {
                thing.Values.Add(value(thing));
            }
            known.Fields.Add(field);
        }
    }

    /// <summary>A new list with a type of its own, such as a list of peoples, for a field that a step adds.</summary>
    public SavedThing MakeList(string type, string field, object?[] items) => Make(type, (field, items));

    /// <summary>A new record for a field or a list that a step adds. All records of the type have the same fields.</summary>
    public SavedThing Make(string type, params (string Name, object? Value)[] fields)
    {
        var kind = Kinds.FirstOrDefault(kind => kind.Name == type);
        if (kind is null)
        {
            kind = new(type, false);
            kind.Fields.AddRange(fields.Select(field => field.Name));
            Kinds.Add(kind);
            Things[kind] = [];
        }
        var made = new SavedThing(kind);
        made.Values.AddRange(fields.Select(field => field.Value));
        Things[kind].Add(made);
        return made;
    }

    /// <summary>Takes a field away. Else its old value comes back when the record gets a field of this name again.</summary>
    public void DropField(string kind, string field)
    {
        foreach (var known in Of(kind, false))
        {
            var at = Find(known, field);
            foreach (var thing in Things[known])
            {
                thing.Values.RemoveAt(at);
            }
            known.Fields.RemoveAt(at);
        }
    }

    /// <summary>Puts numbers that each had a field into one <see cref="ByNameAttribute"/> field. The names of both are the same.</summary>
    public void GatherFields(string kind, string field, string names, string[] fields)
    {
        foreach (var known in Of(kind, false))
        {
            var list = Kinds.FirstOrDefault(other => other.Name == names);
            if (list is null)
            {
                Kinds.Add(list = new(names, true));
                Things.Add(list, []);
            }
            list.Fields.AddRange(fields.Except(list.Fields));
            foreach (var thing in Things[known])
            {
                thing.Values.Add(new SavedAmounts([.. fields.Select(name => (new SavedName(list, Find(list, name)), (long)thing[name]!))]));
            }
            known.Fields.Add(field);
        }
        foreach (var old in fields)
        {
            DropField(kind, old);
        }
    }

    public void RenameField(string kind, string field, string name) => Rename(kind, false, field, name);

    /// <summary>Gives a value of an enum another name, in each record and in each list of amounts.</summary>
    public void RenameValue(string type, string value, string name) => Rename(type, true, value, name);

    /// <summary>Takes a value away from an enum. No record may still use it.</summary>
    public void DropValue(string type, string value)
    {
        foreach (var known in Of(type, true))
        {
            var at = known.Fields.IndexOf(value);
            if (at < 0)
            {
                // An earlier step made this enum with only the values that it needed.
                _unknown.Add($"{type}.{value}");
                continue;
            }
            foreach (var thing in Things.Values.SelectMany(things => things))
            {
                for (var i = 0; i < thing.Values.Count; i++)
                {
                    thing.Values[i] = Moved(thing.Values[i]);
                }
            }
            known.Fields.RemoveAt(at);

            // The later values take the place before theirs.
            object? Moved(object? old) => old switch
            {
                SavedName name when name.Kind == known && name.At > at => name with { At = name.At - 1 },
                SavedAmounts amounts => new SavedAmounts([.. amounts.Items.Select(item => ((SavedName)Moved(item.Name)!, item.Amount))]),
                object?[] list => list.Select(Moved).ToArray(),
                _ => old,
            };
        }
    }

    /// <summary>Gives a record or an enum another name.</summary>
    public void RenameKind(string kind, string name)
    {
        foreach (var known in Of(kind, null))
        {
            known.Name = name;
        }
    }

    /// <summary>Takes a component away from each entity, or forgets an enum that only a dropped record used.</summary>
    public void Drop(string kind)
    {
        foreach (var known in Of(kind, null))
        {
            Stores.RemoveAll(store => store.Things[0].Kind == known);
            Kinds.Remove(known);
        }
    }

    /// <summary>Takes a component away from some entities.</summary>
    public void Remove(string kind, IReadOnlySet<long> ids)
    {
        foreach (var (known, things) in Stores.Where(store => store.Things[0].Kind.Name == kind))
        {
            for (var i = known.Count - 1; i >= 0; i--)
            {
                if (ids.Contains(known[i]))
                {
                    known.RemoveAt(i);
                    things.RemoveAt(i);
                }
            }
        }
        Stores.RemoveAll(store => store.Things.Count == 0);
    }

    /// <summary>The world. A name that the rules do not know throws an <see cref="UnknownNameException"/>.</summary>
    public World Build(IReadOnlyList<ISystem> systems)
    {
        CheckNames();
        return World.Restore(systems, Now, NextId, Random, [.. Stores.Select(store =>
            ComponentStore.Make(DataShape.Find(store.Things[0].Kind.Name), store.Ids, [.. store.Things.Select(thing => Build(thing)!)]))]);
    }

    /// <summary>The place of a field or of a value. A wrong name in a step must never be silent.</summary>
    public static int Find(SavedKind kind, string field) =>
        kind.Fields.IndexOf(field) is >= 0 and var at ? at : throw new InvalidDataException($"{kind.Name} has no {field}.");

    // It also looks at the values that the city does not use. A record can keep such a value as a plain number, and then the
    // game would stop much later.
    private void CheckNames()
    {
        foreach (var kind in Kinds)
        {
            var type = DataShape.Find(kind.Name);
            var strange = kind.IsEnum
                ? kind.Fields.Except(Enum.GetNames(type)).FirstOrDefault()
                : DataShape.Of(type).Select(field => field.Name).Except(kind.Fields).FirstOrDefault();
            if (strange is not null)
            {
                throw new UnknownNameException(kind.IsEnum
                    ? $"{type.Name} has no {strange}. A step must rename it."
                    : $"{type.Name} has the new field {strange}. An old save needs a step that adds it.");
            }
        }
    }

    private void Rename(string kind, bool isEnum, string from, string to)
    {
        foreach (var known in Of(kind, isEnum))
        {
            known.Fields[Find(known, from)] = to;
        }
    }

    // A small city does not have all kinds, so a missing one is not an error.
    private SavedKind[] Of(string name, bool? isEnum)
    {
        SavedKind[] found = [.. Kinds.Where(kind => kind.Name == name)];
        if (found.Length == 0)
        {
            _unknown.Add(name);
        }
        return found.All(kind => isEnum is null || kind.IsEnum == isEnum)
            ? found
            : throw new InvalidDataException(isEnum == true ? $"{name} is a record. Use {nameof(RenameField)}." : $"{name} is an enum. Use {nameof(RenameValue)}.");
    }

    private static object? Build(SavedThing? thing)
    {
        if (thing is null)
        {
            return null;
        }
        var type = DataShape.Find(thing.Kind.Name);
        var made = RuntimeHelpers.GetUninitializedObject(type);
        foreach (var field in DataShape.Of(type))
        {
            field.Info.SetValue(made, Build(field.Form, field.Inner, thing[field.Name]));
        }
        return made;
    }

    private static object? Build(Form form, Type inner, object? value) => form switch
    {
        _ when value is null => null,
        Form.Number => ToNumber(inner, (long)value),
        Form.Text => (string)value,
        Form.Name => ToName(inner, $"{value}"),
        Form.Thing => Build((SavedThing)value),
        Form.Numbers => (int[])value,
        Form.Amounts => BuildAmounts(inner, (SavedAmounts)value),
        _ => BuildList(inner, (object?[])value),
    };

    private static Array BuildList(Type inner, object?[] items)
    {
        var (form, type) = DataShape.FormOf(inner);
        var list = Array.CreateInstance(inner, items.Length);
        for (var i = 0; i < items.Length; i++)
        {
            list.SetValue(Build(form, type, items[i]), i);
        }
        return list;
    }

    private static int[] BuildAmounts(Type names, SavedAmounts amounts)
    {
        var made = new int[Enum.GetValues(names).Cast<object>().Max(name => Convert.ToInt32(name, null)) + 1];
        foreach (var (name, amount) in amounts.Items)
        {
            made[Convert.ToInt32(ToName(names, $"{name}"), null)] += checked((int)amount);
        }
        return made;
    }

    // Enum.Parse also takes a number, and then the rules get a value that does not exist.
    private static object ToName(Type type, string name) => Enum.IsDefined(type, name)
        ? Enum.Parse(type, name)
        : throw new InvalidDataException($"{type.Name} has no {name}.");

    private static object ToNumber(Type type, long value) =>
        type == typeof(int) ? checked((int)value)
        : type == typeof(long) ? value
        : type == typeof(bool) ? value != 0
        : type == typeof(ulong) ? unchecked((ulong)value)
        : Convert.ChangeType(value, type, null);
}
