using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>
/// A place for woodcutters needs logs before anybody works there. When no log is free for its site, its people cut one tree
/// and bring the first load of it. Other sites wait for the woodcutters. Else a town with no log never gets one: the cold
/// homes and the older sites take each log.
/// </summary>
internal sealed class FirstLogs(Ways ways, TreeMap trees, KnownBorders borders)
{
    /// <summary>The site is a place for woodcutters and misses logs that nobody brings yet. The trees that stand on it, and one that falls now, give logs too.</summary>
    public static bool Wants(World world, Ledger ledger, Entity site) =>
        world.Has<Site>(site) && world.Get<Building>(site).Role == Role.Wood && ledger.Room(site, Good.Wood) > 0
        && !world.All<Falling>().Any(item => item.Component.City == Ownership.Of(world, site))
        && !world.All<Felling>().Any(item => item.Component.Site == site.Id);

    /// <summary>Somebody of this site cuts a tree for it now. One tree is enough.</summary>
    public static bool IsCutting(World world, int city, Entity site) => Ownership.All<Errand>(world, city)
        .Any(item => item.Component.ForHome == 0 && FirstLoad.IsPromised(item.Component) && Crews.SiteOf(world, item.Entity) == site);

    /// <summary>The nearest tree that the woodcutters of this place could cut too, or null.</summary>
    public Entity? Tree(World world, Entity site, Func<int, bool> isTaken)
    {
        var door = Reach.Goal(world, site);
        var isFree = Woods.FreeFor(world, site, borders);
        var (best, found) = (Woods.Farthest + 1, default(Entity?));
        foreach (var (tree, cell) in trees.Read(world))
        {
            if (CostMap.Straight(cell, door) < best && Woods.MayReach(cell, door) && isFree(cell) && !world.Has<Felling>(tree) && !isTaken(tree.Id)
                && ways.Distance(world, cell, door) is var way && way < best)
            {
                (best, found) = (way, tree);
            }
        }
        return found;
    }
}
