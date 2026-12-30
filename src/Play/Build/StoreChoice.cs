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
    /// <summary>The store with the most room for the good that the player can build now, or null when none is open. When two are equal, it is the general one.</summary>
    public static BuildingType? For(World world, Good good)
    {
        var people = Culture.PeopleOf(world);
        return people.All(Role.Store).Where(type => people.Of(type).Stores(good) && KnowledgeRules.Check(world, type, Ownership.FirstCity) == Refusal.None)
            .OrderByDescending(type => Math.Min(people.Of(type).ShelfLimitOf(good), ShelfRules.MostInAStore(people.Of(type), good))).ThenBy(type => people.Of(type).Keeps.Count > 0).Select(type => (BuildingType?)type).FirstOrDefault();
    }

    /// <summary>A store of the city can still take the good, so more people or a shorter way help more than another shelf.</summary>
    public static bool HasRoom(World world, Good good) =>
        world.Ours<Building>().Any(item => item.Component.Kind.Stores(good) && Storage.IsStore(world, item.Entity) && Storage.Room(world, item.Entity, good) > 0);

    /// <summary>Somebody builds a store for the good already, so the player waits for it.</summary>
    public static bool IsPlanned(World world, Good good) =>
        world.Ours<Building>().Any(item => world.Has<Site>(item.Entity) && item.Component.Role == Role.Store && item.Component.Kind.Stores(good));
}
