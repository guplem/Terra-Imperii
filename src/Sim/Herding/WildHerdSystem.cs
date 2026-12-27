using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Sim.Herding;

/// <summary>
/// The life of the wild herds. Each one thinks once in a second, and one with nobody near thinks less often. So a land full of
/// animals costs almost nothing.
/// </summary>
public sealed class WildHerdSystem : ISystem
{
    private const int Interval = World.TicksPerSecond;

    /// <summary>With nobody in this distance, a herd thinks in each fifth second.</summary>
    private const int Alone = 90_000;
    private const int Slow = 5;

    /// <summary>Between two walks, in ticks.</summary>
    private const int LeastRest = 250;
    private const int MostRest = 900;

    /// <summary>A herd moves its home when a house stands so near.</summary>
    private const int Quiet = 38_000;
    private const int Tries = 6;

    /// <summary>How far a herd goes in one walk to a home that is far away.</summary>
    private const int Stage = 48_000;

    public void Tick(World world)
    {
        if (world.Now % Calendar.TicksPerYear == 0 && world.Now > 0)
        {
            HerdStage.Arrive(world);
        }
        Position[]? people = null;
        OpenLand? land = null;
        foreach (var (entity, herd) in world.All<WildHerd>())
        {
            if ((world.Now + entity.Id) % Interval != 0)
            {
                continue;
            }
            people ??= [.. world.All<Citizen>().Select(item => world.Get<Position>(item.Entity))];
            var at = Herds.At(herd, world.Now);
            var danger = Danger(world, herd, at, people, out var isAlone);
            if (isAlone && (world.Now + entity.Id) / Interval % Slow != 0)
            {
                continue;
            }
            Think(world, entity, herd, at, danger, land ??= new(world));
        }
    }

    private static void Think(World world, Entity entity, WildHerd herd, Position at, Position? danger, OpenLand land)
    {
        if (herd.Day != WildHerds.Today(world))
        {
            world.Set(entity, herd = WildHerds.Wake(herd, WildHerds.Today(world)));
        }
        if (danger is not null && !herd.IsRunning(world.Now))
        {
            WildHerds.Scare(world, entity, danger, world.Now, land);
        }
        else if (danger is null && WildHerds.IsRested(herd, world.Now, LeastRest + (int)((world.Now + (entity.Id * 97L)) / Interval % (MostRest - LeastRest))) && !Clock.IsNight(world.Now))
        {
            Walk(world, entity, herd, at, land);
        }
        if (at != world.Get<Position>(entity))
        {
            world.Set(entity, at);
        }
    }

    // To other grass around the home. When people built there, the herd looks for another home.
    private static void Walk(World world, Entity entity, WildHerd herd, Position at, OpenLand land)
    {
        var isDisturbed = !land.IsQuiet(herd.Home, Quiet);
        var isAway = !Reach.Near(at, herd.Home, Math.Max(herd.Life.Range * 2, Stage));
        for (var i = 0; i < Tries; i++)
        {
            var (middle, range) = isDisturbed ? (at, Stage) : isAway ? (Toward(at, herd.Home), herd.Life.Range / 2) : (herd.Home, herd.Life.Range);
            var to = new Position(middle.X + world.Random.Next((2 * range) + 1) - range, middle.Z + world.Random.Next((2 * range) + 1) - range);
            if ((isAway || (land.IsQuiet(to, Quiet * 2 / 3) && land.HasRoom(to, herd.Kind.Apart))) && land.HasWay(at, to))
            {
                var isHome = isDisturbed && land.IsQuiet(to, Quiet);
                WildHerds.Go(world, entity, isHome ? herd with { Home = to } : herd, at, to, world.Now, herd.Kind.Pace);
                return;
            }
        }
        // Nothing fits, so it waits as after a walk. A river on the way to a far home is a good reason to live here.
        world.Set(entity, herd with { Home = isAway ? at : herd.Home, From = at, To = at, Since = world.Now, Until = world.Now, Flees = false });
    }

    private static Position Toward(Position from, Position to)
    {
        var length = Math.Max(1, WholeMath.Root(Herds.Apart(from, to)));
        return new(from.X + (int)((to.X - from.X) * (long)Stage / length), from.Z + (int)((to.Z - from.Z) * (long)Stage / length));
    }

    // The nearest person who is too near to one of the animals.
    private static Position? Danger(World world, WildHerd herd, Position at, Position[] people, out bool isAlone)
    {
        isAlone = true;
        var fear = herd.Life.Fear;
        var (danger, nearest) = (default(Position?), (long)fear * fear);
        foreach (var person in people)
        {
            var apart = Herds.Apart(person, at);
            isAlone &= apart > (long)Alone * Alone;
            var edge = (long)fear + Herds.Radius(herd.Kind);
            if (apart <= edge * edge && Herds.Nearest(herd, person, world.Now) is >= 0 and var animal
                && Herds.Apart(person, Herds.Spot(herd, animal, world.Now)) is var near && near < nearest)
            {
                (danger, nearest) = (person, near);
            }
        }
        return danger;
    }
}
