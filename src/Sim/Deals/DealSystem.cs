using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;

namespace Terra.Sim.Deals;

/// <summary>Leads the deals from the first word to the last load. Without a deal, it adds nothing to the state.</summary>
public sealed class DealSystem : ISystem
{
    internal const int Interval = 100;

    public void Tick(World world)
    {
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (entity, deal) in world.All<Deal>())
        {
            if (deal.State == DealState.Offered ? !IsCarried(world, entity) : !Ownership.HasPeople(world, deal.From) || !Ownership.HasPeople(world, deal.To))
            {
                DealRules.Drop(world, entity);
            }
        }
        foreach (var (person, journey) in world.All<Journey>())
        {
            // The player answers for the first city.
            if (journey is { Purpose: Purpose.Propose, Stage: Stage.Wait, Answer: Choice.None } && journey.Host != Ownership.FirstCity && world.Now - journey.Since >= Interval)
            {
                DealTalks.Hear(world, person, journey);
            }
        }
        DealTalks.SendOwnOffers(world);
        foreach (var (entity, promise) in world.All<Promise>())
        {
            // One broken promise ends the others of the same deal.
            if (world.Has<Promise>(entity))
            {
                Promises.Look(world, entity, promise);
            }
        }
    }

    private static bool IsCarried(World world, Entity deal) =>
        world.All<Journey>().Any(item => item.Component.Purpose == Purpose.Propose && item.Component.Subject == deal.Id);
}
