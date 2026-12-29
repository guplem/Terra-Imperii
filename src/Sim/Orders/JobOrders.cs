using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>The orders about the place of work of a person.</summary>
internal static class JobOrders
{
    public static Refusal Assign(World world, Entity person, Entity workplace, bool isForADay)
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

        world.Set(person, new Job(workplace.Id, true, isForADay ? world.Now + Calendar.TicksPerDay : 0));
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
        world.Set(person, new Job(job.Workplace, isFixed));

        // Who had nothing to do for days would lose the work in the same moment, and the next click could not give it back.
        world.Remove<Waits>(person);
        return Refusal.None;
    }
}
