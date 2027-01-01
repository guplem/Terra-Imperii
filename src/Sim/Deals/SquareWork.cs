using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Deals;

/// <summary>
/// What the people of a square do: they go with an order when its goods are together, they fetch what a neighbor owes the city,
/// and they bring a present. All cities have the same rules.
/// </summary>
internal static class SquareWork
{
    internal const int Interval = 20;

    /// <summary>So near to the last day, a walk for goods comes before the next order.</summary>
    private const int Soon = 2 * Calendar.TicksPerDay;

    /// <summary>A computer city forgets an order that waits so long. What it needed can be another thing now.</summary>
    private const int OrderLasts = 2 * Calendar.TicksPerDay;

    /// <summary>One walk that somebody can begin now: with an order, or for a promise.</summary>
    private readonly record struct Trip(Entity Order, Entity Promise, bool IsFetch);

    public static void Tick(World world)
    {
        foreach (var city in Ownership.Cities(world))
        {
            Entity[] squares = [.. Squares.Of(world, city)];
            Forget(world, city);
            if (squares.Length == 0)
            {
                continue;
            }
            var bundles = Squares.Bundles(world, city);
            Squares.Count(world, city, bundles);
            if (bundles.Count == 0 && world.All<Deal>().Count == 0)
            {
                continue;
            }
            // A hungry city has only hungry messengers.
            var least = Supply.IsHungry(world, city) ? 250 : 400;
            foreach (var person in squares.SelectMany(square => HireSystem.Workers(world, square)).Where(person => IsReady(world, person, least)).ToArray())
            {
                if (Trips(world, city, bundles).Cast<Trip?>().FirstOrDefault() is not { } trip)
                {
                    break;
                }
                Begin(world, city, person, trip);
                bundles = Squares.Bundles(world, city);
            }
        }
    }

    /// <summary>The people who have something to do at this square now, also those on the way. With none, nobody comes there alone.</summary>
    internal static int Wanted(World world, Entity square)
    {
        var city = Ownership.Of(world, square);
        if (world.All<Deal>().Count == 0)
        {
            return 0;
        }
        var bundles = Squares.Bundles(world, city);
        var toBring = bundles.Where(bundle => bundle.IsCalled && bundle.Held < bundle.Need && JourneySteps.InStores(world, city, bundle.Good) > 0).Select(bundle => bundle.Deal).Distinct().Count();
        var outside = Ownership.All<Journey>(world, city).Count(item => IsAtSquare(world, item.Entity));
        var all = toBring + outside + Trips(world, city, bundles).Count();
        foreach (var other in Squares.Of(world, city))
        {
            if (other == square)
            {
                break;
            }
            all -= BuildingKinds.Shared(world.Get<Building>(other).Type).Jobs;
        }
        return Math.Max(0, all);
    }

    /// <summary>The square where this person works, or null.</summary>
    internal static Entity? PlaceOf(World world, Entity person) =>
        world.TryGet<Job>(person, out var job) && world.TryGet<Building>(new(job.Workplace), out var place) && place.Role == Role.Square ? new(job.Workplace) : null;

    private static bool IsAtSquare(World world, Entity person) => PlaceOf(world, person) is not null;

    /// <summary>An order can leave as soon as somebody has time: its goods are here, and nobody else is on the way to this neighbor.</summary>
    internal static bool CanLeave(World world, Entity entity, Deal deal, IReadOnlyList<Bundle> bundles) =>
        Squares.IsWhole(bundles, entity, deal) && !Squares.LacksFood(world, deal.From, deal);

    // All walks that somebody can begin now, the most important one first. In the evening and in winter there is none.
    private static IEnumerable<Trip> Trips(World world, int city, IReadOnlyList<Bundle> bundles)
    {
        if (Clock.IsWinter(world.Now))
        {
            return [];
        }
        var goods = world.All<Promise>().Where(item => item.Component.Part.Kind == DealKind.Goods).SelectMany(item => Loads(world, city, item.Entity, item.Component, bundles))
            .OrderBy(trip => Rank(world.Get<Promise>(trip.Promise).Part.Load.Good)).ToArray();
        var orders = Squares.Next(world, city).Where(item => CanLeave(world, item.Entity, item.Deal, bundles) && DayTrip.When(world, city, item.Deal.To, item.Deal.IsPresentOf(city) ? Purpose.BringGift : Purpose.Propose, item.Deal.IsAnswer) == Departure.Now).Select(item => new Trip(item.Entity, default, false));
        return goods.Where(IsUrgent).Concat(orders).Concat(goods.Where(trip => !IsUrgent(trip)));

        bool IsUrgent(Trip trip) => world.Get<Promise>(trip.Promise).Due - world.Now < Soon;
    }

    // One walk for each load that nobody carries or goes for yet.
    private static IEnumerable<Trip> Loads(World world, int city, Entity entity, Promise promise, IReadOnlyList<Bundle> bundles)
    {
        var isPresent = Promises.IsBrought(world, promise);
        if ((isPresent ? promise.Giver : promise.Taker) != city
            || DayTrip.When(world, city, isPresent ? promise.Taker : promise.Giver, isPresent ? Purpose.BringGift : Purpose.Fetch) != Departure.Now)
        {
            return [];
        }
        var load = promise.Part.Load.Amount;
        var walks = world.All<Journey>().Where(item => item.Component.Subject == entity.Id && item.Component.Stage != Stage.Return).Select(item => item.Component)
            .Sum(journey => isPresent ? journey.Gives.Amount : journey.Gets.Amount)
            + world.All<Journey>().Where(item => item.Component.Subject == entity.Id && item.Component.Stage == Stage.Return).Sum(item => world.Get<Hands>(item.Entity).Holds(promise.Part.Load.Good));
        var missing = promise.Missing - walks;
        // Our own goods lie here or not. What the neighbor has together, only somebody who goes there sees.
        var ready = isPresent ? bundles.Where(bundle => bundle.Promise == entity.Id).Sum(bundle => bundle.Held)
            - world.All<Journey>().Where(item => item.Component.Subject == entity.Id && item.Component.Stage == Stage.Load).Sum(item => item.Component.Gives.Amount) : missing;
        var loads = isPresent ? (Math.Min(missing, ready) + (ready >= missing ? load - 1 : 0)) / load : (missing + load - 1) / load;
        return Enumerable.Repeat(new Trip(default, entity, !isPresent), Math.Max(0, loads));
    }

    // Food and firewood go first, because hungry and cold people cannot wait for the rest of the deal.
    private static int Rank(Good good) => Market.IsFood(good) ? 0 : good == Good.Wood ? 1 : 2;

    private static void Begin(World world, int city, Entity person, Trip trip)
    {
        if (trip.Promise != default)
        {
            var promise = world.Get<Promise>(trip.Promise);
            // First the rest of a load that a weak person did not carry.
            var isFirst = !world.All<Journey>().Any(item => item.Component.Subject == trip.Promise.Id);
            var load = promise.Part.Load with { Amount = Math.Min(promise.Missing, promise.Extra > 0 && isFirst ? promise.Part.Load.Amount - promise.Extra : promise.Part.Load.Amount) };
            Send(world, person, trip.IsFetch
                ? new(promise.Giver, Purpose.Fetch, trip.Promise.Id, Stage.Go, world.Now, Load.None, load)
                : new(promise.Taker, Purpose.BringGift, trip.Promise.Id, Stage.Load, world.Now, load, Load.None));
            return;
        }
        var deal = world.Get<Deal>(trip.Order);
        if (DealTalks.Check(world, city, deal.To, deal.Gives, trip.Order) != Refusal.None)
        {
            DealTalks.TakeBack(world, trip.Order, deal, Objection.YouCannot);
        }
        else if (DealTalks.IsAnswered(world, city, deal.To, deal.Gives, deal.Gets))
        {
            // They said no to the same words a short time ago.
            DealTalks.TakeBack(world, trip.Order, deal, DealTalks.LastReply(world, deal.To, city)?.Why is { } why and not Objection.None ? why : Objection.Useless);
        }
        else if (DealRules.IsOnlyGoods(deal.Gives, deal.Gets))
        {
            // Nobody says no to goods for nothing, so nobody asks first.
            DealTalks.Present(world, trip.Order, deal);
        }
        else
        {
            world.Set(trip.Order, deal with { State = DealState.Offered, Since = world.Now });
            Send(world, person, new(deal.To, Purpose.Propose, trip.Order.Id, Stage.Go, world.Now, Load.None, Load.None, Topic: deal.Topic));
        }
    }

    private static void Send(World world, Entity person, Journey journey)
    {
        world.Remove<Waits>(person);
        Envoys.Leave(world, person, journey);
    }

    // Somebody of the square who can walk for a day. A drink on the way is possible, and a meal is not.
    private static bool IsReady(World world, Entity person, int food) => world.TryGet<Needs>(person, out var needs) && needs is { Water: >= 400, Sleep: >= 400, Health: >= 600 } && needs.Food >= food
        && Envoys.IsFree(world, person) && Body.IsAdult(world.Get<Citizen>(person), world.Now);

    // The offer of a computer city comes from a need, and a need passes. Closed doors and soldiers end it too. A player ends the own orders alone.
    private static void Forget(World world, int city)
    {
        foreach (var (entity, deal) in world.All<Deal>())
        {
            var isOld = deal.State == DealState.Waiting && world.Has<City>(new(city)) && (world.Now - deal.Since > OrderLasts || DealTalks.IsSilenced(world, deal));
            if (deal.From == city && isOld)
            {
                world.Destroy(entity);
            }
        }
    }
}
