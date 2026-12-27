using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Hunting;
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

    private readonly OpenLand _land = new();

    // Only for one tick.
    private readonly List<Position> _people = [];

    public void Tick(World world)
    {
        if (world.Now % Calendar.TicksPerYear == 0 && world.Now > 0)
        {
            HerdStage.Arrive(world);
        }
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (stone, thrown) in world.All<FlyingStone>())
        {
            if (world.Now >= thrown.Lands + FlyingStone.Stays)
            {
                world.Destroy(stone);
            }
        }
        var herds = world.All<WildHerd>();
        if (herds.Count == 0)
        {
            return;
        }
        _people.Clear();
        foreach (var (person, _) in world.All<Citizen>())
        {
            _people.Add(world.Get<Position>(person));
        }
        foreach (var (entity, herd) in herds)
        {
            var at = Herds.At(herd, world.Now);
            var danger = Danger(world, herd, at, out var isAlone);
            if (!isAlone || ((world.Now / Interval) + entity.Id) % Slow == 0)
            {
                Think(world, entity, herd, at, danger);
            }
        }
    }

    private void Think(World world, Entity entity, WildHerd herd, Position at, Position? danger)
    {
        if (herd.Day != WildHerds.Today(world))
        {
            world.Set(entity, herd = WildHerds.Wake(herd, WildHerds.Today(world), Fallen(world, entity)));
        }
        if (danger is not null && !herd.IsRunning(world.Now))
        {
            WildHerds.Scare(world, entity, danger, world.Now, _land.Read(world));
        }
        else if (danger is null && WildHerds.IsRested(herd, world.Now, LeastRest + (int)((herd.Until + (entity.Id * 97L)) % (MostRest - LeastRest))) && !Clock.IsNight(world.Now))
        {
            Walk(world, entity, herd, at, _land.Read(world));
        }
        if (at != world.Get<Position>(entity))
        {
            world.Set(entity, at);
        }
    }

    // The animals that still lie in the grass keep their numbers, so a young one never looks like one that fell.
    private static int Fallen(World world, Entity herd) =>
        world.All<Prey>().Where(item => item.Component.Herd == herd.Id).Aggregate(0, (bits, item) => bits | (1 << item.Component.Animal));

    // To other grass around the home. When people built there, the herd looks for another home.
    private static void Walk(World world, Entity entity, WildHerd herd, Position at, OpenLand land)
    {
        var isDisturbed = !land.IsQuiet(herd.Home, Quiet);
        var isAway = !Reach.Near(at, herd.Home, Math.Max(herd.Life.Range * 2, Stage));
        for (var i = 0; i < Tries; i++)
        {
            var (middle, range) = isDisturbed ? (at, Stage) : isAway ? (Toward(at, herd.Home), herd.Life.Range / 2) : (herd.Home, herd.Life.Range);
            var to = new Position(middle.X + world.Random.Next((2 * range) + 1) - range, middle.Z + world.Random.Next((2 * range) + 1) - range);
            if (land.HasWay(at, to) && (isAway || (land.IsQuiet(to, Quiet * 2 / 3) && land.HasRoom(to, herd.Kind.Apart))))
            {
                var isHome = isDisturbed && land.IsQuiet(to, Quiet);
                WildHerds.Go(world, entity, isHome ? herd with { Home = to, Settled = world.Now } : herd, at, to, world.Now, herd.Kind.Pace);
                return;
            }
        }
        // Nothing fits, so it waits as after a walk. A river on the way to a far home is a good reason to live here.
        world.Set(entity, herd with { Home = isAway ? at : herd.Home, Settled = isAway ? world.Now : herd.Settled, From = at, To = at, Since = world.Now, Until = world.Now, Flees = false });
    }

    private static Position Toward(Position from, Position to)
    {
        var length = Math.Max(1, WholeMath.Root(Herds.Apart(from, to)));
        return new(from.X + (int)((to.X - from.X) * (long)Stage / length), from.Z + (int)((to.Z - from.Z) * (long)Stage / length));
    }

    // The nearest person who is too near to one of the animals.
    private Position? Danger(World world, WildHerd herd, Position at, out bool isAlone)
    {
        isAlone = true;
        var fear = herd.Life.Fear;
        var edge = (long)fear + Herds.Radius(herd.Kind);
        var (danger, nearest) = (default(Position?), (long)fear * fear);
        foreach (var person in _people)
        {
            var apart = Herds.Apart(person, at);
            isAlone &= apart > (long)Alone * Alone;
            if (apart <= edge * edge && Herds.Nearest(herd, person, world.Now) is >= 0 and var animal
                && Herds.Apart(person, Herds.Spot(herd, animal, world.Now)) is var near && near < nearest)
            {
                (danger, nearest) = (person, near);
            }
        }
        return danger;
    }
}
