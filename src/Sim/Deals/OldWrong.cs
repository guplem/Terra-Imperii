using Terra.Sim.Core;
using Terra.Sim.Diplomacy;

namespace Terra.Sim.Deals;

/// <summary>
/// A grievance as it was before a peace settled it. The price of the peace is only a promise at first, so this waits until
/// somebody paid it. It is the component of its own entity.
/// </summary>
/// <param name="Deal">The number of the deal with the peace.</param>
/// <param name="Wrong">The number of the grievance.</param>
/// <param name="Before">The grievance before the deal.</param>
public sealed record OldWrong(int Deal, int Wrong, Grievance Before);

/// <summary>What a peace forgives, and what comes back when nobody paid for it.</summary>
public static class OldWrongs
{
    internal static void Settle(World world, Entity deal, int victim, int offender)
    {
        foreach (var (entity, wrong) in Grievances.Of(world, victim, offender))
        {
            if (wrong.Talks != Talks.Settled)
            {
                world.Set(world.Create(), new OldWrong(deal.Id, entity.Id, wrong));
                world.Set(entity, wrong with { Talks = Talks.Settled, Points = Math.Max(1, wrong.Points / 4), Since = world.Now });
            }
        }
    }

    /// <summary>The city still owes a part of the price. The peace itself is no price.</summary>
    internal static bool IsUnpaid(World world, Entity deal, int city) =>
        DealRules.PromisesOf(world, deal).Any(item => item.Promise.Giver == city && item.Promise.Part.Kind != DealKind.Peace);

    /// <summary>What only sleeps in a short peace, as it would wake up now. Who wants a longer one pays for it too.</summary>
    internal static IEnumerable<Grievance> Asleep(World world, int victim, int offender)
    {
        foreach (var (_, old) in world.All<OldWrong>())
        {
            if (old.Before.Victim == victim && old.Before.Offender == offender && world.TryGet<Deal>(new(old.Deal), out var deal) && Peaces.IsShort(deal)
                && world.TryGet<Grievance>(new(old.Wrong), out var now))
            {
                yield return old.Before with { Place = now.Place, IsBuilt = now.IsBuilt };
            }
        }
    }

    /// <summary>This wrong only sleeps until the end of a short peace.</summary>
    public static bool IsAsleep(World world, Entity wrong) =>
        world.All<OldWrong>().Any(item => item.Component.Wrong == wrong.Id && world.TryGet<Deal>(new(item.Component.Deal), out var deal) && Peaces.IsShort(deal));

    /// <summary>The deal is over. What nobody paid for comes back.</summary>
    /// <param name="world">The world.</param>
    /// <param name="deal">The deal.</param>
    /// <param name="debtors">The cities that did not pay.</param>
    internal static void Close(World world, Entity deal, params int[] debtors)
    {
        foreach (var debtor in debtors)
        {
            Restore(world, deal, debtor);
        }
        foreach (var (entity, old) in world.All<OldWrong>())
        {
            if (old.Deal == deal.Id)
            {
                world.Destroy(entity);
            }
        }
    }

    /// <summary>This city did not pay, so what it did is an open matter again.</summary>
    internal static void Restore(World world, Entity deal, int debtor)
    {
        foreach (var (entity, old) in world.All<OldWrong>())
        {
            if (old.Deal != deal.Id || old.Before.Offender != debtor)
            {
                continue;
            }
            // During the peace, new trees or blows can make the same wrong larger than before.
            if (world.TryGet<Grievance>(new(old.Wrong), out var now) && (now.Talks == Talks.Settled || now.Points < old.Before.Points))
            {
                // A house that went away meanwhile stays an old story.
                world.Set(new(old.Wrong), old.Before with { Place = now.Place, IsBuilt = now.IsBuilt, Since = world.Now });
            }
            world.Destroy(entity);
        }
    }
}
