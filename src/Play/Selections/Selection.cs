using Terra.Play.Cities;
using Terra.Sim.Core;

namespace Terra.Play.Selections;

/// <summary>What the player selected, with the control groups. The world does not know about it.</summary>
public sealed class Selection
{
    public const int Groups = 9;

    private readonly List<int> _items = [];
    private readonly int[][] _groups = [.. Enumerable.Range(0, Groups).Select(_ => Array.Empty<int>())];
    private Kind? _focus;

    /// <summary>Rises with each change, so that the screen draws the panel again only then.</summary>
    public int Version { get; private set; }

    /// <summary>All selected things, in the order in which they came.</summary>
    public IReadOnlyList<int> Items => _items;

    /// <summary>The type that Tab chose, or null for all.</summary>
    public Kind? Focus => _focus;

    public bool Has(int id) => _items.Contains(id);

    /// <summary>The things that get the next order: the type in focus, or everything.</summary>
    public IReadOnlyList<int> Active(World world) =>
        _focus is { } kind ? [.. _items.Where(id => Kind.Of(world, id) == kind)] : _items;

    /// <summary>The types in the selection, in the order in which they came.</summary>
    public IReadOnlyList<Kind> Types(World world) => [.. _items.Select(id => Kind.Of(world, id)).Distinct()];

    /// <summary>One click. A click on nothing clears. With <paramref name="add"/> it adds, or takes away. A second click on a bridge
    /// takes the canal <paramref name="below"/> it.</summary>
    public void Click(int id, bool add, int below = 0)
    {
        if (add)
        {
            if (id != 0 && !_items.Remove(id))
            {
                _items.Add(id);
            }
            Changed();
            return;
        }
        Set(id == 0 ? [] : [below != 0 && _items is [var one] && one == id ? below : id]);
    }

    /// <summary>A box. Adults win over children, people over buildings, and buildings over roads, because the player
    /// wants them more.</summary>
    public void Box(World world, IEnumerable<int> ids, bool add)
    {
        var ranked = ids.Select(id => (Id: id, Rank: Rank(Kind.Of(world, id)))).Where(item => item.Rank > 0).ToArray();
        var best = ranked.Length == 0 ? 0 : ranked.Max(item => item.Rank);
        var found = ranked.Where(item => item.Rank == best).Select(item => item.Id).ToArray();
        if (!add)
        {
            Set(found);
            return;
        }

        // A box over things that are all selected takes them away.
        if (found.Length > 0 && found.All(Has))
        {
            _items.RemoveAll(found.Contains);
        }
        else
        {
            _items.AddRange(found.Where(id => !Has(id)));
        }
        Changed();
    }

    /// <summary>A double click: every visible thing of the same type.</summary>
    public void SameKind(World world, int id, IEnumerable<int> visible, bool add)
    {
        var kind = Kind.Of(world, id);
        var same = visible.Where(other => Kind.Of(world, other) == kind).Prepend(id).Distinct().ToArray();
        if (add)
        {
            _items.AddRange(same.Where(other => !Has(other)));
            Changed();
            return;
        }
        Set(same);
    }

    public void Set(IEnumerable<int> ids)
    {
        int[] next = [.. ids];
        _items.Clear();
        _items.AddRange(next);
        _focus = null;
        Changed();
    }

    /// <summary>It is false when nothing of the selection can be in a group.</summary>
    public bool SaveGroup(World world, int number)
    {
        // A group is for orders, and a neighbor takes none. So a look at a neighbor never takes a group away.
        int[] ours = [.. _items.Where(id => id > 0 && !world.IsForeign(id))];
        if (ours.Length == 0 && _items.Count > 0)
        {
            return false;
        }
        _groups[number - 1] = ours;
        return true;
    }

    /// <summary>Selects a group. It is false when nobody of the group is left.</summary>
    public bool LoadGroup(World world, int number)
    {
        var group = _groups[number - 1].Where(id => Kind.Of(world, id).Thing != Thing.None).ToArray();
        _groups[number - 1] = group;
        if (group.Length == 0)
        {
            return false;
        }
        Set(group);
        return true;
    }

    public IReadOnlyList<int> Group(int number) => _groups[number - 1];

    /// <summary>Tab: the next type of a mixed selection, and after the last one all types again.</summary>
    public void NextType(World world, bool back = false)
    {
        var types = Types(world);
        if (types.Count < 2)
        {
            return;
        }
        var at = _focus is { } kind ? types.ToList().IndexOf(kind) : -1;

        // The place -1 means all types, so there is one place more than there are types.
        var next = ((at + 1 + (back ? types.Count : 1)) % (types.Count + 1)) - 1;
        _focus = next < 0 ? null : types[next];
        Changed();
    }

    /// <summary>Things that are gone leave the selection, such as a tree that fell.</summary>
    public void DropGone(World world)
    {
        if (_items.RemoveAll(id => Kind.Of(world, id).Thing == Thing.None) > 0)
        {
            Changed();
        }
        if (_focus is { } kind && !Types(world).Contains(kind))
        {
            _focus = null;
            Changed();
        }
    }

    // A box means "my people" or "my buildings", so a guest never disturbs it.
    private static int Rank(Kind kind) => kind.IsForeign ? 0 : kind.Thing switch
    {
        Thing.Adult => 4,
        Thing.Child => 3,
        Thing.Building or Thing.Site or Thing.Demolition => Sim.Buildings.BuildingKinds.IsOpen(kind.Type) ? 1 : 2,
        _ => 0,
    };

    private void Changed() => Version++;
}
