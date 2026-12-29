using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Sight;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// What a computer city knows about another one. The mind of the city reads the other one only here, and never from the
/// world. With absolute vision, it knows all.
/// </summary>
internal static class Outlook
{
    /// <summary>The buildings of the other city, as somebody saw them last.</summary>
    public static IReadOnlyList<KnownBuilding> Buildings(World world, int city, int other) =>
        [.. Sights.Buildings(world, city).Where(item => item.City == other)];

    /// <summary>A building of the other city, or null when the city does not know it or saw that it is gone.</summary>
    public static KnownBuilding? Building(World world, int city, int other, int building) =>
        Buildings(world, city, other).FirstOrDefault(item => item.Id == building);

    public static bool Knows(World world, int city, int other) => Sights.Knows(world, city, other);

    /// <summary>
    /// The size of the other city. Nobody can count people who walk around, so strangers count the beds in the homes that
    /// they saw. Empty huts make a city look strong.
    /// </summary>
    public static int People(World world, int city, int other) => Vision.Of(world).IsAbsolute
        ? Ownership.All<Needs>(world, other).Count
        : Buildings(world, city, other).Where(item => item.IsReady).Sum(item => item.Building.Kind.Home?.Beds ?? 0);

    /// <summary>The goods of the other city, or null when nobody ever saw its stores.</summary>
    public static StoreNews? Stores(World world, int city, int other) =>
        Vision.Of(world).IsAbsolute || SharedViews.Friends(world, city).Contains(other)
            ? StoreNews.Look(world, city, other)
            : StoreNews.Last(world, city, other);

    /// <summary>
    /// The city knows what the people of the other one can do, and who has a free home. From far, nobody sees that. A friend
    /// who shares the view tells it.
    /// </summary>
    public static bool KnowsLife(World world, int city, int other) => Vision.Of(world).IsAbsolute || SharedViews.Friends(world, city).Contains(other);

    public static bool IsHungry(World world, int city, int other) => Stores(world, city, other) is { } news && Market.IsHungry(news);

    /// <summary>Where the other city lives. Ask <see cref="Knows"/> first.</summary>
    public static Position Middle(World world, int city, int other) => Vision.Of(world).IsAbsolute
        ? Ownership.Middle(world, other)
        : Door(world, city, other)?.Building.Middle ?? Ownership.Middle(world, city);

    /// <summary>Somebody saw an open square there, so the other city wants to talk.</summary>
    public static bool HasSquare(World world, int city, int other) => Buildings(world, city, other).Any(item => item.IsReady && item.Building.Role == Role.Square);

    /// <summary>The square, the store or the first building of the other city that somebody saw, or null.</summary>
    public static KnownBuilding? Door(World world, int city, int other)
    {
        var closed = Buildings(world, city, other).Where(item => !item.Building.Kind.Open).ToArray();
        return closed.FirstOrDefault(item => item.IsReady && item.Building.Role == Role.Square) ?? closed.FirstOrDefault(item => item.IsReady && item.Building.Role == Role.Store) ?? closed.FirstOrDefault();
    }

    /// <summary>
    /// People take the building down and build nothing in its place. It is null when nobody of the city looks at it now.
    /// </summary>
    public static bool? IsLeaving(World world, int city, KnownBuilding building) =>
        Sights.Of(world, city, building.Building.Middle) != View.Seen ? null
        : world.TryGet<Demolition>(new(building.Id), out var demolition) && demolition.Next == null;

    /// <summary>
    /// Somebody of the city looks at the place, and the building is not there any more. The next round of the sight
    /// removes it from the memory of the city.
    /// </summary>
    public static bool IsGone(World world, int city, KnownBuilding building) =>
        Sights.Of(world, city, building.Building.Middle) == View.Seen && !world.Has<Building>(new(building.Id));

    /// <summary>The time since the last look at the place, or null for never.</summary>
    public static long? Age(World world, int city, Position place) => world.Now - Sights.LastLook(world, city, place);

    /// <summary>Somebody of the other city is here, and tells which of its buildings are gone, and what stands there now.</summary>
    public static void HearWhatIsGone(World world, int city, int other)
    {
        foreach (var building in Buildings(world, city, other))
        {
            if (!world.Has<Building>(new(building.Id)))
            {
                Sights.Forget(world, city, building);
            }
        }
    }
}
