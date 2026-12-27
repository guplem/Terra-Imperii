using System.Numerics;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;

namespace Terra.Sim.Herding;

/// <summary>
/// Wild animals that live together. Nobody owns them. The herd walks from one place to another on a straight line, so its
/// place is only a question to the clock, and it costs nothing in a tick. Its entity also has a <see cref="Position"/> for all who
/// only ask where it is.
/// </summary>
/// <param name="Type">The kind of the animals.</param>
/// <param name="Animals">One bit for each animal that lives. Each one keeps its number, so the picture always shows the same ones.</param>
/// <param name="Young">The bits of those that are not grown.</param>
/// <param name="Home">They stay around this place.</param>
/// <param name="From">The start of the last walk.</param>
/// <param name="To">The end of it.</param>
/// <param name="Since">The tick of the first step. Before it, they stand at <paramref name="From"/>.</param>
/// <param name="Until">The tick when they are at <paramref name="To"/>.</param>
/// <param name="Flees">They run on this walk.</param>
/// <param name="Day">The last day that they lived. A new one can bring young.</param>
/// <param name="Settled">The tick when they chose this home. Who looked at the place before knows nothing of them.</param>
/// <param name="Side">The degrees of the first animal around the middle. It never changes, so nobody turns with a new home.</param>
public sealed record WildHerd(HerdType Type, int Animals, int Young, Position Home, Position From, Position To, long Since, long Until, bool Flees, int Day, long Settled, int Side)
{
    public HerdKind Kind => HerdKinds.Of(Type);

    /// <summary>What makes it wild.</summary>
    public WildLife Life => Kind.Wild!;

    /// <summary>They run now, or they will in a moment.</summary>
    public bool IsRunning(long now) => Flees && now < Until;
}

/// <summary>Answers all questions about a wild herd.</summary>
public static class Herds
{
    /// <summary>The hunters always leave so many grown ones.</summary>
    public const int Pair = 2;

    // The turn of a sunflower: each animal has the same room.
    private const int Turn = 137;

    /// <summary>After so many ticks, an animal looks for other grass.</summary>
    private const int Meal = 260;

    /// <summary>The animals of a wild herd that live.</summary>
    public static int Count(WildHerd herd) => BitOperations.PopCount((uint)herd.Animals);

    public static int Young(WildHerd herd) => BitOperations.PopCount((uint)herd.Young);

    public static int Grown(WildHerd herd) => Count(herd) - Young(herd);

    /// <summary>The animals that hunters take now. They spare the young and one pair.</summary>
    public static int Spare(WildHerd herd) => Math.Max(0, Grown(herd) - Pair);

    public static bool Has(WildHerd herd, int animal) => (herd.Animals & (1 << animal)) != 0;

    public static bool IsYoung(WildHerd herd, int animal) => (herd.Young & (1 << animal)) != 0;

    /// <summary>The numbers of its animals.</summary>
    public static IEnumerable<int> Numbers(WildHerd herd) => Enumerable.Range(0, herd.Kind.Most).Where(animal => Has(herd, animal));

    /// <summary>The middle of the herd.</summary>
    public static Position At(WildHerd herd, long now)
    {
        if (now >= herd.Until)
        {
            return herd.To;
        }
        if (now <= herd.Since)
        {
            return herd.From;
        }
        var (done, all) = (now - herd.Since, herd.Until - herd.Since);
        return new(herd.From.X + (int)((herd.To.X - herd.From.X) * done / all), herd.From.Z + (int)((herd.To.Z - herd.From.Z) * done / all));
    }

    /// <summary>
    /// The place of one animal. The picture leads it there, so a hunter hits the animal that the player sees.
    /// </summary>
    public static Position Spot(WildHerd herd, int animal, long now)
    {
        var middle = At(herd, now);
        var meal = (int)((now + (animal * 71)) / Meal % 1_000);
        var degrees = ((animal * Turn) + (meal * 53 % 29) + herd.Side) % 360;
        var far = WholeMath.Root(((animal * 10) + 5) * 1_000_000L / 10) * herd.Kind.Apart / 1_000 * (90 + (meal * 37 % 21)) / 100;
        return new(middle.X + (int)(far * Compass.Sin(degrees) / Compass.One), middle.Z + (int)(far * Compass.Cos(degrees) / Compass.One));
    }

    /// <summary>The farthest animal is so far from the middle.</summary>
    internal static int Radius(HerdKind kind) => (int)(WholeMath.Root(kind.Most * 1_000_000L) * kind.Apart / 1_000 * 11 / 10);

    /// <summary>The animal that is nearest to a place, or -1.</summary>
    public static int Nearest(WildHerd herd, Position to, long now, bool onlyGrown = false)
    {
        var (best, nearest) = (-1, long.MaxValue);
        for (var animal = 0; animal < herd.Kind.Most; animal++)
        {
            if (Has(herd, animal) && !(onlyGrown && IsYoung(herd, animal)) && Apart(Spot(herd, animal, now), to) is var apart && apart < nearest)
            {
                (best, nearest) = (animal, apart);
            }
        }
        return best;
    }

    /// <summary>
    /// The city sees the herd, or its people saw the place where it lives since it came there. Hunters find the way from the tracks.
    /// </summary>
    public static bool Knows(World world, int city, WildHerd herd) =>
        Sights.Of(world, city, At(herd, world.Now)) == View.Seen || Sights.LastLook(world, city, herd.Home) >= herd.Settled;

    internal static long Apart(Position a, Position b)
    {
        long dx = a.X - b.X;
        long dz = a.Z - b.Z;
        return (dx * dx) + (dz * dz);
    }
}
