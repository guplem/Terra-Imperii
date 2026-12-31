using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Saves;

namespace Terra.Sim.History;

/// <summary>
/// What one city did since its first day. Each thing counts once, in the moment when it is finished, and nothing that comes back
/// from a site or from an old building counts. It is a component of the city, or of the land for the first city, which has no entity.
/// </summary>
/// <param name="Since">The tick when the counts began. It is 0, or later in a game that is older than the counts.</param>
/// <param name="Year">The year of the last count, from 0.</param>
/// <param name="Total">All counts.</param>
/// <param name="Before">The counts at the start of that year.</param>
public sealed record Statistics(long Since, long Year, Counts Total, Counts Before)
{
    public static Statistics Of(World world, int city = Ownership.FirstCity) =>
        world.TryGet<Statistics>(Keeper(world, city), out var statistics) ? statistics : new(0, 0, Counts.None, Counts.None);

    /// <summary>The count of the year of this tick. With no count in this year, nothing happened in it yet.</summary>
    public int InYear(Statistic statistic, long now) => now / Calendar.TicksPerYear == Year ? Total[statistic] - Before[statistic] : 0;

    /// <summary>Somebody finished this. It can bring a piece of knowledge, and then this person is the finder.</summary>
    internal static void Add(World world, int city, Statistic statistic, int amount = 1, Entity person = default)
    {
        if (amount > 0)
        {
            Write(world, city, statistic, amount);
            Discovery.Count(world, city, statistic == Statistic.LessonsGiven ? Way.School : Way.Practice, person, statistic);
        }
    }

    /// <summary>
    /// Only the count. Who counts several things of one deed looks after the last one at what the city knows then, so the player reads
    /// one piece of news.
    /// </summary>
    internal static void Write(World world, int city, Statistic statistic, int amount = 1)
    {
        var (old, year) = (Of(world, city), world.Now / Calendar.TicksPerYear);
        world.Set(Keeper(world, city), old with { Year = year, Total = old.Total.With(statistic, amount), Before = old.Year == year ? old.Before : old.Total });
    }

    /// <summary>A deed gave or used up these goods. The table says which statistics count them.</summary>
    internal static void Add(World world, int city, Deed deed, Good good, int amount, Entity person) =>
        StatisticKinds.Count(world, city, deed, good, amount, person);

    private static Entity Keeper(World world, int city) => city == Ownership.FirstCity ? CityHistory.Keeper(world) : new(city);
}

/// <summary>A number for each statistic. It never changes: <see cref="With"/> gives a new one.</summary>
public sealed class Counts : IEquatable<Counts>
{
    [ByName(typeof(Statistic))]
    private readonly int[] _of;

    private Counts(int[] of) => _of = of;

    public static Counts None { get; } = new(new int[Enum.GetValues<Statistic>().Length]);

    public int this[Statistic statistic] => _of[(int)statistic];

    internal Counts With(Statistic statistic, int more)
    {
        var next = (int[])_of.Clone();
        next[(int)statistic] += more;
        return new(next);
    }

    public bool Equals(Counts? other) => other is not null && _of.AsSpan().SequenceEqual(other._of);

    public override bool Equals(object? obj) => Equals(obj as Counts);

    public override int GetHashCode() => _of.Aggregate(17, (all, count) => (all * 31) + count);

    /// <summary>The text of the state hash.</summary>
    public override string ToString() => string.Join(' ', StatisticKinds.All.Where(statistic => this[statistic] != 0).Select(statistic => $"{statistic}:{this[statistic]}"));
}
