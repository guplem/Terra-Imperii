using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>Who works at a place brings what the place needs. This comes before each other walk.</summary>
internal sealed partial class TaskBoard
{
    /// <summary>
    /// The next load for the own workplace, or null. The good that stops the next batch comes first, and then the one that is
    /// gone soonest.
    /// </summary>
    /// <param name="person">Somebody who works there, with no load in the hands.</param>
    /// <param name="own">The workplace.</param>
    /// <param name="isEarly">The work can still go on, so the walk is only worth it for full hands.</param>
    /// <param name="withTools">Only the tools of the place. Without them, only the other goods.</param>
    public Errand? ForOwn(Entity person, Entity own, bool isEarly = false, bool withTools = false)
    {
        var here = Cell.Of(_world.Get<Position>(person));
        var citizen = _world.Get<Citizen>(person);
        while (true)
        {
            Offer? best = null;
            var least = (Batches: int.MaxValue, Way: int.MaxValue);
            foreach (var offer in _offers)
            {
                if (offer.To != own || offer is not { Kind: ErrandKind.Haul, IsNeed: true } || GoodKinds.IsTool(offer.Good) != withTools)
                {
                    continue;
                }
                Prepare(offer);
                if (!offer.IsOpen || (isEarly && Math.Min(Room(offer), Available(offer, offer.From)) < Hands.Empty.Room(offer.Good, Body.MostWeight(citizen, _world.Now))))
                {
                    continue;
                }
                var score = (BatchesOf(own, offer.Good), Apart(here, offer.Start));
                if (score.CompareTo(least) < 0 && _ways.CanReach(_world, here, offer.Start))
                {
                    (best, least) = (offer, score);
                }
            }
            if (best is null)
            {
                return null;
            }
            if (Accept(best, person) is { } errand)
            {
                return errand;
            }
        }
    }

    // For so many batches the good lasts, with what is on the way.
    private int BatchesOf(Entity place, Good good) =>
        (Storage.Held(_world, place, good) + _ledger.Coming(place, good)) / Math.Max(1, _world.Get<Building>(place).Kind.In[good]);
}
