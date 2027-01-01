using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Lives;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>The orders that say what one person does next. An order alone and a step of a <see cref="Chain"/> begin here.</summary>
internal static class PersonOrders
{
    public static Refusal Do(World world, Ways ways, Order order) => order switch
    {
        Send send => SendTo(world, new(send.Person), send.Errand),
        Perform perform => Act(world, new(perform.Person), perform.Act),
        GoOut visit => Visits.Send(world, ways, new(visit.Person), new(visit.Building)),
        AssignJob assign => JobOrders.Assign(world, new(assign.Person), new(assign.Workplace), assign.IsForADay),
        StartDuty duty => Duties.Start(world, new(duty.Person), duty, ways),
        _ => Refusal.Malformed,
    };

    /// <summary>The person of such an order, or null for each other order.</summary>
    public static Entity? Who(Order order) => order switch
    {
        Send send => new(send.Person),
        Perform perform => new(perform.Person),
        GoOut visit => new(visit.Person),
        AssignJob assign => new(assign.Person),
        StartDuty duty => new(duty.Person),
        _ => null,
    };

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
        OrderSystem.Stop(world, person);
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
}
