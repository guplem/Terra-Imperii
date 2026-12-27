using System.Collections;
using Terra.Sim.Buildings;

namespace Terra.Sim.Cities.Planning;

/// <summary>
/// What a city saves its goods for. It is a component of the city, and of the land for the first city, because a loaded
/// game must go on in the same way.
/// </summary>
/// <param name="Goal">The next building.</param>
/// <param name="Since">The tick when the city chose it, or -1 when it saves for nothing.</param>
/// <param name="NoPlace">The types that found no place. The city does not search again for some time.</param>
/// <param name="NoPlaceUntil">At this tick, it searches again.</param>
public sealed record CityPlan(BuildingType Goal, long Since, TypeList NoPlace, long NoPlaceUntil)
{
    public static CityPlan None { get; } = new(default, -1, TypeList.None, 0);

    public bool IsSaving => Since >= 0;
}

/// <summary>Some types of buildings that never change. Two lists with the same types are equal, and the text shows each type.</summary>
public sealed class TypeList(IEnumerable<BuildingType> types) : IReadOnlyList<BuildingType>, IEquatable<TypeList>
{
    private readonly BuildingType[] _types = [.. types];

    public static TypeList None { get; } = new([]);

    public int Count => _types.Length;

    public BuildingType this[int index] => _types[index];

    public bool Equals(TypeList? other) => other != null && _types.AsSpan().SequenceEqual(other._types);

    public override bool Equals(object? obj) => Equals(obj as TypeList);

    public override int GetHashCode() => _types.Length == 0 ? 0 : (_types.Length * 256) + (int)_types[0];

    public override string ToString() => string.Join(' ', _types);

    public IEnumerator<BuildingType> GetEnumerator() => ((IEnumerable<BuildingType>)_types).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
