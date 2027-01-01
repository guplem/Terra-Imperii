using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Forests;

/// <summary>
/// A tree by order must serve for something, so the same person carries the first load of it: home when it lacks wood, else
/// to the site where the person works, or to the nearest store. The screen asks the same rule before the click.
/// When the people of a site cut a tree with no order, the load is for the site: see <see cref="FirstLogs"/>.
/// </summary>
/// <param name="world">The world.</param>
/// <param name="ways">The ways.</param>
/// <param name="ordered">The people of an order that is not given yet. It ends their errands of now.</param>
public sealed class FirstLoad(World world, Ways ways, IReadOnlyCollection<int>? ordered = null)
{
    private readonly Ledger _ledger = new(world, ordered);

    /// <summary>The errand that cuts a tree and then brings the first load. The good of the errand says so.</summary>
    public static Errand Cut(int tree) => new(ErrandKind.Chop, tree, 0, Good.Wood);

    /// <summary>The person promised to bring the first load of a tree.</summary>
    public static bool IsPromised(Errand errand) => errand is { Kind: ErrandKind.Chop, Good: Good.Wood };

    /// <summary>
    /// The way of the first load, or null when no place has room. Each answer keeps its room, so a group fills no
    /// place two times.
    /// </summary>
    /// <param name="person">Who carries.</param>
    /// <param name="from">The pile, or the tree that will give it.</param>
    /// <param name="at">The cell where the logs lie.</param>
    /// <param name="logs">The logs there.</param>
    /// <param name="isForSite">The people of a site cut the tree for it, with no order of the player.</param>
    public Errand? Of(Entity person, Entity from, Cell at, int logs, bool isForSite = false)
    {
        // The rule for an errand puts the old load down first.
        var lift = Hands.Empty.Room(Good.Wood, Body.MostWeight(world.Get<Citizen>(person), world.Now));
        if (Math.Min(lift, logs) <= 0 || ((isForSite ? OwnSite(person, at) : null) ?? Place(person, at)) is not { } into)
        {
            return null;
        }
        var errand = new Errand(ErrandKind.Haul, into.Id, from.Id, Good.Wood, Math.Min(Math.Min(lift, logs), _ledger.Room(into, Good.Wood)));
        _ledger.Add(errand, Hands.Empty);
        return errand;
    }

    /// <summary>Some place still has room for logs from there, after the loads of this rule.</summary>
    public bool HasPlace(Entity person, Cell at) => Place(person, at) is not null;

    /// <summary>The logs lie on the ground now. Who promised it takes them before anybody else can.</summary>
    internal static void Give(World world, Ways ways, Entity tree, Entity pile)
    {
        FirstLoad? rule = null;
        Chains.Fell(world, tree, pile);

        // The order of the player comes first. The family takes what is left.
        foreach (var (person, errand) in world.All<Errand>().OrderBy(item => item.Component.ForHome != 0).ToArray())
        {
            if (errand.To != tree.Id || !IsPromised(errand))
            {
                continue;
            }
            if (errand.ForHome != 0)
            {
                GiveOwn(world, ways, person, errand, pile);
                continue;
            }
            var isOrder = Sent.Is(world, person);
            if (isOrder && Chains.TakeLogs(world, ways, person, pile))
            {
                continue;
            }
            rule ??= new(world, ways);
            if (rule.Of(person, pile, Cell.Of(world.Get<Position>(pile)), rule._ledger.Available(pile, Good.Wood), !isOrder) is { } load)
            {
                // It is still the order of the player, and the panel of the person says so.
                world.Set(person, load);
                if (isOrder)
                {
                    Sent.Follow(world, person, load);
                }
            }
            else
            {
                if (isOrder)
                {
                    Chains.Done(world, person);
                }
                world.Remove<Errand>(person);
            }
        }
    }

    // The first load of an own tree goes to the own home. The rest waits for the family, when no other logs lie in the pile.
    private static void GiveOwn(World world, Ways ways, Entity person, Errand cut, Entity pile)
    {
        var home = new Entity(cut.ForHome);
        var left = new Ledger(world).Left(pile, Good.Wood);
        var units = Math.Min(cut.Amount, Math.Min(left, Storage.Room(world, home, Good.Wood)));
        if (units <= 0 || !world.Has<Homes.Household>(home) || !ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, home)))
        {
            world.Remove<Errand>(person);
            return;
        }
        world.Set(person, new Errand(ErrandKind.Haul, home.Id, pile.Id, Good.Wood, units) { ForHome = home.Id, Why = cut.Why });
        if (world.Get<Pile>(pile) is { } logs && logs.Since == world.Now && left > units)
        {
            world.Set(pile, new OwnLogs(home.Id, cut.Why, world.Now));
        }
    }

    private Entity? Place(Entity person, Cell at)
    {
        if (Pantry.OwnHome(world, person, Good.Wood) is { } home && !new Money.Terms(world).Buys(home, Good.Wood) && HasRoom(home) && ways.CanReach(world, at, Reach.Goal(world, home)))
        {
            return home;
        }
        if (OwnSite(person, at) is { } site)
        {
            return site;
        }
        return Ownership.All<Stock>(world, Ownership.Of(world, person)).Select(item => item.Entity)
            .Where(place => Storage.IsStore(world, place) && HasRoom(place) && ways.CanReach(world, at, Reach.Goal(world, place)))
            .OrderBy(place => Apart(Reach.Goal(world, place), at)).ThenBy(place => place.Id)
            .Select(place => (Entity?)place).FirstOrDefault();
    }

    private Entity? OwnSite(Entity person, Cell at) =>
        Crews.SiteOf(world, person) is { } site && HasRoom(site) && ways.CanReach(world, at, Reach.Goal(world, site)) ? site : null;

    private bool HasRoom(Entity place) => _ledger.Room(place, Good.Wood) > 0;

    private static long Apart(Cell a, Cell b)
    {
        long dc = a.C - b.C;
        long dr = a.R - b.R;
        return (dc * dc) + (dr * dr);
    }
}
