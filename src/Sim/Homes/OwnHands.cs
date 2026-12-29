using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Hunting;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>This home found no tree on a long way, so until this tick its keeper looks only near.</summary>
public sealed record NoTree(long Until);

/// <summary>
/// What a family can take from the land for its own home. The forest and the bushes are only one more place beside the
/// stores: the keeper takes the way that needs less time, and a price counts as time too (<see cref="Thrift"/>).
/// </summary>
internal sealed class OwnHands(World world, Ways ways, Ledger ledger, TreeMap trees, KnownBorders borders, Foraging foraging, HuntPlan hunting, Terms terms)
{
    /// <summary>A family goes this far from its home, in the cost of a way.</summary>
    private const int Farthest = Woods.Farthest;

    /// <summary>The same for wood when no store has any. A cold home is worse than a long way.</summary>
    private const int LastWay = 2 * Farthest;

    /// <summary>The trees do not come nearer in a few minutes, and to look at all of them takes long.</summary>
    private const int Remembers = Calendar.TicksPerDay / 8;

    /// <summary>So many woods are looked at when the nearest trees stand behind a river, and a tree of the same wood is so near.</summary>
    private const int MostWoods = 8;
    private const int SameWood = 80;

    // To cut is hard, and a walk to the store brings other goods too. So the land must need only two thirds of the time.
    private const int LandCounts = 3;
    private const int StoreCounts = 2;

    /// <summary>The warmth that somebody outside keeps for the way home.</summary>
    private const int LastWarmth = 200;

    /// <summary>The warmth that a winter day takes at most in one <see cref="NeedSystem.Interval"/>.</summary>
    private const int ColdOfDay = 10;

    /// <summary>The time that a hunt for one small animal takes, beside the ways. Most stones miss.</summary>
    private const int Hunt = 600;

    /// <summary>The way to a thing, in ticks, until the first load is at home and until all of it is there. The value is in logs or in food.</summary>
    private readonly struct Trip(long first, long all, long value)
    {
        public long First => first;

        public long All => all;

        public long Value => value;
    }

    /// <summary>The rest of the own tree: home while the home lacks wood, and then to the next pick-up point.</summary>
    /// <param name="person">The keeper.</param>
    /// <param name="home">The home.</param>
    /// <param name="missing">The logs that the home still takes.</param>
    public Errand? Rest(Entity person, Entity home, int missing)
    {
        foreach (var (pile, own) in world.All<OwnLogs>())
        {
            var at = Cell.Of(world.Get<Position>(pile));
            if (own.Home != home.Id || !OwnLogs.IsKept(world, pile) || !ways.CanReach(world, Cell.Of(world.Get<Position>(person)), at))
            {
                continue;
            }
            var most = Math.Min(Lift(person, Good.Wood), ledger.Left(pile, Good.Wood));
            if (most > 0 && missing > 0)
            {
                return new(ErrandKind.Haul, home.Id, pile.Id, Good.Wood, Math.Min(most, missing)) { ForHome = home.Id, Why = own.Why };
            }
            if (most > 0 && PickUp(Ownership.Of(world, person), at) is { } into)
            {
                // From here on it is work for the city, so the city pays this way.
                return new(ErrandKind.Haul, into.Id, pile.Id, Good.Wood, Math.Min(most, ledger.Room(into, Good.Wood)));
            }
        }
        return null;
    }

    /// <summary>The work for the own home that is better than the walk to this store, or null.</summary>
    /// <param name="person">The keeper.</param>
    /// <param name="home">The home.</param>
    /// <param name="need">Wood, or the food that runs out.</param>
    /// <param name="missing">The units of it that the home lacks.</param>
    /// <param name="store">The best place that has it, or null.</param>
    public Errand? Instead(Entity person, Entity home, Good need, int missing, Entity? store)
    {
        var isWood = need == Good.Wood;
        // An empty shelf in autumn is no hurry: the fire burns only in winter.
        var isUrgent = Pantry.Hurry(world, home, need) >= Pantry.Hungry && (!isWood || Clock.IsWinter(world.Now));
        var price = store != null && terms.HasPrice(home, need) ? CoinRules.Price(need, CoinRules.BudgetOf(world, Ownership.Of(world, person))) : 0;

        // Somebody who is cold or hungry soon does not wait for the own work. The city gives what the purse cannot pay.
        var isPoor = !isUrgent && price > 0 && terms.IsGiven(home, need);
        var (walk, units) = store is { } from ? Walk(person, home, from, need, missing) : default;
        var worth = isUrgent ? 0 : Thrift.Ticks(world, person, (long)price * units);

        // The search for a tree costs more than this look: with a store beside the home, not even the nearest tree is better.
        var best = isWood ? new Trip(Cut(person), Cut(person), Timber.MostLogs) : Handful;
        if (!IsInTime(person, best.First, store == null) || (store != null && !isPoor && !IsEasier(best, walk, worth, isUrgent)))
        {
            return null;
        }
        if ((isWood ? Tree(person, home, missing, store == null && !(world.TryGet<NoTree>(home, out var none) && world.Now < none.Until) ? LastWay : Farthest) : Bush(person, home) ?? (isPoor || store == null ? Animal(person, home) : null)) is not var (errand, trip)
            || !IsInTime(person, trip.First, store == null))
        {
            return null;
        }
        var why = store == null ? OwnReason.NothingInStores
            : isPoor ? OwnReason.EmptyPurse
            : IsEasier(trip, walk, 0, isUrgent) ? OwnReason.StoreIsFar
            : IsEasier(trip, walk, worth, isUrgent) ? OwnReason.SavesCoins
            : OwnReason.None;
        return why == OwnReason.None ? null : errand with { ForHome = home.Id, Why = why };
    }

    /// <summary>Two bowls from a bush at the door.</summary>
    private static Trip Handful { get; } = new(100, 100, 2 * Needs.FoodIn(Good.Berries));

    // In a hurry, only the first load counts. Else the time for each unit does.
    private static bool IsEasier(Trip land, Trip store, long price, bool isUrgent) => isUrgent
        ? land.First * LandCounts < store.First * StoreCounts
        : land.All * LandCounts * store.Value < (store.All + price) * StoreCounts * land.Value;

    private (Trip Trip, int Units) Walk(Entity person, Entity home, Entity store, Good need, int missing)
    {
        var at = Reach.Goal(world, store);
        var ticks = Ticks(person, (long)ways.Distance(world, Here(person), at) + ways.Distance(world, at, Reach.Goal(world, home)));

        // A near store with one log is still near, so what it has left does not count.
        var units = Math.Max(1, Math.Min(Lift(person, need), missing));
        return (new(ticks, ticks, (long)units * (need == Good.Wood ? 1 : Needs.FoodIn(need))), units);
    }

    // The nearest free tree of the own land. The trees in the yards stay, because none grows there again.
    private (Errand, Trip)? Tree(Entity person, Entity home, int missing, int farthest)
    {
        var (here, door, city) = (Here(person), Reach.Goal(world, home), Ownership.Of(world, person));
        var isFree = Woods.FreeFor(world, city, door, borders);
        var (first, second) = ((Tree: default(Entity), At: door, Apart: int.MaxValue), (Tree: default(Entity), At: door, Apart: int.MaxValue));
        foreach (var (tree, cell) in trees.Read(world))
        {
            var apart = CostMap.Straight(cell, door);
            if (apart > farthest || apart >= second.Apart || ledger.Claims(tree.Id) > 0 || world.Has<Felling>(tree) || !isFree(cell)
                || IsInAYard(city, cell) || !ways.CanReach(world, here, cell))
            {
                continue;
            }
            (first, second) = apart < first.Apart ? ((tree, cell, apart), first) : (first, (tree, cell, apart));
        }
        var (best, way) = (first, first.Tree == default ? int.MaxValue : ways.Distance(world, first.At, door));
        if (second.Tree != default && second.Apart < way && ways.Distance(world, second.At, door) is var other && other < way)
        {
            (best, way) = (second, other);
        }
        if (first.Tree != default && way > farthest && farthest > Farthest && OnThisSide(here, door, city, isFree, farthest) is { } better)
        {
            (best, way) = better;
        }
        if (way > farthest)
        {
            if (farthest > Farthest)
            {
                world.Set(home, new NoTree(world.Now + Remembers));
            }
            return null;
        }
        var lift = Lift(person, Good.Wood);
        var logs = Math.Min(missing, Timber.Logs(world.Get<Tree>(best.Tree)));
        var walks = (logs + lift - 1) / lift;
        var cut = Ticks(person, CostMap.Straight(here, best.At)) + Cut(person) + Falling.Ticks;
        var errand = FirstLoad.Cut(best.Tree.Id) with { Amount = Math.Min(lift, logs) };
        return (errand, new(cut + Ticks(person, way), cut + Ticks(person, (long)way * ((2 * walks) - 1)), logs));
    }

    // The nearest trees can stand behind a river. Then this looks at one tree of each wood, the nearest wood first.
    private ((Entity Tree, Cell At, int Apart) Best, int Way)? OnThisSide(Cell here, Cell door, int city, Func<Cell, bool> isFree, int farthest)
    {
        List<Cell> seen = [];
        foreach (var (tree, cell, apart) in trees.Read(world).Select(item => (item.Item1, item.Item2, Apart: CostMap.Straight(item.Item2, door)))
            .Where(item => item.Apart <= farthest).OrderBy(item => item.Apart).ThenBy(item => item.Item1.Id))
        {
            if (seen.Count >= MostWoods)
            {
                return null;
            }
            if (seen.Exists(other => CostMap.Straight(other, cell) < SameWood) || ledger.Claims(tree.Id) > 0 || world.Has<Felling>(tree)
                || !isFree(cell) || IsInAYard(city, cell) || !ways.CanReach(world, here, cell))
            {
                continue;
            }
            if (ways.Distance(world, cell, door) is var way && way <= farthest)
            {
                return ((tree, cell, apart), way);
            }
            seen.Add(cell);
        }
        return null;
    }

    // The nearest food that grows near the home, and as much of it as the home takes.
    private (Errand, Trip)? Bush(Entity person, Entity home)
    {
        var door = Reach.Goal(world, home);
        if (foraging.Food(world, Ownership.Of(world, person), door, good => Room(home, good) > 0, id => ledger.Claims(id) > 0) is not { } bush || !ways.CanReach(world, Here(person), bush.At))
        {
            return null;
        }
        var wild = world.Get<Wild>(bush.Source);
        var good = wild.Kind.Good;
        var units = Math.Min(Lift(person, good), Room(home, good));
        var work = (long)units * wild.Kind.Ticks * 100 / ActionRules.Work(world, person, Act.Work(Deed.Gather, bush.Source));
        var ticks = work + Ticks(person, (long)bush.Way + CostMap.Straight(Here(person), bush.At));
        return (new(ErrandKind.Gather, bush.Source.Id, 0, good, units), new(ticks, ticks, (long)units * Needs.FoodIn(good)));
    }

    // With stones from the ground, anybody can hunt a small animal.
    private (Errand, Trip)? Animal(Entity person, Entity home)
    {
        var door = Reach.Goal(world, home);
        if (Room(home, Good.Meat) <= 0 || hunting.ForHome(world, Ownership.Of(world, person), door, Farthest, id => ledger.Claims(id) > 0) is not { } herd)
        {
            return null;
        }
        var at = Cell.Of(world.Get<Position>(herd));
        var units = Math.Min(Lift(person, Good.Meat), Room(home, Good.Meat));
        var ticks = Hunt + Ticks(person, (long)CostMap.Straight(at, door) + CostMap.Straight(Here(person), at));
        return ways.CanReach(world, Here(person), at) ? (new(ErrandKind.Hunt, herd.Id, 0, Good.Meat, units), new(ticks, ticks, (long)units * Needs.FoodIn(Good.Meat))) : null;
    }

    // The first load is at home before the night. In winter, nobody stays outside until the last warmth is gone, except when the
    // city has no wood at all: a cold home is worse than the day outside.
    private bool IsInTime(Entity person, long ticks, bool isLast) =>
        Clock.TimeOfDay(world.Now) + ticks < NeedPlan.Bedtime(world, person)
        && (isLast || !Clock.IsWinter(world.Now) || !world.TryGet<Needs>(person, out var needs) || needs.Warmth - (ticks * ColdOfDay / NeedSystem.Interval) > LastWarmth);

    // The nearest camp or store with room. There the logs wait for the carriers.
    private Entity? PickUp(int city, Cell from)
    {
        var near = new Closest(world, ways, from);
        foreach (var (place, building) in Ownership.All<Building>(world, city))
        {
            if ((building.Kind.Gathers == Good.Wood || Storage.IsStore(world, place)) && Storage.IsReady(world, place) && ledger.Room(place, Good.Wood) > 0)
            {
                near.See(place, building.Entrance);
            }
        }
        return near.Best()?.Place;
    }

    private bool IsInAYard(int city, Cell cell)
    {
        foreach (var (_, building) in Ownership.All<Building>(world, city))
        {
            if (Fells.IsNear(building, cell))
            {
                return true;
            }
        }
        return false;
    }

    private int Room(Entity home, Good good) => ledger.Room(home, good);

    private Cell Here(Entity person) => Cell.Of(world.Get<Position>(person));

    private int Lift(Entity person, Good good) => Hands.Empty.Room(good, Body.MostWeight(world.Get<Citizen>(person), world.Now));

    private long Cut(Entity person) => Timber.NormalWork / ActionRules.Work(world, person, Act.Work(Deed.Chop, default));

    private long Ticks(Entity person, long cost) => cost * Land.CellSize / CostMap.Flat / Body.Pace(world.Get<Citizen>(person), Hands.Empty, world.Now);
}
