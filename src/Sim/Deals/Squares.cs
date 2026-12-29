using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Deals;

/// <summary>How much of each good a square calls for and keeps. <see cref="Squares.Count"/> writes it again and again from the deals.</summary>
public sealed record Gathered(Amounts Calls);

/// <summary>The goods of one deal that lie in the squares of a city, or come there. Only this neighbor may take them.</summary>
/// <param name="Deal">The number of the deal.</param>
/// <param name="Promise">The number of its <see cref="Promise"/>, or 0 for an order that has no answer yet.</param>
/// <param name="Neighbor">The city that gets them.</param>
/// <param name="Good">The good.</param>
/// <param name="Need">What the deal still needs here. A load on the way to the neighbor is not in it.</param>
/// <param name="Held">What lies here.</param>
/// <param name="IsCalled">The workers bring the rest now. Else the order waits for its turn.</param>
public sealed record Bundle(int Deal, int Promise, int Neighbor, Good Good, int Need, int Held, bool IsCalled);

/// <summary>
/// A square is a place of work where a city deals with its neighbors. All squares of a city share one list of orders and one
/// pile for each deal, so it does not matter to which one a neighbor comes.
/// </summary>
public static class Squares
{
    /// <summary>More orders with no answer would not be clear in the panel.</summary>
    public const int MostOrders = 10;

    /// <summary>The squares of the city that are open.</summary>
    public static IEnumerable<Entity> Of(World world, int city) => Ownership.All<Building>(world, city)
        .Where(item => item.Component.Role == Role.Square && Storage.IsReady(world, item.Entity)).Select(item => item.Entity);

    public static bool Has(World world, int city) => Of(world, city).Any();

    /// <summary>The orders of the city, the oldest one first: those that wait, those on the way, and those with an answer that nobody closed yet.</summary>
    public static IReadOnlyList<(Entity Entity, Deal Deal)> Orders(World world, int city) =>
        [.. world.All<Deal>().Where(item => item.Component.From == city && !item.Component.IsClosed)];

    /// <summary>The orders that wait for an answer. Only these count for <see cref="MostOrders"/>.</summary>
    public static int Open(World world, int city) => Orders(world, city).Count(item => item.Deal.State is DealState.Waiting or DealState.Offered);

    /// <summary>Somebody has something to do at this square now, or is on the way for it.</summary>
    public static bool IsNeeded(World world, Entity square) => SquareWork.Wanted(world, square) > 0;

    /// <summary>What lies in all open squares of the city.</summary>
    public static int Held(World world, int city, Good good) => Of(world, city).Sum(square => Storage.Held(world, square, good));

    /// <summary>What lies in this place for a neighbor. Nobody else may take it or count it.</summary>
    public static int Kept(World world, Entity place, Good good) =>
        world.TryGet<Gathered>(place, out var gathered) && Storage.IsReady(world, place) ? Math.Min(gathered.Calls[good], world.Get<Stock>(place).Held[good]) : 0;

    /// <summary>The next order for each neighbor. Another messenger to the same neighbor must be home first.</summary>
    public static IEnumerable<(Entity Entity, Deal Deal)> Next(World world, int city)
    {
        SortedSet<int> busy = [.. world.All<Deal>().Where(item => item.Component.From == city && item.Component.State == DealState.Offered).Select(item => item.Component.To)
            .Concat(Ownership.All<Journey>(world, city).Where(item => item.Component.Choices.Count > 0).Select(item => item.Component.Host))];
        foreach (var (entity, deal) in world.All<Deal>())
        {
            if (deal.From == city && deal.State == DealState.Waiting && busy.Add(deal.To))
            {
                yield return (entity, deal);
            }
        }
    }

    /// <summary>What a load of this promise already is on the way to the other city.</summary>
    internal static int Away(World world, Entity promise) => world.All<Journey>()
        .Where(item => item.Component.Subject == promise.Id && item.Component.Purpose is Purpose.Fetch or Purpose.BringGift && item.Component.Stage != Stage.Load)
        .Sum(item => world.Get<Citizens.Hands>(item.Entity).Holds(world.Get<Promise>(promise).Part.Load.Good));

    /// <summary>
    /// The goods of each deal, first what the city promised and then the orders. An agreed deal and an offer on the way always
    /// call for their goods. Of the orders, only the next one of each free messenger does. So ten orders never hold ten piles.
    /// </summary>
    public static IReadOnlyList<Bundle> Bundles(World world, int city)
    {
        Entity[] squares = [.. Of(world, city)];
        if (squares.Length == 0 || world.All<Deal>().Count == 0)
        {
            return [];
        }
        List<Bundle> all = [];
        var free = new Dictionary<Good, int>();
        int Free(Good good) => free.TryGetValue(good, out var known) ? known : free[good] = squares.Sum(square => Storage.Held(world, square, good));
        void Add(int deal, int promise, int neighbor, Good good, int need, bool isCalled)
        {
            var held = Math.Min(need, Free(good));
            free[good] -= held;
            if (need > 0)
            {
                all.Add(new(deal, promise, neighbor, good, need, held, isCalled));
            }
        }

        foreach (var (entity, promise) in world.All<Promise>())
        {
            if (promise.Giver == city && promise.Part.Kind == DealKind.Goods)
            {
                Add(promise.Deal, entity.Id, promise.Taker, promise.Part.Load.Good, Math.Max(0, promise.Missing - Away(world, entity)), true);
            }
        }
        foreach (var (entity, deal) in world.All<Deal>())
        {
            if (deal.From == city && deal.State == DealState.Offered)
            {
                foreach (var part in GoodsOf(deal))
                {
                    Add(entity.Id, 0, deal.To, part.Load.Good, part.Whole.Amount, true);
                }
            }
        }
        var messengers = Messengers(world, squares);
        foreach (var (entity, deal) in Next(world, city))
        {
            var parts = GoodsOf(deal).ToArray();
            // Nobody keeps food from hungry people for an offer.
            if (LacksFood(world, city, deal, Free))
            {
                continue;
            }
            // An order that lacks something takes what is there, and does not stop the ones after it.
            var isWhole = parts.All(part => Math.Min(part.Whole.Amount, Free(part.Load.Good)) + JourneySteps.InStores(world, city, part.Load.Good) >= part.Whole.Amount);
            foreach (var part in parts)
            {
                Add(entity.Id, 0, deal.To, part.Load.Good, part.Whole.Amount, messengers > 0);
            }
            messengers -= isWhole ? 1 : 0;
        }
        return all;
    }

    internal static bool HasFood(Deal deal) => GoodsOf(deal).Any(part => Market.IsFood(part.Load.Good));

    /// <summary>The own people need the food of this order.</summary>
    public static bool LacksFood(World world, int city, Deal order) => LacksFood(world, city, order, good => Held(world, city, good));

    // What lies in the square is not in the food of the city any more, so the answer stays the same when the food goes back.
    private static bool LacksFood(World world, int city, Deal order, Func<Good, int> here) =>
        GoodsOf(order).Where(part => Market.IsFood(part.Load.Good)).ToArray() is { Length: > 0 } food
        && Supply.IsHungryWithout(world, city, food.Sum(part => Math.Max(0, part.Whole.Amount - KeptOf(world, city, part, here)) * Needs.FoodIn(part.Load.Good)));

    private static int KeptOf(World world, int city, DealPart part, Func<Good, int> here) =>
        Math.Min(here(part.Load.Good), Of(world, city).Sum(square => Kept(world, square, part.Load.Good)));

    /// <summary>All goods of this order lie here.</summary>
    internal static bool IsWhole(IReadOnlyList<Bundle> bundles, Entity deal, Deal known) =>
        !GoodsOf(known).Any() || (bundles.Any(bundle => bundle.Deal == deal.Id) && bundles.Where(bundle => bundle.Deal == deal.Id).All(bundle => bundle.Held >= bundle.Need));

    /// <summary>Who hears this offer must fetch its goods, and has no square with people for it.</summary>
    public static bool IsMissing(World world, int city, Deal offer) => GoodsOf(offer).Any() && !Has(world, city);

    internal static IEnumerable<DealPart> GoodsOf(Deal deal) => deal.Gives.Items.Where(part => part.Kind == DealKind.Goods);

    /// <summary>Tells each square of the city what it keeps and what is missing. The goods stay where they lie, and one square calls for the rest.</summary>
    internal static void Count(World world, int city, IReadOnlyList<Bundle> bundles)
    {
        Entity[] squares = [.. Of(world, city)];
        if (squares.Length == 0)
        {
            return;
        }
        // The one with somebody at work.
        var main = squares.OrderByDescending(square => HireSystem.Workers(world, square).Count(person => !world.Has<Journey>(person))).First();
        var calls = squares.ToDictionary(square => square, _ => new List<(Good, int)>());
        foreach (var some in bundles.GroupBy(bundle => bundle.Good))
        {
            var kept = some.Sum(bundle => bundle.Held);
            foreach (var square in squares)
            {
                var here = Math.Min(kept, Storage.Held(world, square, some.Key));
                kept -= here;
                calls[square].Add((some.Key, here + (square == main ? some.Where(bundle => bundle.IsCalled).Sum(bundle => bundle.Need - bundle.Held) : 0)));
            }
        }
        foreach (var square in squares)
        {
            var next = new Gathered(Amounts.Of([.. calls[square]]));
            if (next.Calls.Total == 0)
            {
                world.Remove<Gathered>(square);
            }
            else if (!world.TryGet<Gathered>(square, out var before) || before != next)
            {
                world.Set(square, next);
            }
        }
    }

    // With nobody there yet, the goods wait for the first one who comes.
    private static int Messengers(World world, Entity[] squares)
    {
        Entity[] workers = [.. squares.SelectMany(square => HireSystem.Workers(world, square))];
        return workers.Length == 0 ? 1 : workers.Count(person => !world.Has<Journey>(person));
    }
}
