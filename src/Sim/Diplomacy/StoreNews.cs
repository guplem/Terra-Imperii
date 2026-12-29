using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Sight;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>
/// What somebody saw in the stores of a city. A traveller of another city has it as a component until the way home ends.
/// Then it is the news of that city, a component of its own entity.
/// </summary>
/// <param name="City">The city that knows it.</param>
/// <param name="Of">The city with the stores.</param>
/// <param name="Seen">The tick.</param>
/// <param name="Held">The goods in the stores.</param>
/// <param name="All">Each traded good in the whole city, also outside the stores.</param>
/// <param name="Wood">All its wood.</param>
/// <param name="WantedWood">The wood that it wants to have. See <see cref="Supply.Usual"/>.</param>
/// <param name="FoodDays">See <see cref="Pantry.FoodDays"/>.</param>
/// <param name="FuelDays">See <see cref="Pantry.FuelDays"/>.</param>
public sealed record StoreNews(int City, int Of, long Seen, Amounts Held, Amounts All, int Wood, int WantedWood, int FoodDays, int FuelDays)
{
    /// <summary>The stores as they are now.</summary>
    internal static StoreNews Look(World world, int city, int of) => new(
        city, of, world.Now,
        Amounts.Of([.. GoodKinds.Traded.Union(GoodKinds.Foods).Select(good => (good, JourneySteps.InStores(world, of, good)))]),
        Amounts.Of([.. GoodKinds.Traded.Select(good => (good, Pantry.Count(world, of, good)))]), Pantry.Wood(world, of), Supply.Usual(world, of, Good.Wood),
        Pantry.FoodDays(world, 0, of), Pantry.FuelDays(world, of));

    /// <summary>The last news of the city, or null when nobody was ever there.</summary>
    internal static StoreNews? Last(World world, int city, int of) => Find(world, city, of).News;

    /// <summary>The traveller stands at the store and looks. Nobody else of the city sees what lies there, also not the player.</summary>
    internal static void Note(World world, Entity traveller, int of)
    {
        var city = Ownership.Of(world, traveller);
        if (city != of && !Vision.Of(world).IsAbsolute)
        {
            world.Set(traveller, Look(world, city, of));
        }
    }

    /// <summary>The traveller is home and tells it.</summary>
    internal static void Tell(World world, Entity traveller)
    {
        if (!world.TryGet<StoreNews>(traveller, out var story))
        {
            return;
        }
        world.Remove<StoreNews>(traveller);
        var (entity, news) = Find(world, story.City, story.Of);
        if (news == null || news.Seen < story.Seen)
        {
            world.Set(news == null ? world.Create() : entity, story);
        }
    }

    private static (Entity Entity, StoreNews? News) Find(World world, int city, int of)
    {
        foreach (var (entity, news) in world.All<StoreNews>())
        {
            if (news.City == city && news.Of == of && !world.Has<Citizen>(entity))
            {
                return (entity, news);
            }
        }
        return default;
    }
}
