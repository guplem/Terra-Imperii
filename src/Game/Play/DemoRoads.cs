using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>More roads for a picture: `--roads=-20,20,10,35;10,35,30,35` has the cells of both ends of each one, from the first village.</summary>
internal static class DemoRoads
{
    public static void Order(SimWorld world)
    {
        var start = Cell.Of(world.All<SimLand>()[0].Component.Start);
        foreach (var road in Arguments.Value("roads")?.Split(';') ?? [])
        {
            int[] at = [.. road.Split(',').Select(number => int.Parse(number, System.Globalization.CultureInfo.InvariantCulture))];
            OrderSystem.Give(world, Draft.Road(world, new(start.C + at[0], start.R + at[1]), new(start.C + at[2], start.R + at[3])).Order);
            world.Tick();
        }
    }
}
