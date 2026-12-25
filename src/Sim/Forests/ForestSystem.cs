using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Forests;

/// <summary>
/// Trees fall, and the forest comes back. A new tree grows where an old one stood, when another tree is near enough to give
/// a seed. So a cut wood grows again from its edges, and no wood ever takes the open land of a city.
/// </summary>
public sealed class ForestSystem(Ways ways) : ISystem
{
    /// <summary>A seed goes this far, in millimetres.</summary>
    internal const int SeedReach = 40_000;

    // The system looks at one stump and at one young tree each time. With more of them, each one waits a little longer.
    private const int Pause = 20;

    public void Tick(World world)
    {
        foreach (var (entity, _) in world.All<Falling>())
        {
            if (world.Now - world.Get<Stump>(entity).Since >= Falling.Ticks)
            {
                FirstLoad.Give(world, ways, entity, Fells.End(world, entity));
            }
        }
        if (world.Now % Pause != 0)
        {
            return;
        }
        var turn = world.Now / Pause;
        var saplings = world.All<Sapling>();
        if (saplings.Count > 0)
        {
            var (entity, sapling) = saplings[(int)(turn % saplings.Count)];
            Grow(world, entity, sapling);
        }
        var stumps = world.All<Stump>();
        if (stumps.Count > 0)
        {
            var (entity, stump) = stumps[(int)(turn % stumps.Count)];
            Sprout(world, entity, stump);
        }
    }

    private static void Grow(World world, Entity entity, Sapling sapling)
    {
        if (sapling.Grown(world.Now) == 1000)
        {
            world.Remove<Sapling>(entity);
            world.Set(entity, new Tree(sapling.Kind, sapling.SizePermille, sapling.Turn));
        }
    }

    private static void Sprout(World world, Entity entity, Stump stump)
    {
        if (!stump.Stands(world.Now) && !world.Has<Rotten>(entity))
        {
            world.Set(entity, new Rotten());
        }
        if (stump.Stands(world.Now) || Clock.IsWinter(world.Now) || world.Has<Falling>(entity))
        {
            return;
        }
        var place = world.Get<Position>(entity);
        if (!IsNearABuilding(world, Cell.Of(place)) && world.All<Tree>().Any(item => Reach.Near(place, world.Get<Position>(item.Entity), SeedReach)))
        {
            world.Remove<Stump>(entity);
            world.Remove<Rotten>(entity);
            world.Set(entity, new Sapling(stump.Kind, 750 + world.Random.Next(501), world.Random.Next(360), world.Now));
        }
    }

    private static bool IsNearABuilding(World world, Cell cell) => world.All<Building>().Any(item => Fells.IsNear(item.Component, cell));
}
