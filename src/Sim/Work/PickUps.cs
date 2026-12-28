using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Work;

/// <summary>A pick-up point has no room for the next piece of work since this tick, although a store could take the goods.</summary>
public sealed record Full(long Since);

/// <summary>The places that make goods. The goods wait there for a carrier: logs in a camp, stones in a quarry, sacks in a farm.</summary>
public static class PickUps
{
    /// <summary>Keeps <see cref="Full"/> true, and gives the full places. The oldest one comes first.</summary>
    internal static IReadOnlyList<(Entity Place, long Since)> Watch(World world, int city)
    {
        List<(Entity, long)> all = [];
        foreach (var (place, building) in Ownership.All<Building>(world, city))
        {
            var isKnown = world.TryGet<Full>(place, out var full);
            if (IsFull(world, city, place, building))
            {
                if (!isKnown)
                {
                    world.Set(place, full = new(world.Now));
                }
                all.Add((place, full!.Since));
            }
            else if (isKnown)
            {
                world.Remove<Full>(place);
            }
        }
        return [.. all.OrderBy(item => item.Item2).ThenBy(item => item.Item1.Id)];
    }

    private static bool IsFull(World world, int city, Entity place, Building building)
    {
        var kind = building.Kind;
        for (var i = 0; i < kind.Recipes.Count; i++)
        {
            if (IsFull(world, city, place, kind.Recipes[i].Out, Gains.Batch(world, city, kind.Recipes[i])))
            {
                return true;
            }
        }
        return IsFull(world, city, place, kind.Gathers, 1);
    }

    /// <summary>The place stops soon, because the next piece of this good has no room there.</summary>
    internal static bool IsFull(World world, int city, Entity place, Good good) =>
        IsFull(world, city, place, good, world.Get<Building>(place).Kind.RecipeFor(good) is { } recipe ? Gains.Batch(world, city, recipe) : 1);

    private static bool IsFull(World world, int city, Entity place, Good good, int batch) =>
        good != Good.None && GoodKinds.Of(good).Stored && Storage.IsReady(world, place) && Storage.Held(world, place, good) > 0
            && Storage.Room(world, place, good) < batch
            && StoreWork.Ready(world, city).Exists(store => Storage.Room(world, store, good) > 0);
}
