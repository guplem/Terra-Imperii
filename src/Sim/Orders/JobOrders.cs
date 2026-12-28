using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>The orders about the place of work of a person.</summary>
internal static class JobOrders
{
    public static Refusal Assign(World world, Entity person, Entity workplace, bool isFixed)
    {
        if (!world.TryGet<Citizen>(person, out var citizen) || !world.Has<Building>(workplace))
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
            OrderSystem.Stop(world, leaver);
        }

        // The lock stays after another click on the same place. The work at a site has an end, so nobody is locked in it.
        isFixed = !Crews.IsSite(world, workplace) && (isFixed || (world.TryGet<Job>(person, out var old) && old.Workplace == workplace.Id && old.IsFixed));

        // Who the player sends to a site stays there until it is ready, so nothing urgent takes the person away.
        var isUrgent = !isFixed && !Crews.IsSite(world, workplace) && HireSystem.Urgent(world, Ownership.Of(world, workplace)) != Urgency.None;
        world.Set(person, new Job(workplace.Id, true, isFixed, isUrgent ? world.Now + Calendar.TicksPerDay : 0));
        OrderSystem.Stop(world, person);
        return Refusal.None;
    }

    public static Refusal Fix(World world, Entity person, bool isFixed)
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

    public static Refusal Leave(World world, Entity person)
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
        OrderSystem.Stop(world, person);
        return Refusal.None;
    }
}
