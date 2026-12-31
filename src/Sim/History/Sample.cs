using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Moods;

namespace Terra.Sim.History;

/// <summary>
/// The city at one moment. All counts of events are totals since the start, so a chart takes the difference of two
/// samples, and a sample can go away with no lost birth and no lost loaf.
/// </summary>
/// <param name="At">The tick.</param>
/// <param name="Children">The people who are too young to work.</param>
/// <param name="Adults">The people between the children and the old ones.</param>
/// <param name="Old">The people who can die of old age.</param>
/// <param name="Log">Births, arrivals, departures and deaths.</param>
/// <param name="Stock">All goods of the city, without those of a building site.</param>
/// <param name="Goods">The goods that appeared and went away.</param>
/// <param name="FoodDays">For how long the food lasts, in hundredths of a day.</param>
/// <param name="FuelDays">For how many days of winter the wood lasts, in hundredths of a day.</param>
/// <param name="Workers">The people with a workplace.</param>
/// <param name="Free">The adults with no workplace. They carry and build.</param>
/// <param name="Idle">The adults with nothing to do at this moment.</param>
/// <param name="Mood">The average mood.</param>
/// <param name="Reasons">Each cause of the mood, with the sum over all people.</param>
public sealed record Sample(
    long At, int Children, int Adults, int Old, CityLog Log, Amounts Stock, GoodsLog Goods, int FoodDays, int FuelDays,
    int Workers, int Free, int Idle, int Mood, MoodReasons Reasons)
{
    public int People => Children + Adults + Old;
}

/// <summary>The samples, the oldest first. The list has a text of its own, so that the state hash sees it.</summary>
public sealed class Samples(IEnumerable<Sample> items)
{
    /// <summary>The list never has more, however old the city is.</summary>
    public const int Most = Recent + 60;

    /// <summary>The newest ones all stay: the last year and four days more.</summary>
    public const int Recent = (Calendar.TicksPerYear + Calendar.FourDays) / CityHistory.Interval;

    // An array, because a save can keep it.
    private readonly Sample[] _items = [.. items];

    public static Samples None { get; } = new([]);

    public IReadOnlyList<Sample> Items => _items;

    /// <summary>
    /// Adds the newest one. When the list is full, each second one of the old samples goes away, and later each second one
    /// of the rest. So the distances grow with the age of the city, and the first moment always stays.
    /// </summary>
    public Samples With(Sample next)
    {
        Sample[] all = [.. _items, next];
        for (var step = 2L; all.Length > Most; step *= 2)
        {
            var old = all.Length - Recent;
            all = [.. all.Where((sample, i) => i == 0 || i >= old || sample.At / CityHistory.Interval % step == 0)];
        }
        return new(all);
    }

    public override string ToString() => string.Join(' ', Items);
}
