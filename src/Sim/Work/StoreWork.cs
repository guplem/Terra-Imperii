using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;

namespace Terra.Sim.Work;

/// <summary>
/// The carriers of the stores. A carrier does the work of a free helper, but first the walks for the own store. So the city
/// counts both as helpers, and a workplace loses nobody when a store gets its people.
/// </summary>
public static class StoreWork
{
    /// <summary>In a smaller village, the other work needs all hands.</summary>
    public const int FirstAt = 15;

    /// <summary>From here on, a part of the helpers works in the stores. Before, the first carrier comes on top of them.</summary>
    public const int CityAt = 30;

    /// <summary>One adult in so many helps: a free person or a carrier.</summary>
    internal const int HelperShare = 4;

    /// <summary>One adult in so many always stays without a job, also in a large city.</summary>
    internal const int FreeShare = 8;

    /// <summary>The carriers that the city wants in this store now, with the seller of a store that sells. The player can give more people to it.</summary>
    public static int Wanted(World world, Entity store)
    {
        var city = Ownership.Of(world, store);
        var stores = Ready(world, city);
        return stores.IndexOf(store) is >= 0 and var number ? Part(All(world, city), number, stores.Count) + (world.Has<Money.Selling>(store) ? 1 : 0) : 0;
    }

    internal static List<Entity> Ready(World world, int city) =>
        [.. Ownership.All<Building>(world, city).Where(item => item.Component.Role == Role.Store && Storage.IsReady(world, item.Entity)).Select(item => item.Entity)];

    /// <summary>The carriers that the city wants in all its stores. It counts all people, so the hiring gives its own numbers.</summary>
    internal static int All(World world, int city)
    {
        var (people, adults) = (0, 0);
        foreach (var (_, citizen) in Ownership.All<Citizen>(world, city))
        {
            people++;
            adults += Body.IsAdult(citizen, world.Now) ? 1 : 0;
        }
        return All(people, adults);
    }

    internal static int All(int people, int adults) => people < FirstAt ? 0 : people < CityAt ? 1 : Math.Max(1, adults / FreeShare);

    /// <summary>The first stores get one person more when the number does not fit.</summary>
    internal static int Part(int all, int number, int stores) => (all / stores) + (number < all % stores ? 1 : 0);

    /// <summary>The fewest people without a job, with this many carriers.</summary>
    internal static int LeastFree(int people, int adults, int carriers) => people < CityAt
        ? Up(adults, HelperShare)
        : Math.Max(Up(adults, FreeShare), Up(adults, HelperShare) - carriers);

    private static int Up(int number, int share) => (number + share - 1) / share;
}
