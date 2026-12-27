using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Sim.Wilds;

/// <summary>What a city wants from its land, the most urgent good first.</summary>
internal static class WildNeeds
{
    // In hundredths of a day, the same as for the farms.
    private const int LittleFood = 300;

    /// <summary>The goods that the gatherers look for now. It is empty when more would only lie around.</summary>
    public static List<Good> Of(World world, int city)
    {
        List<(Good Good, int Urgency)> wanted = [];
        var isHungry = Pantry.FoodDays(world, 0, city) < LittleFood;
        foreach (var good in WildKinds.Goods)
        {
            var (missing, most) = Missing(world, city, good);
            if (missing <= 0)
            {
                continue;
            }
            // From 1 to 100 for a shelf that gets empty. A site that waits comes before all shelves, and hunger before all.
            var urgency = Math.Clamp(missing * 100 / Math.Max(1, most), 1, 100);
            urgency += GoodKinds.Of(good).Meal != null ? (isHungry ? 400 : 0) : Supply.Spare(world, city, good) < 0 ? 200 : 0;
            wanted.Add((good, urgency));
        }
        return [.. wanted.OrderByDescending(item => item.Urgency).ThenBy(item => item.Good).Select(item => item.Good)];
    }

    /// <summary>How the city stands with what its gatherers bring.</summary>
    public static SupplyLevel Level(World world, int city)
    {
        var wanted = Of(world, city);
        return wanted.Count == 0 ? SupplyLevel.Plenty
            : GoodKinds.Of(wanted[0]).Meal == null && Supply.Spare(world, city, wanted[0]) < 0 ? SupplyLevel.Low
            : SupplyLevel.Fine;
    }

    // The units that the city still takes, and all that it takes. What people already gather and carry counts as here.
    private static (int Missing, int Most) Missing(World world, int city, Good good)
    {
        var (room, most) = (0, 0);
        foreach (var (store, _) in Ownership.All<Building>(world, city))
        {
            if (Storage.IsStore(world, store))
            {
                room += Math.Max(0, Storage.Room(world, store, good));
                most += Storage.Limit(world, store, good);
            }
        }
        foreach (var (_, pile) in Ownership.All<Pile>(world, city))
        {
            room -= pile.Good == good ? pile.Amount : 0;
        }
        foreach (var (_, hands) in Ownership.All<Citizens.Hands>(world, city))
        {
            room -= hands.Holds(good);
        }
        foreach (var (person, errand) in Ownership.All<Errand>(world, city))
        {
            // Who is on the way comes back with a full basket.
            room -= errand is { Kind: ErrandKind.Gather, ForHome: 0 } && world.TryGet<Wild>(new(errand.To), out var wild) && wild.Kind.Good == good
                ? GoodKinds.Of(good).MostInLoad - world.Get<Citizens.Hands>(person).Holds(good) : 0;
        }
        if (GoodKinds.Of(good).Meal != null)
        {
            // The last basket must fit too, or half of it lies in the open.
            return (room >= GoodKinds.Of(good).MostInLoad ? room : 0, most);
        }
        // A shelf has room for more than the city needs. A site takes its goods without a store.
        var (spare, goal) = (Supply.Spare(world, city, good), Supply.Goal(world, city, good));
        return (spare < 0 ? -spare : Math.Min(room, goal - spare), Math.Max(1, goal));
    }
}
