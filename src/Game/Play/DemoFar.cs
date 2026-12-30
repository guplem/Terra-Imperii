using System.Globalization;
using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>A store, two huts and a well far from the first homes. `--far=130` gives the distance in cells of two metres.</summary>
internal static class DemoFar
{
    public static void Prepare(SimWorld world, Action finish)
    {
        var far = int.Parse(Arguments.Value("far") ?? "130", CultureInfo.InvariantCulture);
        // On some lands, a river or the edge lies on one side.
        var side = new[] { far, -far }.FirstOrDefault(east => Demo.Near(world, BuildingType.Store, east, 0, 0, farthest: 30) is not null, far);
        var stores = world.Ours<Building>().Where(item => item.Component.Role == Role.Store).Select(item => item.Entity).ToArray();
        foreach (var (type, column, row) in new[] { (BuildingType.Store, 0, 0), (BuildingType.Hut, -8, 10), (BuildingType.Hut, 6, 10), (BuildingType.DugWell, 12, 0) })
        {
            if (Demo.Near(world, type, side + column, row, 0) is { } draft)
            {
                OrderSystem.Give(world, draft.Order);
                world.Tick();
            }
        }
        finish();
        foreach (var (store, _) in world.Ours<Building>().Where(item => item.Component.Role == Role.Store && !stores.Contains(item.Entity)))
        {
            world.Set(store, new Stock(Amounts.Of((Good.Stone, 40), (Good.Bread, 6))));
        }
    }
}
