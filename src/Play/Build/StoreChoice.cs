using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;

namespace Terra.Play.Build;

/// <summary>Which store helps when a good has no room.</summary>
internal static class StoreChoice
{
    /// <summary>The store with the most room for the good that the player can build now, or null when none is open.</summary>
    public static BuildingType? For(World world, Good good)
    {
        var people = Culture.PeopleOf(world);
        return people.All(Role.Store).Where(type => people.Of(type).Stores(good) && KnowledgeRules.Check(world, type, Ownership.FirstCity) == Refusal.None)
            .OrderByDescending(type => people.Of(type).ShelfLimitOf(good)).Select(type => (BuildingType?)type).FirstOrDefault();
    }

    /// <summary>Somebody builds a store for the good already, so the player waits for it.</summary>
    public static bool IsPlanned(World world, Good good) =>
        world.Ours<Building>().Any(item => world.Has<Site>(item.Entity) && item.Component.Role == Role.Store && item.Component.Kind.Stores(good));
}
