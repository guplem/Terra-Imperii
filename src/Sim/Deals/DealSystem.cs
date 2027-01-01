using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Sim.Deals;

/// <summary>Leads the deals from the first word to the last load. Without a deal, it adds nothing to the state.</summary>
public sealed class DealSystem : ISystem
{
    internal const int Interval = 100;

    public void Tick(World world)
    {
        if (world.Now % SquareWork.Interval == 0)
        {
            SquareWork.Tick(world);
        }
        if (world.Now % Interval != 0)
        {
            return;
        }
        foreach (var (entity, deal) in world.All<Deal>())
        {
            Watch(world, entity, deal);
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

    private static void Watch(World world, Entity entity, Deal deal)
    {
        if (!Ownership.HasPeople(world, deal.From) || !Ownership.HasPeople(world, deal.To))
        {
            // The player waits for something that never comes. An old no needs no more words.
            if (deal.State != DealState.Refused && Ownership.FirstCity is var us && (deal.From == us || deal.To == us) && Ownership.HasPeople(world, us))
            {
                DealRules.Tell(world, NoticeKind.NobodyThere, Severity.Info, deal);
            }
            DealRules.Drop(world, entity);
        }
        else if (deal.State == DealState.Refused && world.Now - deal.Since > DealTalks.Season)
        {
            world.Destroy(entity);
        }
        else if (deal.State == DealState.Offered && Squares.HasFood(deal) && Supply.IsHungry(world, deal.From) && !IsAnswered(world, entity))
        {
            // The food goes to the own people at once, and the messenger turns home. Nobody broke a word.
            DealTalks.TakeBack(world, entity, deal, Objection.Hungry);
        }
        else if (deal.State == DealState.Offered && !IsCarried(world, entity))
        {
            // The messenger got lost. The order of a player waits for the next one, and the need of a computer city can be over.
            if (Squares.Has(world, deal.From) && !world.Has<City>(new(deal.From)))
            {
                world.Set(entity, deal with { State = DealState.Waiting, Since = world.Now });
            }
            else
            {
                DealRules.Drop(world, entity);
            }
        }
    }

    // The other city said yes or no already, so the offer cannot end any more.
    private static bool IsAnswered(World world, Entity deal) =>
        world.All<Journey>().Any(item => item.Component.Purpose == Purpose.Propose && item.Component.Subject == deal.Id && item.Component.Answer != Choice.None);

    private static bool IsCarried(World world, Entity deal) =>
        world.All<Journey>().Any(item => item.Component.Purpose == Purpose.Propose && item.Component.Subject == deal.Id);
}
