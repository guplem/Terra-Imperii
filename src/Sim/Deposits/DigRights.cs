using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Sight;

namespace Terra.Sim.Deposits;

/// <summary>A city may dig in this zone, also when another city digs there or holds the land. It is the component of its own entity.</summary>
/// <param name="City">The city that may dig.</param>
/// <param name="Zone">See <see cref="Deposit.Zone"/>.</param>
public sealed record DigRight(int City, int Zone);

/// <summary>
/// A zone in the eyes of one city. The player can dig anywhere. A computer player asks first when a zone has a rival.
/// </summary>
/// <param name="Rival">Another city that digs there or holds the land, or null.</param>
/// <param name="IsOwn">The city has a building there already.</param>
internal readonly record struct ZoneClaim(Entity Entity, Deposit Deposit, int? Rival, bool IsOwn)
{
    public bool IsOpen => Rival == null || IsOwn;
}

public static class DigRights
{
    /// <summary>In metres. A walk of a quarter of a day is the most that a stone or some clay is worth.</summary>
    private const int Farthest = 280;

    /// <summary>
    /// The zones in reach of the city that are not at their end. What is left is the truth, also in the fog: an order to dig in
    /// empty ground fails, and the mayor would hear it then.
    /// </summary>
    internal static IReadOnlyList<ZoneClaim> Around(World world, int city, Good good, Territory territory)
    {
        var middle = Ownership.Middle(world, city);
        int? ZoneOf(Building building) => building.Kind.Digs == good ? Digging.Under(world, building)?.Deposit.Zone : null;
        var own = Ownership.All<Building>(world, city).Select(item => ZoneOf(item.Component)).ToArray();
        // As somebody of the city saw them last. A quarry in the fog is no rival, and one that is gone still is.
        var others = Sights.Buildings(world, city).Select(item => (item.City, Zone: ZoneOf(item.Building))).ToArray();
        var rights = world.All<DigRight>().Where(item => item.Component.City == city).Select(item => item.Component.Zone).ToHashSet();
        return [.. world.All<Deposit>().Where(item => item.Component.Good == good && !item.Component.IsLow
                && Digging.Apart(middle, item.Component.Heart) <= Farthest && Digging.IsKnown(world, city, item.Component))
            .Select(item =>
            {
                var zone = item.Component.Zone;
                var isOwn = rights.Contains(zone) || own.Contains(zone);
                var digger = others.Where(place => place.Zone == zone).Select(place => (int?)place.City).FirstOrDefault();
                var holder = territory.At(world, Terrain.Cell.Of(item.Component.Heart));
                return new ZoneClaim(item.Entity, item.Component, digger ?? (holder == city ? null : holder), isOwn);
            })];
    }

    /// <summary>The city has a place that gives the material for some years more, or builds one. A large quarry gives only blocks, so it is no place for small stones.</summary>
    internal static bool HasPlace(World world, int city, Good material) => HasPlace(world, city, building => building.Kind.Digs == material && building.Kind.Makes(material));

    /// <summary>The same for one kind of work. A pit is no help when the large quarry is empty.</summary>
    public static bool HasPlace(World world, int city, Role role) => HasPlace(world, city, building => building.Role == role);

    private static bool HasPlace(World world, int city, Func<Building, bool> fits) => Ownership.All<Building>(world, city)
        .Any(item => fits(item.Component) && Digging.Under(world, item.Component) is null or (_, { IsLow: false }));

    internal static void Grant(World world, int city, int zone)
    {
        if (!world.All<DigRight>().Any(item => item.Component == new DigRight(city, zone)))
        {
            world.Set(world.Create(), new DigRight(city, zone));
        }
    }
}
