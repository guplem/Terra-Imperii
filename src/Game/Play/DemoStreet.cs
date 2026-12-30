using System.Globalization;
using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

// The same street in the three stages of the city, so a picture can compare the first buildings with the ones that replace them.
internal static partial class Demo
{
    /// <summary>One place of the street: what stands there in the village, in the town and in the city.</summary>
    private readonly record struct Plot(BuildingType Mud, BuildingType Timber, BuildingType Brick, int East, int South, int Turn);

    private static readonly Plot[] Street =
    [
        new(BuildingType.Shrine, BuildingType.TimberTemple, BuildingType.Temple, 1, -13, 0),
        new(BuildingType.Hut, BuildingType.TimberHouse, BuildingType.BrickHouse, -8, -12, 0), new(BuildingType.Hut, BuildingType.TimberHouse, BuildingType.BrickHouse, 9, -12, 0), new(BuildingType.Hut, BuildingType.TimberHouse, BuildingType.BrickHouse, 15, -11, 0),
        new(BuildingType.Shelter, BuildingType.Store, BuildingType.Warehouse, -4, 13, 2), new(BuildingType.Hut, BuildingType.TimberHouse, BuildingType.BrickHouse, 4, 13, 2), new(BuildingType.Hut, BuildingType.TimberHouse, BuildingType.BrickHouse, 10, 14, 2),
        new(BuildingType.Hut, BuildingType.TimberHouse, BuildingType.BrickHouse, 14, 5, 1), new(BuildingType.FieldChest, BuildingType.Farm, BuildingType.EstateFarm, 26, -4, 1),
        new(BuildingType.GatherersCamp, BuildingType.School, BuildingType.School, -15, -10, 0), new(BuildingType.ChoppingPlace, BuildingType.Weaver, BuildingType.Kiln, -16, 12, 2),
        new(BuildingType.Oven, BuildingType.Mill, BuildingType.Bakery, -16, 1, 3), new(BuildingType.Potter, BuildingType.Sheepfold, BuildingType.Market, 18, 15, 2),
    ];

    private static void AddStreet(SimWorld world, Func<Plot, BuildingType> stage)
    {
        TeachFor(world, Street.Select(stage));
        Order(world, Street.Select(place => (stage(place), place.East, place.South, place.Turn)));
        Finish(world);
        foreach (var (store, _) in world.All<Building>().Where(item => item.Component.Type is BuildingType.Store or BuildingType.Warehouse))
        {
            // Enough to build one more thing there.
            world.Set(store, new Stock(Saved.With(Good.Clay, 20)));
        }
    }

    /// <summary>`--bricks=60` fills the stores, so a robot sees a red roof in a short time.</summary>
    private static void AddBricks(SimWorld rules)
    {
        if (Arguments.Value("bricks") is { } bricks)
        {
            foreach (var (store, stock) in rules.Ours<Stock>().Where(item => Storage.IsStore(rules, item.Entity)).ToArray())
            {
                rules.Set(store, stock with { Held = stock.Held.With(Good.Bricks, int.Parse(bricks, CultureInfo.InvariantCulture)) });
            }
        }
    }
}
