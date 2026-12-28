using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Sim.History;

/// <summary>A large event of the city. The charts show it on the line.</summary>
public enum MarkKind : byte
{
    /// <summary>A new building is ready.</summary>
    Built,

    /// <summary>People had nothing to eat, and their health fell.</summary>
    Hunger,

    /// <summary>People froze in a home with no wood.</summary>
    HardWinter,

    /// <summary>The city reached its next stage. The count is the number of the stage.</summary>
    Stage,
}

/// <param name="Kind">What happened.</param>
/// <param name="At">The tick of the start.</param>
/// <param name="Until">The tick of the end. For a building, it is the start.</param>
/// <param name="Type">The type of the building. The other kinds do not use it.</param>
/// <param name="Count">How many buildings, the most people who suffered at one time, or the number of the stage.</param>
/// <param name="Builders">The people who taught the city this building, or null for the own way.</param>
public sealed record Mark(MarkKind Kind, long At, long Until, BuildingType Type, int Count, Civilization? Builders = null);

/// <summary>The marks, the oldest first. The list has a text of its own, so that the state hash sees it.</summary>
public sealed class Marks(IEnumerable<Mark> items)
{
    /// <summary>The list never has more, however old the city is.</summary>
    public const int Most = 48;

    /// <summary>A trouble that comes back after a shorter time is still the same one.</summary>
    private const int Pause = Calendar.TicksPerDay / 2;

    // An array, because a save can keep it.
    private readonly Mark[] _items = [.. items];

    public static Marks None { get; } = new([]);

    public IReadOnlyList<Mark> Items => _items;

    /// <summary>
    /// Adds a mark. The same trouble makes the last mark longer, and the same building in the same hours makes its number
    /// higher. In a full list, the oldest building goes away that is not the first of its type. A trouble goes only when no
    /// building can, because the player asks for its reason much later.
    /// </summary>
    public Marks With(Mark next)
    {
        for (var i = _items.Length - 1; i >= 0; i--)
        {
            var last = _items[i];
            if (!IsSame(last, next))
            {
                continue;
            }
            var isBuilding = next.Kind == MarkKind.Built;
            if (next.At - last.Until >= (isBuilding ? CityHistory.Interval : Pause))
            {
                break;
            }
            var joined = isBuilding
                ? last with { Count = last.Count + next.Count }
                : last with { Until = next.Until, Count = Math.Max(last.Count, next.Count) };
            return new([.. _items[..i], joined, .. _items[(i + 1)..]]);
        }
        List<Mark> all = [.. _items, next];
        if (all.Count > Most)
        {
            var old = all.Where(mark => !ReferenceEquals(mark, all.Find(other => IsSame(other, mark)))).ToArray();
            all.Remove(old.FirstOrDefault(mark => mark.Kind == MarkKind.Built) ?? old[0]);
        }
        return new(all);
    }

    public override string ToString() => string.Join(' ', Items);

    private static bool IsSame(Mark one, Mark other) => one.Kind == other.Kind && (one.Kind != MarkKind.Built || (one.Type == other.Type && one.Builders == other.Builders))
        && (one.Kind != MarkKind.Stage || one.Count == other.Count);
}
