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
public sealed record Joy(MoodCause Cause, long At, int Metres);

/// <summary>A list with a text of its own, so that the state hash sees each part.</summary>
public sealed class JoyList(IEnumerable<Joy> items)
{
    // An array, because a save can keep it.
    private readonly Joy[] _items = [.. items];

    public IReadOnlyList<Joy> Items => _items;

    public override string ToString() => string.Join(' ', _items.Select(item => $"{item.Cause}:{item.At}:{item.Metres}"));
}

/// <summary>The last visit of a person to each kind of place. The mood comes from it, and not from the building alone.</summary>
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

    public static Joy? Of(World world, Entity person, MoodCause cause)
    {
        if (world.TryGet<Joys>(person, out var joys))
        {
            foreach (var joy in joys.Visits.Items)
            {
                if (joy.Cause == cause)
                {
                    return joy;
                }
            }
        }
        return null;
    }

    /// <summary>What a visit adds to the mood now.</summary>
    public static int Value(Joy joy, Pastime pastime, long now)
    {
        var age = now - joy.At;
        var fresh = age <= Lasts ? 100 : Math.Max(0, (Forgotten - age) * 100 / (Forgotten - Lasts));
        var beyond = Math.Clamp(joy.Metres - Near, 0, Farthest - Near);
        var share = 100 - (beyond * (100 - LeastShare) / (Farthest - Near));
        return (int)(pastime.Joy * fresh * share / 10_000);
    }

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
        IEnumerable<Joy> others = world.TryGet<Joys>(person, out var known)
            ? known.Visits.Items.Where(item => item.Cause != joy.Cause && world.Now - item.At < Forgotten)
            : [];
        world.Set(person, new Joys(new JoyList(others.Append(joy).OrderBy(item => item.Cause))));
    }
}
