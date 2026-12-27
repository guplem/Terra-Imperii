using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Herding;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using SimWorld = Terra.Sim.Core.World;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>`--hunt=Deer` (or `Rabbits`, or `WildPigs`): a ready hunters' camp with spears, and a herd near it, for a picture of a hunt.</summary>
internal static class DemoHunt
{
    // In metres from the door of the camp.
    private const int Nearest = 42;
    private const int Farthest = 90;

    /// <summary>Trees around the herd hide it from the player.</summary>
    private const int Open = 11;

    public static void Prepare(SimWorld world, Action finish)
    {
        if (Arguments.Value("hunt") is not { } kind)
        {
            return;
        }
        OrderSystem.Give(world, (Demo.Near(world, BuildingType.HuntersCamp, -30, 26, 0) ?? throw new InvalidOperationException("The scene has no place for a hunters' camp.")).Order);
        world.Tick();
        finish();
        var (camp, building) = world.Ours<Building>().First(item => item.Component.Type == BuildingType.HuntersCamp);
        world.Set(camp, new Stock(Amounts.Of((Good.WoodSpear, 1), (Good.StoneSpear, 2))));
        var type = Enum.Parse<HerdType>(kind);
        if (Spot(world, building.Entrance.Center) is { } home)
        {
            WildHerds.Add(world, type, home, HerdKinds.Of(type).Most - 2, 2);
        }
    }

    private static Position? Spot(SimWorld world, Position door)
    {
        var land = world.All<Sim.Terrain.Land>()[0].Component;
        var trees = world.All<Tree>().Select(item => world.Get<Position>(item.Entity)).ToArray();
        for (var far = Nearest; far <= Farthest; far += 6)
        {
            for (var turn = 0; turn < 360; turn += 15)
            {
                var (x, z) = (door.X + (int)(Math.Cos(turn * Math.PI / 180) * far * 1000), door.Z + (int)(Math.Sin(turn * Math.PI / 180) * far * 1000));
                var at = new Position(x, z);
                if (land.Has(Cell.Of(at)) && land.GroundAt(x, z) == Ground.Grass && land.StepCost(Cell.Of(at).C, Cell.Of(at).R) > 0
                    && !Near(trees, at, Open) && !Near(world.All<Building>().Select(item => item.Component.Middle), at, 24))
                {
                    return at;
                }
            }
        }
        return null;
    }

    private static bool Near(IEnumerable<Position> places, Position at, int metres) => places.Any(place => Math.Abs(place.X - at.X) < metres * 1000 && Math.Abs(place.Z - at.Z) < metres * 1000);
}
