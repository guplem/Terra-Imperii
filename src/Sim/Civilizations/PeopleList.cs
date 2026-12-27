using System.Collections;
using System.Runtime.CompilerServices;

namespace Terra.Sim.Civilizations;

/// <summary>The peoples of some cities, in order. Two equal lists are one value, and the text shows each name to the state hash.</summary>
[CollectionBuilder(typeof(PeopleList), nameof(Create))]
public sealed class PeopleList(IEnumerable<Civilization> items) : IReadOnlyList<Civilization>, IEquatable<PeopleList>
{
    // An array, because a save can keep it.
    private readonly Civilization[] _items = [.. items];

    public int Count => _items.Length;

    public Civilization this[int index] => _items[index];

    public static PeopleList Create(ReadOnlySpan<Civilization> items) => new(items.ToArray());

    public bool Equals(PeopleList? other) => other is not null && _items.AsSpan().SequenceEqual(other._items);

    public override bool Equals(object? obj) => Equals(obj as PeopleList);

    public override int GetHashCode() => _items.Aggregate(_items.Length, (sum, item) => (sum * 31) + (int)item);

    public override string ToString() => string.Join(' ', _items);

    public IEnumerator<Civilization> GetEnumerator() => ((IEnumerable<Civilization>)_items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
