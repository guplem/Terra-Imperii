using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>A stable beside the first village, and far away a heap of stone for the oxen (`--heap=Block` for blocks) and one of wood for the donkey.</summary>
internal static class DemoCarts
{
    private const int Far = 42;

    public static void Order(SimWorld world, int lean)
    {
        if (Demo.Near(world, BuildingType.Stable, 16, 14, 0, lean: lean) is { } draft)
        {
            OrderSystem.Give(world, draft.Order);
            world.Tick();
        }
    }

    public static void Fill(SimWorld world)
    {
        foreach (var (tree, _) in world.All<Felling>())
        {
            world.Destroy(tree);
        }
        var stable = world.All<Building>().First(item => item.Component.Role == Role.Stable);
        world.Set(stable.Entity, new Stock(stable.Component.Kind.Fodder));
        world.Tick();
        var start = Cell.Of(world.All<SimLand>()[0].Component.Start);
        foreach (var (store, _) in world.All<Building>().Where(item => item.Component.Role == Role.Store))
        {
            var held = world.Get<Stock>(store).Held;
            world.Set(store, new Stock(held.With(Good.Stone, -held[Good.Stone]).With(Good.Wood, 8 - held[Good.Wood])));
        }
        Heap(world, new(start.C + Far, start.R + 12), Enum.TryParse<Good>(Arguments.Value("heap"), out var good) ? good : Good.Stone, 24);
        Heap(world, new(start.C - Far, start.R + 6), Good.Wood, 6);
    }

    // On the nearest ground where a cart can go.
    private static void Heap(SimWorld world, Cell wish, Good good, int amount)
    {
        var roads = new Ways().For(Travel.Wheels);
        var cart = Cell.Of(world.All<Carrier>()[0].Component.Poles);
        var place = Enumerable.Range(-12, 25).SelectMany(c => Enumerable.Range(-12, 25).Select(r => new Cell(wish.C + c, wish.R + r)))
            .OrderBy(cell => Math.Abs(cell.C - wish.C) + Math.Abs(cell.R - wish.R)).FirstOrDefault(cell => roads.CanReach(world, cart, cell), wish);
        Piles.Drop(world, place.Center, good, amount);
    }
}
