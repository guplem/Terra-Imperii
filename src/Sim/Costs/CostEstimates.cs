using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Costs;

/// <summary>
/// Says how much work a building will cost, before anybody begins it. The pointer and the sites ask here, and a computer
/// player can too. It changes nothing in the world.
/// </summary>
/// <remarks>
/// The numbers come from 3,500 sites in 40 games, and 40 other games gave the same result. <c>bun run measure-rules --costs=20</c> compares them with the truth: do it
/// again after a change of the walks, of the carriers or of the builders.
/// </remarks>
public static class CostEstimates
{
    /// <summary>An average adult works this long in a day: the rest is sleep, food and the walks for them.</summary>
    public const int WorkDay = 3_550;

    /// <summary>To come for one load, to take it and to put it down.</summary>
    private const int Handling = 160;

    // In a road, the people go from cell to cell. So only the first one has the walk to begin with, and the builders walk only
    // to the next cell, in percent of the pure work.
    private const int Beginning = 100;
    private const int NextCell = 150;

    /// <summary>In tenths of a tick for the cost of a way: there with free hands, and back with a load.</summary>
    private const int WayAndBack = 17;

    /// <summary>When a good must still be made, carriers bring it from its tree or its rock, and not from the door of the camp.</summary>
    private const int BeyondMaker = 400;

    /// <summary>From so many units on, somebody often comes with the cart. It saves this part of the work, in percent.</summary>
    private const int CartLoad = 8;
    private const int CartSaves = 15;

    /// <summary>An average adult does 100 in a tick. The skill of the builders makes them a little faster.</summary>
    private const int BuildInTick = 115;

    // In tenths of a tick for the cost of the way from home. From very far away, the builders stay longer.
    private const int FromHome = 7;
    private const int MostComing = 1_000;

    /// <summary>The builders come again for each delivery, so they walk more when the goods are far. In percent of the work to carry.</summary>
    private const int ComingAgain = 22;

    // Sites that are open together take each other's goods and people, so each one costs a little more. In percent for each.
    private const int OtherSite = 3;
    private const int MostOthers = 7;

    /// <summary>In a tick, with the time until the tree falls and the walk to the next one.</summary>
    private const int CutInTick = 24;

    /// <summary>
    /// A good that nobody in the city makes yet comes from so far beyond the homes: 40 m of grass. So a place on a far hill
    /// costs more in a young village too. The measured games always had a camp, so this number is only a guess.
    /// </summary>
    private const int UnknownWay = 200;

    /// <summary>The work for a building that nobody began yet.</summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of the people.</param>
    /// <param name="plan">The building with its place.</param>
    /// <param name="cells">The other cells that must be free, such as the field of a farm.</param>
    /// <param name="copies">The number of equal sites beside each other, such as the cells of a road.</param>
    /// <param name="city">The city that builds it.</param>
    public static CostEstimate Of(World world, Ways ways, Building plan, IReadOnlyList<Cell>? cells = null, int copies = 1, int city = Ownership.FirstCity)
    {
        var ground = plan.Cells().Concat(cells ?? []).ToHashSet();
        var trees = world.All<Tree>().Where(item => ground.Contains(Cell.Of(world.Get<Position>(item.Entity)))).Select(item => item.Component);
        if (copies <= 1)
        {
            return new Search(world, ways, city, default).Of(plan.Entrance, plan.Kind.Cost, LandGifts.WorkToBuild(world, plan), trees);
        }

        // All cells together ask for their goods: a store with two stones is near for one cell only.
        var one = new Search(world, ways, city, default, plan.Kind.Cost).Of(plan.Entrance, plan.Kind.Cost.Times(copies), plan.Kind.Work, trees);
        var carry = Amounts.Empty;
        foreach (var good in GoodKinds.All)
        {
            carry = carry.With(good, one.Carry[good] - (Loads(good, plan.Kind.Cost[good]) * Beginning * (copies - 1)));
        }
        return one with { Carry = carry, Build = one.Build + (plan.Kind.Work * NextCell / 100 / BuildInTick * (copies - 1)) };
    }

    /// <summary>
    /// Somebody of the city can walk to this building. Else nobody can say its work, because it needs a bridge or a ford
    /// first. Builders make a bridge from the bank, so it can always begin.
    /// </summary>
    public static bool CanReach(World world, Ways ways, Building plan, int city = Ownership.FirstCity)
    {
        if (plan.Kind.Deck is not null)
        {
            return true;
        }
        var homes = Ownership.All<Household>(world, city);
        return homes.Count > 0
            ? homes.Any(item => ways.CanReach(world, Reach.Goal(world, item.Entity), plan.Entrance))
            : Ownership.All<Citizen>(world, city).Any(item => ways.CanReach(world, Cell.Of(world.Get<Position>(item.Entity)), plan.Entrance));
    }

    /// <summary>The least work for such a building, when all its goods lie beside it. A menu shows it before a place exists.</summary>
    public static CostEstimate Least(BuildingKind kind)
    {
        var carry = Amounts.Empty;
        foreach (var good in GoodKinds.All)
        {
            carry = carry.With(good, Loads(good, kind.Cost[good]) * Handling);
        }
        return new(carry, (kind.Work / BuildInTick) + (carry.Total * ComingAgain / 100), 0);
    }

    /// <summary>The work to take a building down.</summary>
    public static CostEstimate Down(World world, Ways ways, Building building, int city) =>
        new Search(world, ways, city, default).Of(building.Entrance, Amounts.Empty, (int)((long)building.Kind.Work * building.Kind.Down / 1000), []);

    /// <summary>The work that a site still needs.</summary>
    public static CostEstimate Left(World world, Ways ways, Entity site)
    {
        var building = world.Get<Building>(site);
        var done = world.TryGet<WorkDone>(site, out var work) ? work.Amount : 0;
        var trees = world.All<Felling>().Where(item => item.Component.Site == site.Id && world.Has<Tree>(item.Entity)).Select(item => world.Get<Tree>(item.Entity));
        return new Search(world, ways, Ownership.Of(world, site), site).Of(building.Entrance, building.Kind.Cost.Minus(world.Get<Stock>(site).Held), LandGifts.WorkToBuild(world, building) - done, trees);
    }

    private static int Loads(Good good, int units) => (units + GoodKinds.Of(good).MostInLoad - 1) / Math.Max(1, GoodKinds.Of(good).MostInLoad);

    /// <summary>One question about one city.</summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of the people.</param>
    /// <param name="city">The city that builds.</param>
    /// <param name="site">The site, or <c>default</c> for a plan.</param>
    /// <param name="each">The cost of each of many small sites, or null for one site. Nobody carries for two sites at once.</param>
    private sealed class Search(World world, Ways ways, int city, Entity site, Amounts? each = null)
    {
        private readonly Work.Ledger _ledger = new(world);
        private int? _homeWay;

        public CostEstimate Of(Cell entrance, Amounts goods, int work, IEnumerable<Tree> trees)
        {
            var others = Ownership.All<Site>(world, city).Count - (site == default ? 0 : 1);
            var percent = 100 + (Math.Clamp(others, 0, MostOthers) * OtherSite);
            var carry = Amounts.Empty;
            foreach (var good in GoodKinds.All)
            {
                if (goods[good] > 0)
                {
                    carry = carry.With(good, (Coming(entrance, good) + Carry(entrance, good, goods[good] - _ledger.Coming(site, good))) * percent / 100);
                }
            }
            var build = work <= 0 ? 0 : (((work / BuildInTick) + (Math.Min(MostComing, HomeWay(entrance)) * FromHome / 10)) * percent / 100) + (carry.Total * ComingAgain / 100);
            return new(carry, build, trees.Sum(Timber.Work) / CutInTick * percent / 100);
        }

        // What people already bring to this site. Their way gets shorter with each step, so the work to go never grows.
        private int Coming(Cell entrance, Good good)
        {
            var ticks = 0;
            foreach (var (person, errand) in site == default ? [] : Ownership.All<Work.Errand>(world, city))
            {
                if (errand.Kind != Work.ErrandKind.Haul || errand.To != site.Id || errand.Good != good)
                {
                    continue;
                }
                var isInHands = errand.From == 0 || world.Get<Hands>(person).Holds(good) > 0;
                var way = CostMap.Straight(entrance, isInHands ? Cell.Of(world.Get<Position>(person)) : Reach.Goal(world, new(errand.From)));
                ticks += isInHands ? way : Handling + (way * WayAndBack / 10);
            }
            return ticks;
        }

        // Carriers take the good from the nearest place, and then from the next one. What the city does not have must still
        // be made.
        private int Carry(Cell entrance, Good good, int units)
        {
            if (units <= 0)
            {
                return 0;
            }
            var (ticks, left, promised) = (0, units, Promised(good));
            foreach (var (_, goal, there) in Places(good).OrderBy(item => CostMap.Straight(entrance, item.Goal) - Work.TaskBoard.Late(world, item.Place)))
            {
                var kept = Math.Min(promised, there);
                promised -= kept;
                var taken = Math.Min(left, there - kept);
                if (taken <= 0 || ways.Distance(world, entrance, goal) is var way && way == FlowField.NoWay)
                {
                    continue;
                }
                ticks += Ticks(good, taken, way);
                left -= taken;
                if (left == 0)
                {
                    return ticks;
                }
            }
            return ticks + Ticks(good, left, (FromMaker(entrance, good) ?? (HomeWay(entrance) + UnknownWay)) + BeyondMaker);
        }

        private int Ticks(Good good, int units, int way)
        {
            var trip = Handling + (way * WayAndBack / 10);
            if (each != null)
            {
                return (int)((long)units * Loads(good, each[good]) * trip / each[good]);
            }
            var ticks = Loads(good, units) * trip;
            return units >= CartLoad && Ownership.All<Transport.Carrier>(world, city).Count > 0 ? ticks * (100 - CartSaves) / 100 : ticks;
        }

        // Everything that a carrier may take, without what somebody already comes for.
        private IEnumerable<(Entity Place, Cell Goal, int Units)> Places(Good good) =>
            Ownership.All<Stock>(world, city).Where(item => item.Component.Held[good] > 0 && Storage.Offers(world, item.Entity, good)).Select(item => item.Entity)
                .Concat(Ownership.All<Pile>(world, city).Where(item => item.Component.Good == good).Select(item => item.Entity))
                .Select(place => (place, Reach.Goal(world, place), _ledger.Available(place, good)))
                .Where(item => item.Item3 > 0);

        // Older sites take their goods first, and before the winter the homes take their logs too. What somebody already
        // brings to them is no longer in a store.
        private int Promised(Good good)
        {
            var units = Ownership.All<Site>(world, city).Sum(item => SiteOrder.IsBefore(world, item.Entity, site) ? Math.Max(0, _ledger.Room(item.Entity, good)) : 0);
            return units + (GoodKinds.Of(good).Home == HomeUse.Winter ? Pantry.WinterWishes(world, city, _ledger) : 0);
        }

        private int? FromMaker(Cell entrance, Good good)
        {
            int? best = null;
            foreach (var (place, building) in Ownership.All<Building>(world, city))
            {
                if (Makes(building, good) && Storage.IsReady(world, place)
                    && ways.Distance(world, entrance, building.Entrance) is var way && way != FlowField.NoWay && !(way >= best))
                {
                    best = way;
                }
            }
            return best;
        }

        // The logs come from the trees, so the row of a wood camp names no good.
        private static bool Makes(Building building, Good good) =>
            building.Kind.Recipe?.Out == good || building.Kind.Gathers == good || (good == Good.Wood && building.Role == Role.Wood);

        // The home in the middle stands for all of them. A search for each one would take too long at the pointer.
        private int HomeWay(Cell entrance)
        {
            if (_homeWay is { } known)
            {
                return known;
            }
            Cell[] homes = [.. Ownership.All<Household>(world, city).Select(item => Reach.Goal(world, item.Entity)).OrderBy(home => CostMap.Straight(entrance, home))];
            var way = homes.Length == 0 ? 0 : ways.Distance(world, entrance, homes[homes.Length / 2]);
            _homeWay = way == FlowField.NoWay ? MostComing : way;
            return _homeWay.Value;
        }
    }
}
