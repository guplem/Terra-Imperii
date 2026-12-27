using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Work;

/// <summary>The work with a spade. A person fetches one for a long canal, digs cell after cell, and brings it back.</summary>
internal sealed partial class TaskBoard
{
    private int? _ditches;

    /// <summary>The next cell of a canal for a person who has the spade, or null when the digging is over.</summary>
    public Errand? NextDitch(Entity person, Position at)
    {
        var here = Cell.Of(at);
        var (best, next) = (int.MaxValue, default(Offer));
        foreach (var offer in _offers)
        {
            if (!IsDitch(offer))
            {
                continue;
            }
            Prepare(offer);
            if (offer.IsOpen && CostMap.Straight(here, offer.Start) is var apart && apart < best && _ways.CanReach(_world, here, offer.Start))
            {
                (best, next) = (apart, offer);
            }
        }
        if (next == null)
        {
            return null;
        }
        _version++;
        return Promise(new(next.Kind, next.To.Id), person);
    }

    private bool IsDitch(Offer offer) => offer.Kind is ErrandKind.Build or ErrandKind.Demolish && _world.Get<Building>(offer.To).Role == Role.Canal;

    // For some cells, the hands are faster than the way to a spade.
    private Errand Digging(Offer offer, Entity person)
    {
        var work = new Errand(offer.Kind, offer.To.Id);
        _ditches ??= _offers.Count(IsDitch);
        if (_ditches < ToolNeeds.CellsForASpade || !Body.IsAdult(_world.Get<Citizen>(person), _world.Now))
        {
            return work;
        }
        var best = int.MaxValue;
        foreach (var spade in GoodKinds.ToolsFor(ToolUse.Spade))
        {
            foreach (var store in _stores)
            {
                var door = Reach(store);
                if (_ledger.Available(store, spade) > 0 && Apart(door, offer.Start) is var apart && apart < best && _ways.CanReach(_world, door, offer.Start))
                {
                    (best, work) = (apart, work with { From = store.Id, Good = spade });
                }
            }
        }
        // Without a spade in the city, the first digger of a long canal makes one.
        return work.From == 0 && _ditches >= ToolNeeds.CellsForANewSpade && _stores.Count > 0 && !HasSpade()
            && ToolWork.ByHand(_world, _ways, _ledger, _foraging, _stores[0], _city, ToolUse.Spade) is { } make ? make : work;
    }

    private bool HasSpade() => GoodKinds.ToolsFor(ToolUse.Spade)
        .Any(spade => Storage.Owned(_world, _city, spade) > 0 || _stores.Exists(store => _ledger.Coming(store, spade) > 0));
}
