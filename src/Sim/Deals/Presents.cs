using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;

namespace Terra.Sim.Deals;

/// <summary>
/// Goods of the player for nothing. Who gives a present brings it, so the own people carry it, and they need no answer. The other city thanks
/// for each load at its store: see <see cref="Outcomes.Delivered"/>.
/// </summary>
internal static class Presents
{
    /// <summary>So many people carry one present at the same time. The others have work at home.</summary>
    private const int Carriers = 3;

    /// <summary>The carriers of a computer city bring all that it promised, so only the city of the player needs this.</summary>
    public static bool IsOne(World world, Promise promise) =>
        promise.Giver == Ownership.FirstCity && world.TryGet<Deal>(new(promise.Deal), out var deal) && deal.IsPresentOf(promise.Giver);

    /// <summary>Sends somebody for each load that is not on the way yet. It is false when nobody left.</summary>
    public static bool Send(World world, Entity entity, Promise promise)
    {
        var onTheWay = world.All<Journey>().Count(item => item.Component is { Purpose: Purpose.BringGift, Stage: not Stage.Return } && item.Component.Subject == entity.Id);
        var (load, sent) = (promise.Part.Load, 0);
        for (var i = onTheWay; i < Math.Min(Carriers, promise.Left) && JourneySteps.InStores(world, promise.Giver, load.Good) >= load.Amount; i++)
        {
            if (!Envoys.Send(world, promise.Giver, new(promise.Taker, Purpose.BringGift, entity.Id, Stage.Load, world.Now, load, Load.None)))
            {
                break;
            }
            sent++;
        }
        return sent > 0;
    }
}
