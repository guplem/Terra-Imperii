using System.Collections;
using System.Runtime.CompilerServices;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Diplomacy;

namespace Terra.Sim.Terrain;

/// <summary>What somebody chose for one city that the computer leads. A new choice for a neighbor is a new field here.</summary>
/// <param name="People">Its civilization. It alone is a whole choice too, because the other fields have a usual value.</param>
/// <param name="Skill">How well it plans.</param>
/// <param name="Trait">Its clearest trait, or none to leave it to the seed.</param>
/// <param name="Place">The number of its place on the land, from 1. With 0, chance decides, and also when the land has no such place.</param>
/// <param name="Luck">What chance takes. With 0, it is the first free place.</param>
/// <param name="IsSecret">Nobody saw its place before the game, so it makes room for the others.</param>
public sealed record NeighborChoice(Civilization People, RivalSkill Skill = RivalSkill.Normal, Trait Trait = Trait.None, int Place = 0, ulong Luck = 0, bool IsSecret = false)
{
    public static implicit operator NeighborChoice(Civilization people) => new(people);
}

/// <summary>The neighbors of a game, in order. Two equal lists are one value, and the text shows each choice to the state hash.</summary>
[CollectionBuilder(typeof(NeighborList), nameof(Create))]
public sealed class NeighborList(IEnumerable<NeighborChoice> items) : IReadOnlyList<NeighborChoice>, IEquatable<NeighborList>
{
    // An array, because a save can keep it.
    private readonly NeighborChoice[] _items = [.. items];

    public int Count => _items.Length;

    public NeighborChoice this[int index] => _items[index];

    public static NeighborList Create(ReadOnlySpan<NeighborChoice> items) => new(items.ToArray());

    public bool Equals(NeighborList? other) => other is not null && _items.AsSpan().SequenceEqual(other._items);

    public override bool Equals(object? obj) => Equals(obj as NeighborList);

    public override int GetHashCode() => _items.Aggregate(_items.Length, (sum, item) => (sum * 31) + (int)item.People);

    public override string ToString() => string.Join(' ', _items.AsEnumerable());

    public IEnumerator<NeighborChoice> GetEnumerator() => ((IEnumerable<NeighborChoice>)_items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
