using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Homes;
using Terra.Sim.Moods;

namespace Terra.Sim.Pastimes;

/// <summary>One visit that a person still likes to remember.</summary>
/// <param name="Cause">The kind of place.</param>
/// <param name="At">The tick of the visit.</param>
/// <param name="Metres">The walk from home to that place.</param>
/// <param name="Most">What the visit gave at that place, before the way made it less. A temple gives more than a shrine.</param>
public sealed record Joy(MoodCause Cause, long At, int Metres, int Most);

/// <summary>A list with a text of its own, so that the state hash sees each part.</summary>
public sealed class JoyList(IEnumerable<Joy> items)
{
    // An array, because a save can keep it.
    private readonly Joy[] _items = [.. items];

    public IReadOnlyList<Joy> Items => _items;

    public override string ToString() => string.Join(' ', _items.Select(item => $"{item.Cause}:{item.At}:{item.Metres}:{item.Most}"));
}

/// <summary>
/// The visits that a person still likes to remember. The mood comes from them, and not from the building alone. Of each kind
/// of place, it holds the last visit, and an older one only while it still gives more: an evening in the temple before a
/// prayer at the shrine.
/// </summary>
public sealed record Joys(JoyList Visits)
{
    /// <summary>
    /// A visit counts in full for so long. In winter, nobody goes out in the evening, so an evening of autumn must last
    /// until the spring.
    /// </summary>
    public const int Lasts = Calendar.TicksPerDay * 7 / 2;

    /// <summary>After this time, nothing is left of it.</summary>
    public const int Forgotten = Calendar.TicksPerDay * 5;

    /// <summary>A walk of so many metres is still near.</summary>
    public const int Near = 130;

    /// <summary>Nobody walks farther for pleasure, in metres.</summary>
    public const int Farthest = 260;

    // In percent: what a visit at the farthest place gives.
    private const int LeastShare = 40;

    /// <summary>The last visit to this kind of place, or null. It says when the person was there.</summary>
    public static Joy? Of(World world, Entity person, MoodCause cause) => First(world, person, cause, false);

    /// <summary>The visit to this kind of place that gives the most now, or null. The mood comes from it.</summary>
    public static Joy? Best(World world, Entity person, MoodCause cause) => First(world, person, cause, true);

    private static Joy? First(World world, Entity person, MoodCause cause, bool isByValue)
    {
        var (first, most) = ((Joy?)null, long.MinValue);
        if (world.TryGet<Joys>(person, out var joys))
        {
            foreach (var joy in joys.Visits.Items)
            {
                if (joy.Cause == cause && (isByValue ? Value(joy, world.Now) : joy.At) is var rank && rank > most)
                {
                    (first, most) = (joy, rank);
                }
            }
        }
        return first;
    }

    /// <summary>What a visit adds to the mood now.</summary>
    public static int Value(Joy joy, long now)
    {
        var age = now - joy.At;
        var fresh = age <= Lasts ? 100 : Math.Max(0, (Forgotten - age) * 100 / (Forgotten - Lasts));
        return (int)(joy.Most * fresh * Share(joy.Metres) / 10_000);
    }

    /// <summary>What is left of a joy after a walk of so many metres from home, in percent.</summary>
    internal static int Share(int metres) => 100 - (Math.Clamp(metres - Near, 0, Farthest - Near) * (100 - LeastShare) / (Farthest - Near));

    /// <summary>
    /// The person was there. A parent takes the children along, or brings them something. A child with no living parent
    /// goes along with the adults of its home.
    /// </summary>
    internal static void Remember(World world, Entity person, Joy joy)
    {
        Add(world, person, joy);
        if (!world.TryGet<Resident>(person, out var home))
        {
            return;
        }
        foreach (var (other, resident) in world.All<Resident>())
        {
            if (resident.Home == home.Home && !Body.IsAdult(world.Get<Citizen>(other), world.Now)
                && Family.Of(world, other) is var family && (family.Mother == person.Id || family.Father == person.Id
                    || (Body.IsAdult(world.Get<Citizen>(person), world.Now) && !world.Has<Citizen>(new(family.Mother)) && !world.Has<Citizen>(new(family.Father)))))
            {
                Add(world, other, joy);
            }
        }
    }

    private static void Add(World world, Entity person, Joy joy)
    {
        // Each joy fades in the same way. So an older one that gives no more than the new one now never gives more again.
        IEnumerable<Joy> others = world.TryGet<Joys>(person, out var known)
            ? known.Visits.Items.Where(item => world.Now - item.At < Forgotten && (item.Cause != joy.Cause || Value(item, world.Now) > Value(joy, world.Now)))
            : [];
        world.Set(person, new Joys(new JoyList(others.Append(joy).OrderBy(item => item.Cause).ThenBy(item => item.At))));
    }
}
