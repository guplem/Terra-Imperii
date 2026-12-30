using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Wilds;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// `--lacks=Wood`: the homes miss some logs for the winter, and the player sent everybody to a store. `--lacks=Food`: the stores
/// are empty, nothing grows in the land, and only a neighbor can help. So a robot can press the buttons of these notices.
/// </summary>
internal static class DemoLack
{
    public static SimWorld Prepared(SimWorld world)
    {
        if (Arguments.Value("lacks") is not { } lack)
        {
            return world;
        }
        var isWood = Enum.Parse<Good>(lack == "Food" ? nameof(Good.Bread) : lack) == Good.Wood;
        var homes = world.Ours<Household>().Select(item => item.Entity).ToArray();
        var stores = world.Ours<Building>().Where(item => Storage.IsStore(world, item.Entity)).Select(item => item.Entity).ToArray();
        foreach (var place in homes.Concat(stores))
        {
            world.Set(place, Stock.Empty);
        }

        // With two thirds of the wood, the rules do not hurry, so the choice of the player counts.
        world.Set(stores[0], new Stock(isWood ? Amounts.Of((Good.Bread, 200), (Good.Wood, homes.Length * Pantry.LogsPerWinterDay * 2 / 3)) : Amounts.Of((Good.Wood, 80))));
        if (!isWood)
        {
            foreach (var wild in world.All<Wild>().Select(item => item.Entity).Concat(world.All<WildHerd>().Select(item => item.Entity)).ToArray())
            {
                world.Destroy(wild);
            }
        }
        Pin(world, stores[0], isWood ? [] : Culture.PeopleOf(world).FoodChain);
        return world;
    }

    // These places get all their people, and everybody else goes to the store.
    private static void Pin(SimWorld world, Entity store, IReadOnlyList<Role> full)
    {
        var places = new Queue<Entity>(world.Ours<Building>().Where(item => full.Contains(item.Component.Role) && Storage.IsReady(world, item.Entity))
            .SelectMany(item => Enumerable.Repeat(item.Entity, item.Component.Kind.Jobs)));
        foreach (var person in world.Ours<Citizen>().Where(item => Body.IsAdult(item.Component, world.Now)).Select(item => item.Entity).ToArray())
        {
            world.Set(person, new Job((places.TryDequeue(out var place) ? place : store).Id, true));
        }
    }
}
