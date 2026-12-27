using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>Prepares a bridge near the first village, with some homes to build on the other bank.</summary>
internal static class DemoBridge
{
    private const int Farthest = 70;
    private const int Homes = 4;

    /// <param name="world">The world with its rules.</param>
    /// <param name="progress">From 0 to 1000. Below 1000, the goods for the next part are there, and people build it.</param>
    public static void Order(SimWorld world, int progress)
    {
        if (Find(world, Type) is not { } bridge)
        {
            Godot.GD.PushWarning("The scene has no place for a bridge.");
            return;
        }
        // The city has its first knowledge after one tick.
        world.Tick();
        KnowledgeRules.Teach(world, new[] { KnowledgeRules.Lacks(world, bridge.Type) }.OfType<PieceKind>().Select(kind => kind.Piece));
        OrderSystem.Give(world, new PlaceBridge(bridge.Type, bridge.Entrance, bridge.Turn, bridge.Builders));
        world.Tick();
        var (site, _) = world.All<Building>().First(item => item.Component.Type == bridge.Type);
        foreach (var (tree, felling) in world.All<Felling>().Where(item => item.Component.Site == site.Id).ToList())
        {
            world.Destroy(tree);
        }
        var middle = bridge.Middle;
        Godot.GD.Print($"BRIDGE {middle.X / 1000f:0.0},{middle.Z / 1000f:0.0} turn {bridge.Turn}, {bridge.Length} cells");
        if (progress >= 1000)
        {
            world.Remove<Site>(site);
            world.Remove<Stock>(site);
            world.Tick();
            Settle(world, bridge);
            return;
        }
        world.Set(site, new Stock(bridge.Kind.Cost));
        world.Set(site, new WorkDone((int)(bridge.Kind.Work * (long)progress / 1000)));
    }

    /// <summary>`--bridge-type=StoneBridge` asks for another bridge than the first one.</summary>
    public static BuildingType Type => Enum.TryParse<BuildingType>(Arguments.Value("bridge-type"), out var type) ? type : BuildingType.Footbridge;

    // The nearest place for a bridge of a usual length.
    public static Building? Find(SimWorld world, BuildingType type)
    {
        var start = Cell.Of(world.All<SimLand>()[0].Component.Start);
        return Enumerable.Range(-Farthest, (2 * Farthest) + 1)
            .SelectMany(c => Enumerable.Range(-Farthest, (2 * Farthest) + 1).Select(r => (C: c, R: r)))
            .OrderBy(at => (at.C * at.C) + (at.R * at.R))
            .SelectMany(at => Enumerable.Range(0, 4).Select(turn => (Cell: new Cell(start.C + at.C, start.R + at.R), Turn: turn)))
            .Where(at => (at.Cell.C + at.Cell.R) % 3 == 0)
            .Select(at => Crossings.Plan(world, type, at.Cell, at.Turn))
            .FirstOrDefault(plan => plan.Length >= 7 && Placement.Check(world, plan, Ownership.FirstCity) == Refusal.None);
    }

    // The homes stand beyond the far end, so their wood must cross the water.
    private static void Settle(SimWorld world, Building bridge)
    {
        var (dc, dr) = bridge.Turn switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };
        var start = Cell.Of(world.All<SimLand>()[0].Component.Start);
        var middle = Cell.Of(bridge.Middle);
        for (var i = 0; i < Homes; i++)
        {
            var (ahead, aside) = ((bridge.Length / 2) + 7 + (i / 2 * 7), (i % 2 * 12) - 6);
            var (east, south) = (middle.C + (dc * ahead) + (dr * aside) - start.C, middle.R + (dr * ahead) + (dc * aside) - start.R);
            if (Demo.Near(world, BuildingType.Hut, east, south, bridge.Turn, 12) is { } home)
            {
                OrderSystem.Give(world, home.Order);
                world.Tick();
            }
        }
    }
}
