using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>
/// The rules of a <see cref="Chain"/>. Each step begins as the same order alone. The needs of the body come between two steps,
/// and a step that is no longer possible is left out with its reason.
/// </summary>
public static class Chains
{
    /// <summary>A chain can have this order as a step. A walk needs a place, and a hand can only take a tool for later.</summary>
    public static bool IsStep(Order? order) =>
        order is Send or GoOut or AssignJob or StartDuty or Perform { Act: { Deed: Deed.Walk, Place: not null } } || IsTaking(order);

    /// <summary>It takes a tool and keeps it in the hand for the next order.</summary>
    public static bool IsTaking(Order? order) => order is Perform { Act: { Deed: Deed.Take, Target: > 0, Amount: 1 } act } && GoodKinds.IsTool(act.Good);

    /// <summary>Work and the duty of a soldier have no end, so they are always the last step.</summary>
    public static bool IsEndless(Order order) => order is AssignJob or StartDuty;

    /// <summary>The order that this person does now because of the player, or null. It counts only the ones with an end.</summary>
    public static Order? Now(World world, Entity person) =>
        world.TryGet<Chain>(person, out var chain) ? (chain.State == ChainState.Waits ? null : chain.Steps[0].Order)
        : Sent.Is(world, person) ? new Send(person.Id, world.Get<Errand>(person))
        : world.Has<Stay>(person) && world.TryGet<Doing>(person, out var doing) && doing.Act is { Deed: Deed.Walk, Target: 0 } walk ? new Perform(person.Id, walk)
        : world.TryGet<Visit>(person, out var visit) && visit.ByOrder && !world.Has<Errand>(person) ? new GoOut(person.Id, visit.At)
        : null;

    /// <summary>The person is at the first step of the chain at this moment, and not at a meal in between.</summary>
    public static bool IsOnStep(World world, Entity person) =>
        world.TryGet<Chain>(person, out var chain) && chain.State != ChainState.Waits && (!world.Has<Errand>(person) || Sent.Is(world, person));

    /// <summary>The player stays with this person: an order, or the minute after a walk.</summary>
    public static bool IsOrdered(World world, Entity person) => world.Has<Chain>(person) || world.Has<Stay>(person) || Now(world, person) is not null;

    /// <summary>The steps with one more. It stands before work with no end, and other work with no end takes the place of that one.</summary>
    public static StepList With(IReadOnlyList<ChainStep> steps, ChainStep step)
    {
        var last = steps.Count > 0 && IsEndless(steps[^1].Order) ? steps[^1] : null;
        return new([.. last is null ? steps : steps.Take(steps.Count - 1), .. last is null || IsEndless(step.Order) ? [step] : new[] { step, last }]);
    }

    /// <summary>An order with no Shift ends the chain of this person.</summary>
    public static Entity? EndedBy(Order order) => order switch
    {
        TakeControl take => new(take.Person),
        EndDuty end => new(end.Person),
        _ => PersonOrders.Who(order),
    };

    internal static Refusal Add(World world, Order order, int city)
    {
        var person = PersonOrders.Who(order)!.Value;
        var refusal = Check(world, person, order);
        if (refusal != Refusal.None)
        {
            return refusal;
        }
        var now = world.Has<Chain>(person) ? null : Now(world, person);
        var chain = world.TryGet<Chain>(person, out var old) ? old
            : new(new(now is null ? [] : [new(1, now)]), now is null ? ChainState.Waits : ChainState.Goes, city, 2);
        var steps = With(chain.Steps, new(chain.Next, order));
        if (steps.Count > Chain.MostSteps)
        {
            return Refusal.ListFull;
        }
        if (old is null && now is null && !IsForBody(world, person))
        {
            // The own work makes room for the first step, as for an order alone.
            OrderSystem.Stop(world, person);
        }
        world.Set(person, chain with { Steps = steps, Next = chain.Next + 1 });
        return Refusal.None;
    }

    internal static Refusal Drop(World world, Entity person, int number)
    {
        if (!world.TryGet<Chain>(person, out var chain))
        {
            if (number != 0 || !IsOrdered(world, person))
            {
                return Refusal.Gone;
            }
            OrderSystem.Stop(world, person);
            return Refusal.None;
        }
        if (chain.Steps.All(step => step.Number != number))
        {
            return Refusal.Gone;
        }
        if (chain.Steps[0].Number != number)
        {
            world.Set(person, chain with { Steps = new(chain.Steps.Where(step => step.Number != number)) });
            return Refusal.None;
        }
        if (chain.State != ChainState.Waits && !IsForBody(world, person))
        {
            OrderSystem.Stop(world, person);
        }
        Done(world, person);
        return Refusal.None;
    }

    /// <summary>The first step is over, and the next one can begin.</summary>
    internal static void Done(World world, Entity person)
    {
        if (!world.TryGet<Chain>(person, out var chain))
        {
            return;
        }
        if (chain.Steps.Count <= 1)
        {
            world.Remove<Chain>(person);
            return;
        }
        world.Set(person, chain with { Steps = new(chain.Steps.Skip(1)), State = ChainState.Waits });
    }

    /// <summary>The walk of the first step is over. It is false when no step comes after it: then the person stays there.</summary>
    internal static bool Arrive(World world, Entity person)
    {
        Done(world, person);
        return world.Has<Chain>(person);
    }

    /// <summary>The errand of the first step is another one now, but it is still the same step.</summary>
    internal static void Follow(World world, Entity person, Errand errand)
    {
        if (world.TryGet<Chain>(person, out var chain) && chain.State == ChainState.Goes && chain.Steps[0].Order is Send)
        {
            Put(world, person, chain, 0, new Send(person.Id, errand));
        }
    }

    /// <summary>A tree is logs now. Each step that waits for its logs names the pile, because before, it could only name the tree.</summary>
    internal static void Fell(World world, Entity tree, Entity pile)
    {
        foreach (var (person, chain) in world.All<Chain>())
        {
            var steps = chain.Steps.Select(step => IsLoadOf(step, tree) ? step with { Order = new Send(person.Id, ((Send)step.Order).Errand with { From = pile.Id }) } : step);
            world.Set(person, chain with { Steps = new(steps) });
        }
    }

    /// <summary>Who cut the tree takes its logs to the place that the player named. It is false when the next step is another one.</summary>
    internal static bool TakeLogs(World world, Ways ways, Entity person, Entity pile)
    {
        if (!world.TryGet<Chain>(person, out var chain) || chain.State != ChainState.Goes || chain.Steps.Count < 2 || !IsLoadOf(chain.Steps[1], pile))
        {
            return false;
        }
        world.Remove<Errand>(person);
        Done(world, person);
        Begin(world, ways, person);
        return true;
    }

    /// <summary>The goods in the hands have a place to go before the next step, so they do not lie on the ground.</summary>
    internal static bool BringsFirst(World world, Entity person, Chain chain) =>
        chain.State == ChainState.Waits && world.Get<Hands>(person).Load is not Good.None and var load
        && chain.Steps[0].Order is not (Perform { Act.Deed: Deed.Walk } or StartDuty)
        && !(chain.Steps[0].Order is Send { Errand: { Kind: ErrandKind.Haul, From: 0 } errand } && errand.Good == load);

    /// <summary>Begins the first step that is possible. It tells the reason of each one that is not. After the last one, there is no chain.</summary>
    internal static void Begin(World world, Ways ways, Entity person)
    {
        while (world.TryGet<Chain>(person, out var chain))
        {
            var order = chain.Steps[0].Order;
            if (chain.City != Ownership.Of(world, person))
            {
                world.Remove<Chain>(person);
                return;
            }
            if (chain.State == ChainState.Ends)
            {
                Done(world, person);
                if (!world.Has<Chain>(person) && ActionRules.Start(world, person, Act.Wait(ActionSystem.StayTicks)) == Refusal.None)
                {
                    // With the tool in the hand, the person waits for the next order, as after a walk.
                    world.Set(person, new Stay(world.Now + ActionSystem.StayTicks));
                }
                continue;
            }
            var refusal = !OrderSystem.IsOwn(world, new(world.Now, order, chain.City)) ? Refusal.NotOurs : Start(world, ways, person, chain);
            if (refusal == Refusal.None)
            {
                return;
            }
            Skip(world, person, refusal);
        }
    }

    /// <summary>The errand of the first step is over. The reason is there when it did not come to its end.</summary>
    internal static void End(World world, Ways ways, Entity person, Errand errand, Refusal last)
    {
        if (!world.TryGet<Chain>(person, out var chain) || chain.State != ChainState.Goes || !Sent.Is(world, person))
        {
            return;
        }
        var reason = Miss(world, ways, person, errand, last);
        if (reason == Refusal.None)
        {
            Done(world, person);
            return;
        }
        Skip(world, person, reason);
    }

    private static Refusal Start(World world, Ways ways, Entity person, Chain chain)
    {
        var order = chain.Steps[0].Order;
        if (order is Perform { Act: { Deed: Deed.Take } take })
        {
            return Take(world, ways, person, chain, take);
        }
        if (IsEndless(order))
        {
            var refused = PersonOrders.Do(world, ways, order);
            if (refused == Refusal.None)
            {
                world.Remove<Chain>(person);
            }
            return refused;
        }
        var here = Cell.Of(world.Get<Position>(person));
        if (order is Send send)
        {
            var errand = Fresh(world, person, send.Errand);
            order = send with { Errand = errand };
            var refusal = Why(world, errand, OrderCheck.Errand(world, person, errand));
            if (refusal != Refusal.None)
            {
                return refusal;
            }
            if (!Reaches(errand.To) || (errand.From != 0 && !Reaches(errand.From)))
            {
                return Refusal.NoWay;
            }
        }
        else if (order is Perform { Act.Place: { } place } && !SwimRules.CanReach(world, ways, person, Cell.Of(place)))
        {
            return Refusal.NoWay;
        }
        var result = PersonOrders.Do(world, ways, order);
        if (result == Refusal.None)
        {
            Put(world, person, chain with { State = ChainState.Goes }, 0, order);
        }
        return result;

        bool Reaches(int thing) => ways.CanReach(world, here, Reach.Goal(world, new(thing)));
    }

    // First the hands get free, then the person walks there, and then the hand takes the tool.
    private static Refusal Take(World world, Ways ways, Entity person, Chain chain, Act take)
    {
        var (place, hands) = (new Entity(take.Target), world.Get<Hands>(person));
        if (hands.Tool == take.Good)
        {
            Done(world, person);
            return Refusal.None;
        }
        if (!world.Has<Position>(place))
        {
            return Refusal.Gone;
        }
        if (Storage.Held(world, place, take.Good) <= 0)
        {
            return Refusal.NothingThere;
        }
        if (!ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, place)))
        {
            return Refusal.NoWay;
        }
        if ((ErrandSteps.EmptyHands(world, ways, person) ?? ErrandSteps.GoTo(world, ways, person, place)) is { } first)
        {
            world.Set(person, chain with { State = ChainState.Goes });
            return ActionRules.Start(world, person, first);
        }
        world.Set(person, chain with { State = ChainState.Ends });
        return ActionRules.Start(world, person, take);
    }

    // The errand as it is possible now. Who stopped for a drink has the goods in the hands already, and a pile can be smaller.
    private static Errand Fresh(World world, Entity person, Errand errand)
    {
        if (errand.Kind != ErrandKind.Haul || errand.By != 0)
        {
            return errand;
        }
        var held = world.Get<Hands>(person).Holds(errand.Good);
        if (held > 0)
        {
            return errand with { From = 0, Amount = held };
        }
        var most = Math.Min(Storage.Held(world, new(errand.From), errand.Good), Storage.Room(world, new(errand.To), errand.Good));
        return most > 0 && errand.From != 0 ? errand with { Amount = Math.Min(errand.Amount, most) } : errand;
    }

    private static Refusal Miss(World world, Ways ways, Entity person, Errand errand, Refusal last)
    {
        var isDone = errand.Kind switch
        {
            // Who cut the tree has the logs now, or ended the step. So this tree went to somebody else.
            ErrandKind.Chop => !FirstLoad.IsPromised(errand) && !world.Has<Tree>(new(errand.To)),
            ErrandKind.Gather or ErrandKind.Hunt => world.Get<Hands>(person).Load != Good.None,
            ErrandKind.Haul or ErrandKind.Park => last == Refusal.None,
            _ => true,
        };
        if (isDone)
        {
            return Refusal.None;
        }
        var reason = Why(world, errand, last == Refusal.None ? Refusal.Gone : last);

        // A walk with no way says only that its goal is gone.
        var to = new Entity(errand.Kind == ErrandKind.Haul && errand.From != 0 ? errand.From : errand.To);
        return reason == Refusal.Gone && world.Has<Position>(to) && !world.Has<Stump>(to)
            && !ways.CanReach(world, Cell.Of(world.Get<Position>(person)), Reach.Goal(world, to)) ? Refusal.NoWay : reason;
    }

    // The same reason in words that are true for the player.
    private static Refusal Why(World world, Errand errand, Refusal refusal) => refusal == Refusal.None ? refusal : errand.Kind switch
    {
        ErrandKind.Chop when !world.Has<Tree>(new(errand.To)) => Refusal.Gone,
        ErrandKind.Gather when world.TryGet<Wilds.Wild>(new(errand.To), out var wild) && Wilds.WildRules.Left(wild, world.Now) <= 0 => Refusal.NothingThere,
        _ => refusal,
    };

    private static void Skip(World world, Entity person, Refusal reason)
    {
        var order = world.Get<Chain>(person).Steps[0].Order;
        Done(world, person);
        if (Ownership.Of(world, person) == Ownership.FirstCity)
        {
            world.Set(world.Create(), new RefusedOrder(world.Now, new AddStep(order), reason));
        }
    }

    // The form is good already. A later step can only be checked for what does not change with time.
    private static Refusal Check(World world, Entity person, Order order)
    {
        if (!world.TryGet<Citizen>(person, out var citizen))
        {
            return Refusal.Gone;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        if (order is not (GoOut or Perform) && !Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        return order switch
        {
            Send { Errand: var errand } => OrderCheck.Errand(world, person, errand) is var refusal and not (Refusal.NoRoom or Refusal.HandsEmpty or Refusal.NothingThere) ? refusal : Refusal.None,
            GoOut visit => !world.Has<Building>(new(visit.Building)) ? Refusal.Gone : Visits.Open(world, person, new(visit.Building)) is null ? Refusal.WrongPlace : Refusal.None,
            AssignJob assign => !world.Has<Building>(new(assign.Workplace)) ? Refusal.Gone : Shops.Jobs(world, new(assign.Workplace)) == 0 ? Refusal.NoJobs : Refusal.None,
            Perform { Act: { Deed: Deed.Take } take } => !world.Has<Stock>(new(take.Target)) ? Refusal.WrongPlace
                : Ownership.Of(world, new(take.Target)) != Ownership.Of(world, person) ? Refusal.NotOurs
                : !Body.IsAdult(citizen, world.Now) ? Refusal.TooYoung : Refusal.None,
            Perform { Act.Place: { } place } => Placement.TheLand(world).Has(Cell.Of(place)) ? Refusal.None : Refusal.OutsideTheMap,
            _ => Refusal.None,
        };
    }

    private static bool IsForBody(World world, Entity person) => world.TryGet<Errand>(person, out var errand) && errand.Kind >= ErrandKind.Eat;

    private static bool IsLoadOf(ChainStep step, Entity source) => step.Order is Send { Errand: { Kind: ErrandKind.Haul, Good: Good.Wood } errand } && errand.From == source.Id;

    private static void Put(World world, Entity person, Chain chain, int index, Order order) =>
        world.Set(person, chain with { Steps = new(chain.Steps.Select((step, i) => i == index ? step with { Order = order } : step)) });
}
