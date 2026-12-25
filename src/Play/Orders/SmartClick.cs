using Terra.Play.Cities;
using Terra.Play.Selections;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>
/// Finds the sensible order for a right click: go there, cut this tree, work here, build this or carry that. When
/// several people get the order, they share the work.
/// </summary>
public sealed class SmartClick(World world)
{
    // Woodcutters who come together take other trees up to this distance.
    private const int Grove = 14_000;

    private readonly Ways _ways = new();

    // The carts of this answer.
    private readonly HashSet<int> _taken = [];

    /// <summary>What the click would do. It is null when no person is selected.</summary>
    public Response? At(IReadOnlyList<int> selected, int target, Position ground)
    {
        var people = selected.Where(id => Kind.Of(world, id) is { IsPerson: true, IsForeign: false }).ToArray();
        if (people.Length == 0)
        {
            return null;
        }
        var adults = people.Where(id => Kind.Of(world, id).Thing == Thing.Adult).ToList();
        target = Kind.Owner(world, target);
        var kind = Kind.Of(world, target);
        var place = kind.Thing is Thing.None || (kind.Thing == Thing.Building && BuildingKinds.IsOpen(kind.Type))
            ? Cell.Of(ground)
            : Reach.Goal(world, new(target));
        if (kind.Thing is not (Thing.Adult or Thing.Child or Thing.Stone))
        {
            people = [.. people.Where(id => _ways.CanReach(world, Cell.Of(PlaceOf(id)), place))];
            adults = [.. adults.Where(people.Contains)];
            if (people.Length == 0)
            {
                return Response.No("order.no-way");
            }
        }
        if (FightClick.At(world, adults, target, place) is { } fight)
        {
            return fight;
        }
        _taken.Clear();
        adults = [.. adults.OrderBy(id => Apart(PlaceOf(id), place.Center)).ThenBy(id => id)];
        var isWork = kind.Thing is Thing.Tree or Thing.Site or Thing.Demolition or Thing.Pile or Thing.Cart or Thing.Grave
            || kind is { Thing: Thing.Building, HasJobs: true };
        if (isWork && kind.IsForeign)
        {
            return Response.No(Refusal.NotOurs);
        }
        if (isWork && adults.Count == 0)
        {
            return Response.No(Refusal.TooYoung);
        }
        return kind.Thing switch
        {
            Thing.Tree => Chop(adults, target),
            Thing.Site => Raise(adults, new(target)),
            Thing.Demolition => TakeDown(adults, target),
            Thing.Pile => Tidy(adults, new(target)),
            Thing.Grave => new(Answer.Go, "order.mourn", [.. adults.Take(Graves.Places).Select(id => new Send(id, new(ErrandKind.Mourn, target)))]),
            Thing.Cart => Pull(adults, new(target)),
            Thing.Building when isWork => Employ(adults, new(target)),
            Thing.Building when !kind.IsForeign && Storage.IsStore(world, new(target)) => Deliver(people, new(target)),
            Thing.Building when Amuse(people, new(target)) is { } visit => visit,
            Thing.Stone => Response.No("order.stone-needs-quarry"),
            _ => Go(people, ground, place),
        };
    }

    /// <summary>What the click after the button "Attack" does. It is null when no person is selected.</summary>
    public Response? Attack(IReadOnlyList<int> selected, int target, Position ground)
    {
        int[] adults = [.. selected.Where(id => Kind.Of(world, id) is { Thing: Thing.Adult, IsForeign: false })];
        target = Kind.Owner(world, target);
        var kind = Kind.Of(world, target);
        var place = kind.IsBuilt && !world.Get<Building>(new(target)).Kind.Open ? Reach.Goal(world, new(target)) : Cell.Of(ground);
        if (!kind.IsPerson && adults.Length > 0)
        {
            adults = [.. adults.Where(id => _ways.CanReach(world, Cell.Of(PlaceOf(id)), place))];
            if (adults.Length == 0)
            {
                return Response.No("order.no-way");
            }
        }
        return selected.Count == 0 ? null : FightClick.Chosen(world, adults, target, place);
    }

    // A site on trees needs an empty ground first, so all its people cut.
    private Response? Clear(List<int> people, Entity site)
    {
        var trees = world.All<Felling>().Where(item => item.Component.Site == site.Id).Select(item => item.Entity.Id).ToArray();
        return trees.Length == 0
            ? null
            : new(Answer.Chop, "order.clear", [.. people.Select((id, i) => new Send(id, new(ErrandKind.Chop, trees[i % trees.Length])))]);
    }

    private static Response TakeDown(List<int> people, int building) =>
        new(Answer.Build, "order.demolish", [.. people.Take(Construction.MostBuilders).Select(id => new Send(id, new(ErrandKind.Demolish, building)))]);

    // The nearest person takes this tree. The others take the trees around it, one each.
    private Response Chop(List<int> people, int tree)
    {
        var at = PlaceOf(tree);
        var trees = world.All<Tree>().Select(item => item.Entity.Id)
            .Where(id => Apart(PlaceOf(id), at) < Grove)
            .OrderBy(id => id == tree ? -1 : Apart(PlaceOf(id), at)).ThenBy(id => id)
            .Take(people.Count).ToArray();
        return new(Answer.Chop, "order.chop", [.. people.Select((id, i) => new Send(id, FirstLoad.Cut(trees[i % trees.Length])))]);
    }

    // Some bring what the site still needs, and the others build with what is there.
    private Response Raise(List<int> people, Entity site)
    {
        if (Clear(people, site) is { } first)
        {
            return first;
        }
        List<Order> orders = [];
        var missing = Missing(site);
        var builders = 0;
        foreach (var id in people)
        {
            var canBuild = Construction.CanBuild(world, site) && builders < Construction.MostBuilders;
            var load = world.Get<Hands>(new(id));
            if (load.Load != Good.None && missing.GetValueOrDefault(load.Load) > 0)
            {
                missing[load.Load] -= load.Amount;
                orders.Add(new Send(id, new(ErrandKind.Haul, site.Id, 0, load.Load, load.Amount)));
            }
            else if (canBuild && (builders == 0 || missing.Values.All(units => units <= 0)))
            {
                builders++;
                orders.Add(new Send(id, new(ErrandKind.Build, site.Id)));
            }
            else if (load.Load == Good.None && Fetch(id, site, missing) is { } errand)
            {
                orders.Add(new Send(id, errand));
            }
            else if (canBuild)
            {
                builders++;
                orders.Add(new Send(id, new(ErrandKind.Build, site.Id)));
            }
        }
        if (orders.Count > 0)
        {
            return new(Answer.Build, "order.build", orders);
        }
        if (!Construction.CanBuild(world, site) && missing.Values.Any(units => units > 0))
        {
            return Response.No("order.site-waits");
        }

        // The site goes on without them. They come anyway, because a right click on a site is never wrong.
        // They go to the site and not to a place, so they do not stay there with empty hands.
        return new(
            Answer.Build,
            Construction.CanBuild(world, site) ? "order.enough-builders" : "order.on-the-way",
            [.. people.Select(id => new Perform(id, Act.WalkTo(site)))]);
    }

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
        var left = Held(pile, good);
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

    private Response Employ(List<int> people, Entity workplace)
    {
        var jobs = world.Get<Building>(workplace).Kind.Jobs;
        var already = HireSystem.Workers(world, workplace);
        var fixedWorkers = already.Count(worker => world.Get<Job>(worker).ByOrder && !people.Contains(worker.Id));
        if (jobs - fixedWorkers <= 0)
        {
            return Response.No(Refusal.NoJobs);
        }
        return new(
            Answer.Work,
            people.Count > jobs - fixedWorkers ? "order.work-some" : "order.work",
            [.. people.Take(jobs - fixedWorkers).Select(id => new AssignJob(id, workplace.Id))]);
    }

    // As many as the place holds go in. It is null for a building where nobody has anything to do.
    private Response? Amuse(int[] people, Entity building)
    {
        if (Visits.Open(world, new(people[0]), building) is not { Places: > 0 } pastime)
        {
            return null;
        }
        var walkers = people.Where(id => Body.Age(world.Get<Citizen>(new(id)), world.Now) >= NeedSystem.InfantAge).ToArray();
        var visitors = walkers.Take(Visits.Free(world, building, pastime)).ToArray();
        return walkers.Length == 0
            ? Response.No("order.out-young")
            : visitors.Length == 0
            ? Response.No("order.out-full")
            : new(Answer.Go, $"order.out.{pastime.Deed}", [.. visitors.Select(id => new GoOut(id, building.Id))]);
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

    // Each person gets an own cell, in rings around the goal. Nobody goes into the water or into a wall.
    private Response Go(int[] people, Position ground, Cell goal)
    {
        List<Position> places = [];
        for (var ring = 0; places.Count < people.Length && ring < 12; ring++)
        {
            for (var r = -ring; r <= ring; r++)
            {
                for (var c = -ring; c <= ring; c++)
                {
                    var cell = new Cell(goal.C + c, goal.R + r);
                    if (Math.Max(Math.Abs(c), Math.Abs(r)) == ring && _ways.CanReach(world, Cell.Of(PlaceOf(people[0])), cell))
                    {
                        places.Add(ring == 0 && Cell.Of(ground) == cell ? ground : cell.Center);
                    }
                }
            }
        }
        if (places.Count == 0)
        {
            return Response.No("order.no-way");
        }
        List<Order> orders = [];
        foreach (var id in people)
        {
            // The nearest place of the ones that are left, so that the ways do not cross much.
            var own = places.Take(people.Length).MinBy(place => Apart(PlaceOf(id), place))!;
            orders.Add(new Perform(id, Act.WalkTo(own)));
            if (places.Count > 1)
            {
                places.Remove(own);
            }
        }
        return new(Answer.Go, "order.go", orders);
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

    private Position PlaceOf(int id) => world.Get<Position>(new(id));

    private static long Apart(Position a, Position b)
    {
        long dx = a.X - b.X;
        long dz = a.Z - b.Z;
        return (long)Math.Sqrt((dx * dx) + (dz * dz));
    }
}
