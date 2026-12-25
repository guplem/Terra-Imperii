using Terra.Play.Cities;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>The loads: what people bring to a site, take from a pile or a store, and pull on a cart.</summary>
public sealed partial class SmartClick
{
    private Errand? Fetch(int person, Entity site, Dictionary<Good, int> missing)
    {
        foreach (var good in missing.Where(item => item.Value > 0).Select(item => item.Key).Order())
        {
            if (Source(good, site) is not { } source)
            {
                continue;
            }
            var errand = Carry(person, site, source, good, Math.Min(missing[good], Held(source, good)));
            missing[good] -= errand.Amount;
            return errand;
        }
        return null;
    }

    private Dictionary<Good, int> Missing(Entity site)
    {
        var coming = world.All<Errand>().Select(item => item.Component)
            .Where(errand => errand.Kind == ErrandKind.Haul && errand.To == site.Id)
            .ToLookup(errand => errand.Good, errand => errand.Amount);
        return GoodKinds.All.ToDictionary(good => good, good => Storage.Room(world, site, good) - coming[good].Sum());
    }

    // What this person already brings there. A new order ends it, and without an order it goes on.
    private Errand? Promise(int person, Entity into) =>
        world.TryGet<Errand>(new(person), out var errand) && errand.Kind == ErrandKind.Haul && errand.To == into.Id ? errand : null;

    // The nearest place with the good that lets carriers take it.
    private Entity? Source(Good good, Entity to)
    {
        var piles = world.Ours<Pile>().Where(item => item.Component.Good == good).Select(item => item.Entity);
        var stocks = world.Ours<Stock>().Where(item => item.Component.Held[good] > 0 && Storage.Offers(world, item.Entity, good))
            .Select(item => item.Entity);
        var carts = world.Ours<Carrier>().Where(item => item.Component.Leader == 0 && item.Component.Holds(good) > 0 && IsFree(item.Entity)).Select(item => item.Entity);
        return Nearest(piles.Concat(stocks).Concat(carts), to);
    }

    // The one who already leads the cart keeps it. A full cart goes to a store, and an empty one goes home.
    private Response Pull(List<int> people, Entity cart)
    {
        var carrier = world.Get<Carrier>(cart);
        if (carrier.Leader != 0 && !people.Contains(carrier.Leader))
        {
            return Response.No("order.cart-led");
        }
        var person = carrier.Leader != 0 ? carrier.Leader : people[0];
        if (carrier.Load != Good.None)
        {
            if (carrier.Leader == 0)
            {
                return Tidy(people, cart);
            }
            return StoreFor(carrier.Load, cart) is { } store
                ? new(Answer.Carry, "order.carry", [new Send(person, new(ErrandKind.Haul, store.Id, 0, carrier.Load, carrier.Amount, cart.Id))])
                : Response.No("order.no-store");
        }
        return Rests.IsHome(world, cart, carrier) || !world.Has<Building>(new(carrier.Home))
            ? Go([person], carrier.Poles, Cell.Of(carrier.Poles))
            : new(Answer.Carry, "order.cart-home", [new Send(person, new(ErrandKind.Park, carrier.Home, By: cart.Id))]);
    }

    private Entity? StoreFor(Good good, Entity from) => Nearest(
        world.Ours<Stock>().Select(item => item.Entity).Where(place => Storage.IsStore(world, place) && Storage.Room(world, place, good) > 0),
        from);

    /// <summary>By hand, or with a cart when this saves much time.</summary>
    private Errand Carry(int person, Entity into, Entity from, Good good, int most)
    {
        var haul = new Errand(ErrandKind.Haul, into.Id, from.Id, good, Math.Min(most, Lift(person, good)));
        if (Haulage.ByCart(world, _ways, new(person), haul, most, cart => IsFree(cart) && !_taken.Contains(cart.Id)) is not { } byCart)
        {
            return haul;
        }
        _taken.Add(byCart.By);
        return byCart;
    }

    private bool IsFree(Entity cart) => world.All<Errand>().All(item => item.Component.By != cart.Id && item.Component.From != cart.Id);

    private Response Tidy(List<int> people, Entity pile)
    {
        var good = world.TryGet<Pile>(pile, out var known) ? known.Good : world.Get<Carrier>(pile).Load;
        if (StoreFor(good, pile) is not { } into)
        {
            return Response.No("order.no-store");
        }
        var left = Math.Min(Held(pile, good), Storage.Room(world, into, good));
        List<Order> orders = [];
        foreach (var id in people)
        {
            var errand = Carry(id, into, pile, good, left);
            if (left > 0 && errand.Amount > 0)
            {
                orders.Add(new Send(id, errand));
                left -= errand.Amount;
            }
        }
        return orders.Count > 0 ? new(Answer.Carry, "order.carry", orders) : Response.No(Refusal.HandsFull);
    }

    // A person with goods in the hands brings them in. The others only go there.
    private Response Deliver(int[] people, Entity store)
    {
        List<Order> orders = [];
        foreach (var id in people)
        {
            var hands = world.Get<Hands>(new(id));
            if (hands.Load != Good.None && Storage.Room(world, store, hands.Load) > 0)
            {
                orders.Add(new Send(id, new(ErrandKind.Haul, store.Id, 0, hands.Load, hands.Amount)));
            }
        }
        var door = Reach.Goal(world, store);
        return orders.Count > 0 ? new(Answer.Carry, "order.carry", orders) : Go(people, door.Center, door);
    }

    private Entity? Nearest(IEnumerable<Entity> places, Entity to)
    {
        var goal = Reach.Goal(world, to);
        return places.Where(place => _ways.CanReach(world, Reach.Goal(world, place), goal))
            .OrderBy(place => Apart(Reach.Goal(world, place).Center, goal.Center)).ThenBy(place => place.Id)
            .Select(place => (Entity?)place).FirstOrDefault();
    }

    private int Held(Entity place, Good good) =>
        Storage.Held(world, place, good);

    private int Lift(int person, Good good)
    {
        var body = Body.MostWeight(world.Get<Citizen>(new(person)), world.Now);
        return world.Get<Hands>(new(person)).Room(good, body);
    }
}
