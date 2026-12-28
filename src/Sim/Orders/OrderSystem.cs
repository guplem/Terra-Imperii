using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Farming;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Terrain;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>Does each order at its tick, in the order in which they came.</summary>
public sealed class OrderSystem(Ways ways) : ISystem
{
    private const int RefusalStays = 5 * World.TicksPerSecond;

    /// <summary>
    /// Adds an order for a later tick, or for the next one. In a LAN game, each computer must add the same orders in
    /// the same sequence.
    /// </summary>
    public static void Give(World world, Order order, int delay = 0, int city = Ownership.FirstCity) =>
        world.Set(world.Create(), new PendingOrder(world.Now + delay, order, city));

    public void Tick(World world)
    {
        foreach (var (entity, refused) in world.All<RefusedOrder>())
        {
            if (refused.Tick + RefusalStays <= world.Now)
            {
                world.Destroy(entity);
            }
        }
        foreach (var (entity, pending) in world.All<PendingOrder>())
        {
            if (pending.Tick > world.Now)
            {
                continue;
            }
            world.Destroy(entity);
            var form = OrderCheck.Form(pending.Order);
            var refusal = form != Refusal.None ? form
                : !IsOwn(world, pending) ? Refusal.NotOurs
                : IsForLeaver(world, pending.Order) ? Refusal.LeavesTheCity
                : Do(world, pending.Order, pending.City);
            // Only the first city has a player who reads.
            if (refusal != Refusal.None && pending.City == Ownership.FirstCity)
            {
                world.Set(entity, new RefusedOrder(world.Now, pending.Order, refusal));
            }
        }
    }

    // A city commands only its own people and buildings.
    private static bool IsOwn(World world, PendingOrder pending)
    {
        return pending.Order switch
        {
            CancelSite cancel => Has(cancel.Site),
            GoFirst first => Has(first.Site),
            FixShelf fix => Has(fix.Place),
            FreeShelf free => Has(free.Place),
            SellHere sell => Has(sell.Store),
            AskFor ask => Has(ask.Place),
            StopAsking stop => Has(stop.Place),
            Demolish demolish => Has(demolish.Building),
            Replace replace => Has(replace.Building),
            AssignJob assign => Has(assign.Person) && Has(assign.Workplace),
            FixJob fix => Has(fix.Person),
            LeaveJob leave => Has(leave.Person),
            ChooseKeeper keeper => Has(keeper.Home) && Has(keeper.Person),
            Send send => Has(send.Person),
            GoOut visit => Has(visit.Person) && Has(visit.Building),
            Perform perform => Has(perform.Person),
            TakeControl take => Has(take.Person),
            ReleaseControl release => Has(release.Person),
            StartDuty duty => Has(duty.Person),
            EndDuty duty => Has(duty.Person),
            Remember remember => Has(remember.Person),
            _ => true,
        };

        // A thing that is gone has no owner, and its order gives the reason.
        bool Has(int thing) => !world.Has<Position>(new(thing)) || Ownership.Of(world, new(thing)) == pending.City;
    }

    // The body goes away at the edge of the map, also from the hands of a player.
    private static bool IsForLeaver(World world, Order order) => order switch
    {
        AssignJob assign => world.Has<Leaving>(new(assign.Person)),
        ChooseKeeper keeper => world.Has<Leaving>(new(keeper.Person)),
        Send send => world.Has<Leaving>(new(send.Person)),
        GoOut visit => world.Has<Leaving>(new(visit.Person)),
        Perform perform => world.Has<Leaving>(new(perform.Person)),
        TakeControl take => world.Has<Leaving>(new(take.Person)),
        StartDuty duty => world.Has<Leaving>(new(duty.Person)),
        _ => false,
    };

    private Refusal Do(World world, Order order, int city) => order switch
    {
        PlaceBuilding place => Place(world, place, city),
        PlaceFarm farm => Farm(world, farm, city),
        PlaceRoad road => Road(world, road, city),
        PlaceCanal canal => Canals.Dig(world, canal.Cells, city),
        PlaceBridge bridge => Bridge(world, bridge, city),
        CancelSite cancel => Construction.Cancel(world, new(cancel.Site)),
        GoFirst first => SiteOrder.Choose(world, new(first.Site), first.IsOn),
        Demolish demolish => Demolishing.Start(world, new(demolish.Building), null),
        Replace replace => Exchange(world, new(replace.Building), new(replace.Type, replace.Builders)),
        AssignJob assign => Assign(world, new(assign.Person), new(assign.Workplace), assign.IsFixed),
        FixJob fix => Fix(world, new(fix.Person), fix.IsFixed),
        LeaveJob leave => Leave(world, new(leave.Person)),
        ChooseKeeper keeper => Homes.Keepers.Appoint(world, new(keeper.Home), new(keeper.Person)),
        Send send => SendTo(world, new(send.Person), send.Errand),
        GoOut visit => Visits.Send(world, ways, new(visit.Person), new(visit.Building)),
        Perform perform => Act(world, new(perform.Person), perform.Act),
        TakeControl take => Control(world, new(take.Person)),
        ReleaseControl release => Release(world, new(release.Person)),
        StartDuty duty => Duties.Start(world, new(duty.Person), duty, ways),
        EndDuty duty => Duties.End(world, new(duty.Person)),
        GiveIn give => Raids.GiveIn(world, give.City, city),
        Remember remember => LifeBook.Mark(world, new(remember.Person), remember.IsOn),
        AnswerMessenger answer => Outcomes.Answer(world, city, new(answer.Messenger), answer.Choice),
        SendGift gift => NeighborOrders.Gift(world, gift, city),
        EndAgreement end => NeighborOrders.End(world, new(end.Agreement), city),
        ProposeDeal deal => DealTalks.Propose(world, city, deal.City, deal.Gives, deal.Gets),
        EndDeal end => DealRules.End(world, new(end.Deal), city),
        ChooseEffort choose => Choose(world, city, choose),
        FixShelf fix => ShelfRules.Choose(world, new(fix.Place), fix.Good, (fix.Least, fix.Most), fix.IsForAll),
        FreeShelf free => ShelfRules.Choose(world, new(free.Place), free.Good, null, free.IsForAll),
        SellHere or ChooseCoins or HoldFeast => Money.CoinOrders.Do(world, order, city),
        AskFor ask => AskRules.Ask(world, new(ask.Place), new(ask.Good, ask.Form, ask.Amount, 0)),
        StopAsking stop => AskRules.Stop(world, new(stop.Place), stop.Good, stop.IsBring),
        Study study => KnowledgeRules.Choose(world, city, study.Piece),
        _ => throw new NotSupportedException(order.ToString()),
    };

    private static Refusal Choose(World world, int city, ChooseEffort choose)
    {
        // The same building can have jobs in one people and none in another.
        var people = Culture.PeopleOf(world, city);
        if (people.Of(choose.Type).Jobs == 0)
        {
            return Refusal.Malformed;
        }

        // More work on the fields counts for each kind of farm. So a building that comes later follows the same choice.
        foreach (var type in people.All(BuildingKinds.RoleOf(choose.Type)).Append(choose.Type).Distinct())
        {
            Efforts.Choose(world, city, type, choose.Effort);
        }
        return Refusal.None;
    }

    private static Refusal Place(World world, PlaceBuilding order, int city)
    {
        if (BuildingKinds.RoleOf(order.Type) == Role.Farm || BuildingKinds.IsOpen(order.Type))
        {
            return Refusal.WrongPlace;
        }
        var building = Culture.Plan(world, new(order.Type, order.Builders), order.Column, order.Row, order.Turn, city) with { Slant = order.Slant };
        var refusal = Placement.Check(world, building, city);
        if (refusal == Refusal.None)
        {
            Construction.Found(world, building, false, city);
        }
        return refusal;
    }

    private static Refusal Bridge(World world, PlaceBridge order, int city)
    {
        if (PeopleKinds.Of(order.Builders ?? Culture.Of(world, city)).Of(order.Type).Deck == null)
        {
            return Refusal.WrongPlace;
        }
        var bridge = Crossings.Plan(world, new(order.Type, order.Builders), order.From, order.Turn, city);
        var refusal = Placement.Check(world, bridge, city);
        if (refusal == Refusal.None)
        {
            Construction.Found(world, bridge, false, city);
        }
        return refusal;
    }

    private static Refusal Farm(World world, PlaceFarm order, int city)
    {
        if (BuildingKinds.RoleOf(order.Type) != Role.Farm)
        {
            return Refusal.WrongPlace;
        }
        var building = Culture.Plan(world, order.Type, order.Column, order.Row, order.Turn, city) with { Slant = order.Slant };
        var refusal = Farms.Check(world, building, order.Field, city);
        if (refusal == Refusal.None)
        {
            Farms.AddField(world, Construction.Found(world, building, false, city), order.Field);
        }
        return refusal;
    }

    private static Refusal Road(World world, PlaceRoad order, int city)
    {
        var last = Refusal.None;
        var placed = false;
        foreach (var cell in order.Cells)
        {
            var road = Culture.First(world, Role.Road, cell.C, cell.R, 0, city);
            var refusal = Placement.Check(world, road, city);
            if (refusal == Refusal.None)
            {
                Construction.Found(world, road, false, city);
                placed = true;
            }
            last = refusal == Refusal.None ? last : refusal;
        }
        return placed ? Refusal.None : last;
    }

    private static Refusal Exchange(World world, Entity old, Design design)
    {
        var refusal = Demolishing.CheckReplace(world, old, design);
        return refusal == Refusal.None
            ? Demolishing.Start(world, old, Demolishing.Successor(world, world.Get<Building>(old), design, Ownership.Of(world, old)))
            : refusal;
    }

    private static Refusal Assign(World world, Entity person, Entity workplace, bool isFixed)
    {
        if (!world.TryGet<Citizen>(person, out var citizen) || !world.TryGet<Building>(workplace, out var building))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        if (Money.Shops.Jobs(world, workplace) == 0)
        {
            return Refusal.NoJobs;
        }
        var others = HireSystem.Workers(world, workplace).Where(worker => worker != person).ToArray();
        if (others.Length >= Money.Shops.Jobs(world, workplace))
        {
            if (HireSystem.Leavers(world, workplace, [person.Id]) is not [var leaver, ..])
            {
                return Refusal.NoJobs;
            }
            world.Remove<Job>(leaver);
            Stop(world, leaver);
        }
        // The lock stays after another click on the same place.
        // The work at a site has an end, so nobody is locked in it.
        isFixed = !Crews.IsSite(world, workplace) && (isFixed || (world.TryGet<Job>(person, out var old) && old.Workplace == workplace.Id && old.IsFixed));
        // Who the player sends to a site stays there until it is ready, so nothing urgent takes the person away.
        var isUrgent = !isFixed && !Crews.IsSite(world, workplace) && HireSystem.Urgent(world, Ownership.Of(world, workplace)) != Urgency.None;
        world.Set(person, new Job(workplace.Id, true, isFixed, isUrgent ? world.Now + Calendar.TicksPerDay : 0));
        Stop(world, person);
        return Refusal.None;
    }

    private static Refusal Fix(World world, Entity person, bool isFixed)
    {
        if (!world.TryGet<Job>(person, out var job))
        {
            return Refusal.NoJobs;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        if (isFixed && Crews.SiteOf(world, person) is not null)
        {
            return Refusal.WrongPlace;
        }
        world.Set(person, job with { IsFixed = isFixed });
        return Refusal.None;
    }

    private static Refusal Leave(World world, Entity person)
    {
        if (!world.Has<Job>(person))
        {
            return Refusal.NoJobs;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        world.Remove<Job>(person);
        Stop(world, person);
        return Refusal.None;
    }

    private static Refusal SendTo(World world, Entity person, Errand errand)
    {
        if (!world.TryGet<Citizen>(person, out var citizen))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        if (world.Has<Controlled>(person))
        {
            return Refusal.UnderControl;
        }
        var refusal = OrderCheck.Errand(world, person, errand);
        if (refusal != Refusal.None)
        {
            return refusal;
        }
        Stop(world, person);
        world.Set(person, errand);
        world.Set(person, new Sent(errand.Kind, errand.To));
        if (errand.Kind == ErrandKind.Mourn)
        {
            Graves.Wish(world, person, new(errand.To));
        }
        return Refusal.None;
    }

    private static Refusal Act(World world, Entity person, Act act)
    {
        if (!world.Has<Citizen>(person))
        {
            return Refusal.Gone;
        }
        var refusal = Sights.IsHidden(world, Ownership.Of(world, person), act.Target) ? Refusal.NotSeen : ActionRules.Start(world, person, act);
        if (refusal == Refusal.None)
        {
            world.Remove<Errand>(person);
            world.Remove<Stay>(person);
            world.Remove<Flight>(person);
            // A soldier who does one movement by hand keeps the job. A soldier who gets other work does not.
            if (act.Deed is not (Deed.Strike or Deed.Guard or Deed.Dodge or Deed.Stride))
            {
                world.Remove<Duty>(person);
            }

            // A body under direct control stays for as long as the player wants.
            if (act is { Deed: Deed.Walk, Target: 0 } && !world.Has<Controlled>(person))
            {
                world.Set(person, new Stay(0));
            }
        }
        return refusal;
    }

    private static Refusal Control(World world, Entity person)
    {
        if (!world.TryGet<Citizen>(person, out var citizen))
        {
            return Refusal.Gone;
        }
        if (!Body.IsAdult(citizen, world.Now))
        {
            return Refusal.TooYoung;
        }
        Stop(world, person);
        world.Set(person, new Controlled());
        return Refusal.None;
    }

    private static Refusal Release(World world, Entity person)
    {
        if (!world.Has<Controlled>(person))
        {
            return Refusal.Gone;
        }
        world.Remove<Controlled>(person);

        // Without an errand, nobody would know that this person still works on the tree.
        Stop(world, person);
        return Refusal.None;
    }

    // The goods stay in the hands. The plan finds a place for them.
    internal static void Stop(World world, Entity person)
    {
        world.Remove<Duty>(person);
        world.Remove<Flight>(person);
        world.Remove<Errand>(person);
        world.Remove<Doing>(person);
        world.Remove<Stay>(person);
        world.Remove<Journey>(person);
        world.Remove<Visit>(person);
    }
}
