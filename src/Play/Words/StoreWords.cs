using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What a store says about the homes that are nearest to it.</summary>
public static class StoreWords
{
    /// <summary>Who lives near it, and for how long their food lasts. With one store it is null, because the top bar says the same.</summary>
    public static string? Near(World world, Texts texts, Entity store) => world.TryGet<StoreNeed>(store, out var need) && need.People > 0
        ? texts["store.near", need.People, CityWords.Days(texts, NearStore.FoodDays(world, store))] : null;
}
