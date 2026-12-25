using Godot;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Play;

// The deep water in a script.
internal sealed partial class Robot
{
    private const int Farthest = 60;
    private const int Widest = 10;

    // `swim:0` and `swim:1` are the two banks of the deep water that is the nearest to the village.
    private static Vector2 Swim(Sim.Core.World world, int number)
    {
        var land = world.All<SimLand>()[0].Component;
        var ways = new Ways();
        var start = Cell.Of(land.Start);
        foreach (var bank in Around(start).Where(cell => ways.CanReach(world, start, cell)).OrderBy(cell => new Vector2(cell.C - start.C, cell.R - start.R).Length()))
        {
            foreach (var (c, r) in ((int, int)[])[(1, 0), (0, 1), (-1, 0), (0, -1)])
            {
                var wide = Enumerable.Range(1, Widest).TakeWhile(i => land.IsDeep(bank.C + (c * i), bank.R + (r * i))).Count();
                var other = new Cell(bank.C + (c * (wide + 1)), bank.R + (r * (wide + 1)));
                if (wide is >= 3 and < Widest && ways.CanReach(world, start, other))
                {
                    var at = (number == 0 ? bank : other).Center;
                    return new(at.X / 1000f, at.Z / 1000f);
                }
            }
        }
        throw new InvalidOperationException("There is no deep water with two banks near the village.");
    }

    private bool IsTrueOfWater(string fact, int number) => fact == "wet"
        ? play.World.Has<Wet>(new(direct.Person))
        : SwimRules.IsInDeepWater(play.World, play.World.Get<Position>(new(direct.Person))) == (number != 0);

    // The pictures of a script, while its next steps go on.
    private async Task Film(string name, int count, float seconds)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{name}{i:D2}.png");
            await Seconds(seconds);
        }
    }

    private static IEnumerable<Cell> Around(Cell middle) =>
        from r in Enumerable.Range(-Farthest, (2 * Farthest) + 1)
        from c in Enumerable.Range(-Farthest, (2 * Farthest) + 1)
        select new Cell(middle.C + c, middle.R + r);
}
