using Terra.Play.Cities;
using Terra.Play.Pets;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Money;
using Terra.Sim.Lives;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;

namespace Terra.Play.Selections;

/// <summary>What a thing of the world is for the player.</summary>
public enum Thing : byte
{
    None,
    Adult,
    Child,
    Building,
    Site,

    /// <summary>People take this building down.</summary>
    Demolition,
    Pile,
    Cart,
    Tree,
    Stone,

    /// <summary>A bush, high grass or small stones: people gather it by hand.</summary>
    Wild,
    Grave,

    /// <summary>Wild animals. A click on one of them means the whole herd.</summary>
    Herd,

    /// <summary>A dog or a cat of a family. The rules do not know it, so its number is below zero.</summary>
    Pet,
}

/// <summary>
/// A thing with its type of building. Two huts have the same kind, but a hut and a mill do not. A thing of another
/// city has another kind too, because the player can only look at it.
/// </summary>
/// <param name="HasJobs">People can work in it. The same type can have jobs in one people and none in another.</param>
public readonly record struct Kind(Thing Thing, BuildingType Type = default, bool IsForeign = false, bool HasJobs = false, Civilization Builders = default)
{
    /// <summary>What the building is for the city, or none.</summary>
    public Role Role => IsBuilt ? BuildingKinds.RoleOf(Type) : Role.None;

    public bool IsPerson => Thing is Thing.Adult or Thing.Child;

    /// <summary>It has a place in the city: a building, its site, or what is left of it.</summary>
    public bool IsBuilt => Thing is Thing.Building or Thing.Site or Thing.Demolition;

    public static Kind Of(World world, int id)
    {
        if (id < 0)
        {
            return PetList.Find(world, id) is { } pet ? new(Thing.Pet, default, pet.City != Ownership.FirstCity) : default;
        }
        var entity = new Entity(id);
        if (world.TryGet<Citizen>(entity, out var citizen))
        {
            return new(Body.IsAdult(citizen, world.Now) ? Thing.Adult : Thing.Child, default, world.IsForeign(id));
        }
        if (world.TryGet<Building>(entity, out var building))
        {
            return new(world.Has<Site>(entity) ? Thing.Site : world.Has<Demolition>(entity) ? Thing.Demolition : Thing.Building, building.Type, world.IsForeign(id), Shops.Jobs(world, entity) > 0, building.Builders);
        }
        return world.Has<Pile>(entity) || world.Has<Carrier>(entity)
            ? new(world.Has<Pile>(entity) ? Thing.Pile : Thing.Cart, default, world.IsForeign(id))
            : new(world.Has<Tree>(entity) ? Thing.Tree
            : world.Has<StoneOutcrop>(entity) ? Thing.Stone
            : world.Has<Wild>(entity) ? Thing.Wild
            : world.Has<WildHerd>(entity) ? Thing.Herd
            : world.TryGet<Grave>(entity, out var grave) && grave.IsLaid && world.Has<Position>(entity) ? Thing.Grave
            : Thing.None);
    }

    /// <summary>A click on a plant of a field means its farm.</summary>
    public static int Owner(World world, int id) =>
        world.TryGet<Plot>(new(id), out var plot) ? plot.Farm : id;
}
