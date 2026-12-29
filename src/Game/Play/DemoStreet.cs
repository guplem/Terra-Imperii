using Terra.Sim.Buildings;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

// The same street two times, so a picture can compare the first buildings with the ones that replace them.
internal static partial class Demo
{
    private static readonly (BuildingType Mud, BuildingType Timber, int East, int South, int Turn)[] Street =
    [
        (BuildingType.Shrine, BuildingType.TimberTemple, 1, -13, 0),
        (BuildingType.Hut, BuildingType.TimberHouse, -8, -12, 0), (BuildingType.Hut, BuildingType.TimberHouse, 9, -12, 0), (BuildingType.Hut, BuildingType.TimberHouse, 15, -11, 0),
        (BuildingType.Shelter, BuildingType.Store, -4, 13, 2), (BuildingType.Hut, BuildingType.TimberHouse, 3, 13, 2), (BuildingType.Hut, BuildingType.TimberHouse, 9, 14, 2),
        (BuildingType.Hut, BuildingType.TimberHouse, 14, 5, 1), (BuildingType.FieldChest, BuildingType.Farm, 26, -4, 1),
        (BuildingType.GatherersCamp, BuildingType.School, -15, -10, 0), (BuildingType.ChoppingPlace, BuildingType.Weaver, -16, 12, 2),
        (BuildingType.Oven, BuildingType.Mill, -16, 1, 3), (BuildingType.Potter, BuildingType.Sheepfold, 18, 15, 2),
    ];

    private static void AddStreet(SimWorld world, bool isTimber)
    {
        Order(world, Street.Select(place => (isTimber ? place.Timber : place.Mud, place.East, place.South, place.Turn)));
        Finish(world);
        foreach (var (store, _) in world.All<Building>().Where(item => item.Component.Type == BuildingType.Store))
        {
            // Enough to build one more thing there.
            world.Set(store, new Stock(Saved.With(Good.Clay, 20)));
        }
    }
}
