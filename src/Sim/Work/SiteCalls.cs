using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;

namespace Terra.Sim.Work;

/// <summary>
/// How many people have something to do at each site of a city now. The goods count when the city has them somewhere, and
/// never only when they lie on the site: else nobody would ever bring them. The first site takes its part before the older ones.
/// </summary>
internal static class SiteCalls
{
    /// <summary>One person does so much of a work, some half a minute, before a second one is a help.</summary>
    private const int Share = 3_000;

    /// <param name="world">The world.</param>
    /// <param name="ways">The ways.</param>
    /// <param name="foraging">What the land gives, when no place of the city has it.</param>
    /// <param name="firstLogs">The tree for a place of woodcutters, when no place of the city has a log for it.</param>
    /// <param name="city">The city.</param>
    /// <param name="people">Who can work. A site that none of them can walk to calls nobody, and goods that lie there do not count.</param>
    public static IReadOnlyList<(Entity Site, int People)> Of(World world, Ways ways, Foraging foraging, FirstLogs firstLogs, int city, IReadOnlyList<Entity> people)
    {
        Cell[] from = [.. people.Select(person => Cell.Of(world.Get<Position>(person)))];
        bool CanGo(Entity place) => Reach.Goal(world, place) is var goal && from.Any(cell => ways.CanReach(world, cell, goal));
        List<(Entity, int)> calls = [];
        foreach (var (old, _) in Ownership.All<Demolition>(world, city))
        {
            if (CanGo(old))
            {
                calls.Add((old, People(world, old, Up(Demolishing.Left(world, old), Share))));
            }
        }
        var sites = Ownership.All<Site>(world, city);
        if (sites.Count == 0)
        {
            return calls;
        }
        var trees = world.All<Felling>().GroupBy(item => item.Component.Site).ToDictionary(group => group.Key, group => group.Count());
        var ledger = new Ledger(world);
        var free = new int[GoodKinds.Count];
        var known = new bool[GoodKinds.Count];
        int Take(Good good, int units)
        {
            if (!known[(int)good])
            {
                (known[(int)good], free[(int)good]) = (true, Free(world, ledger, city, good, CanGo));
            }
            var here = Math.Min(units, free[(int)good]);
            free[(int)good] -= here;
            return here;
        }
        foreach (var site in SiteOrder.All(world, city))
        {
            if (!CanGo(site))
            {
                continue;
            }
            if (world.TryGet<Demolition>(site, out var old))
            {
                // Its goods are for the new building, so no newer site calls people for them.
                foreach (var good in GoodKinds.All.Where(good => old.Next!.Kind.Cost[good] > 0))
                {
                    Take(good, old.Next!.Kind.Cost[good]);
                }
                continue;
            }
            var work = trees.GetValueOrDefault(site.Id) + (Construction.CanBuild(world, site) ? Up(Construction.WorkNow(world, site), Share) : 0);
            foreach (var good in GoodKinds.All)
            {
                if (Storage.Room(world, site, good) is not (> 0 and var room))
                {
                    continue;
                }
                var coming = Math.Min(room, ledger.Coming(site, good));
                var here = Take(good, room - coming);
                work += Up(coming + here, GoodKinds.Of(good).MostInLoad);
                if (coming + here == 0 && WildKinds.Goods.Contains(good) && foraging.Nearest(world, city, Reach.Goal(world, site), good, TaskBoard.FarFrom(world, SiteOrder.Since(world, site)), _ => false) is not null)
                {
                    work++;
                }
                if (coming + here == 0 && good == Good.Wood && FirstLogs.Wants(world, ledger, site) && firstLogs.Tree(world, site, _ => false) is not null)
                {
                    work++;
                }
            }
            calls.Add((site, People(world, site, work)));
        }
        return calls;
    }

    private static int People(World world, Entity site, int work) => Math.Min(Crews.Places(world, site), work);

    /// <summary>What lies free in the city, at the places from which it can come.</summary>
    internal static int Free(World world, Ledger ledger, int city, Good good, Func<Entity, bool> canGo) =>
        Ownership.All<Pile>(world, city).Sum(item => item.Component.Good == good && canGo(item.Entity) ? Math.Max(0, ledger.Available(item.Entity, good)) : 0)
        + Ownership.All<Stock>(world, city).Sum(item => item.Component.Held[good] > 0 && Storage.Offers(world, item.Entity, good) && canGo(item.Entity) ? Math.Max(0, ledger.Available(item.Entity, good)) : 0);

    private static int Up(int number, int share) => (number + share - 1) / Math.Max(1, share);
}
