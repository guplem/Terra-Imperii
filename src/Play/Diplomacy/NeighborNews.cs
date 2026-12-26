using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Sight;

namespace Terra.Play.Diplomacy;

/// <summary>
/// What our people know about the neighbors. The relation itself is no secret, but the name, the place and the empty houses
/// are news that somebody must see. Each method needs the whole world, and tells only what our people know of it.
/// </summary>
public static class NeighborNews
{
    private const int Us = Ownership.FirstCity;

    /// <summary>
    /// We know one of their houses, or we talked with their messenger. The second one stays true when that house is gone. A
    /// messenger on the way is still a secret.
    /// </summary>
    public static bool IsMet(World whole, int city) => Sights.Knows(whole, Us, city) || Relations.Of(whole, city, Us).Talks > 0;

    /// <summary>
    /// The neighbors that we know, in the order of their flags, and the ones whose messenger waits for us now. Before we meet
    /// anybody it is only the first one, so the player can read that somebody lives here. Nothing tells how many there are.
    /// </summary>
    public static IReadOnlyList<int> Known(World whole)
    {
        int[] others = [.. Ownership.Cities(whole).Skip(1)];
        int[] known = [.. others.Where(city => IsMet(whole, city) || MessengerWords.Waiting(whole, city) is not null)];
        return known.Length > 0 ? known : [.. others.Take(1)];
    }

    /// <summary>The name of a city in a sentence. Before we met them, nobody can tell it.</summary>
    public static string InWords(World world, Texts texts, int city) => IsMet(world, city) ? RelationWords.Name(world, city) : texts["foreign.unmet"];

    /// <summary>The city of a person or a thing of others, in a sentence.</summary>
    public static string CityOf(World world, Texts texts, int thing) =>
        world.IsOfNeighbor(thing) ? InWords(world, texts, Ownership.Of(world, new(thing))) : "";

    /// <summary>The name of the city, or only the word "Neighbor" before we met them.</summary>
    public static string Name(World whole, Texts texts, int city) =>
        IsMet(whole, city) ? RelationWords.Name(whole, city) : texts["setup.neighbor"];

    /// <summary>The page that the key opens: the city whose messenger waits, or the last one that the player opened.</summary>
    /// <param name="whole">The world.</param>
    /// <param name="last">The last one, or null.</param>
    /// <returns>Null when nobody lives beside us.</returns>
    public static int? ToOpen(World whole, int? last)
    {
        var known = Known(whole);
        int[] waiting = [.. known.Where(city => MessengerWords.Waiting(whole, city) is not null)];
        var wanted = waiting.Length > 0 ? waiting : known;
        return wanted.Count == 0 ? null : last is { } city && wanted.Contains(city) ? city : wanted[0];
    }

    /// <summary>The flag of a neighbor on a panel. Its color would tell who comes first, so a city that we do not know has a gray one.</summary>
    public static CityFlag FlagOf(World whole, int city) => IsMet(whole, city) ? CityFlag.Of(whole, city) : CityFlag.Unknown;

    /// <summary>The flag of the city that owns a person or a thing, or null when it is ours or belongs to nobody.</summary>
    public static CityFlag? FlagOfThing(World world, int thing) => world.IsOfNeighbor(thing) ? FlagOf(world, Ownership.Of(world, new(thing))) : null;

    /// <summary>The most important thing, in one sentence.</summary>
    public static string Summary(World whole, Texts texts, int city) =>
        IsMet(whole, city) ? RelationWords.Summary(whole, texts, city) : texts["page.unmet"];

    /// <summary>Where the camera finds the city as we know it, or null when we do not know it.</summary>
    public static Position? Place(World whole, int city)
    {
        var vision = Vision.Of(whole);
        if (vision.IsAbsolute)
        {
            return Ownership.Middle(whole, city);
        }
        Position[] houses = vision.HasFog
            ? [.. Sights.Remembered(whole, Us).Where(item => item.City == city).Select(item => item.Building.Middle)]
            : [.. Ownership.All<Building>(whole, city).Where(item => Sights.Of(whole, Us, item.Entity) == View.Seen).Select(item => item.Component.Middle)];
        if (houses.Length == 0)
        {
            return null;
        }

        // A real house, because between the houses there can be a place that nobody saw.
        var (x, z) = (houses.Average(house => house.X), houses.Average(house => house.Z));
        return houses.MinBy(house => Math.Pow(house.X - x, 2) + Math.Pow(house.Z - z, 2));
    }

    /// <summary>How old our news of the place are, such as "Seen yesterday", or null while somebody looks at it.</summary>
    public static string? Age(World whole, Texts texts, Position place)
    {
        if (Sights.Of(whole, Us, place) == View.Seen || Sights.LastLook(whole, Us, place) is not { } look)
        {
            return null;
        }
        var days = (int)((whole.Now / Calendar.TicksPerDay) - (look / Calendar.TicksPerDay));
        return days == 0 ? texts["page.news.today"] : texts["page.news", days];
    }

    /// <summary>Nobody lives there any more, and one of us sees the empty houses now.</summary>
    internal static bool IsEmpty(World whole, int city) => !Ownership.HasPeople(whole, city)
        && (Vision.Of(whole).IsAbsolute || (Place(whole, city) is { } place && Sights.Of(whole, Us, place) == View.Seen));
}
