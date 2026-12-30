using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>A yard and a granary beside each other, and an armory, once full and once empty. A player must see the difference from far.</summary>
internal static class DemoStores
{
    private static readonly (BuildingType Type, int East, int South)[] Places =
        [(BuildingType.Armory, 24, -24), (BuildingType.Armory, 34, -31), (BuildingType.Granary, 24, -15), (BuildingType.Granary, 34, -21), (BuildingType.Yard, 24, -4), (BuildingType.Yard, 32, -4)];

    public static void Prepare(SimWorld world, Action finish)
    {
        foreach (var (type, east, south) in Places)
        {
            if (Demo.Near(world, type, east, south, 0) is { } draft)
            {
                OrderSystem.Give(world, draft.Order);
                world.Tick();
            }
        }
        // The builders of a true city cut these trees first.
        foreach (var (tree, _) in world.All<Felling>().ToArray())
        {
            world.Destroy(tree);
        }
        finish();
        foreach (var (type, _, _) in Places.DistinctBy(place => place.Type))
        {
            var store = world.Ours<Building>().First(item => item.Component.Type == type);
            var all = GoodKinds.All.Where(store.Component.Kind.Stores).Select(good => (good, Storage.Limit(world, store.Entity, good)));
            world.Set(store.Entity, new Stock(Amounts.Of([.. all])));
        }
    }
}
