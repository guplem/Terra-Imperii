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
    internal const int Carriers = 3;

    /// <summary>The people of this city carry its presents. The carriers of a computer city bring all that it promised, so only the city of the player needs this.</summary>
    public static bool AreCarried(int city) => city == Ownership.FirstCity;

    /// <summary>The promise is a part of such a present.</summary>
    public static bool IsOne(World world, Promise promise) =>
        AreCarried(promise.Giver) && world.TryGet<Deal>(new(promise.Deal), out var deal) && deal.IsPresentOf(promise.Giver);

    /// <summary>Sends somebody for each load that is not on the way yet. In the evening and in winter nobody leaves.</summary>
    public static void Send(World world, Entity entity, Promise promise)
    {
        if (!Promises.IsTimeToGo(world))
        {
            return;
        }
        // All goods of one present share the three people.
        var parts = DealRules.PromisesOf(world, new(promise.Deal)).Select(item => item.Entity.Id).ToArray();
        Journey[] onTheWay = [.. world.All<Journey>().Select(item => item.Component).Where(item => item is { Purpose: Purpose.BringGift, Stage: not Stage.Return } && parts.Contains(item.Subject))];
        var missing = promise.Missing - onTheWay.Where(walk => walk.Subject == entity.Id).Sum(walk => walk.Gives.Amount);
        for (var i = onTheWay.Length; i < Carriers && missing > 0; i++)
        {
            // The rest of a load can be small, because a weak person carries only a part.
            var load = promise.Part.Load with { Amount = Math.Min(missing, promise.Part.Load.Amount) };
            if (JourneySteps.InStores(world, promise.Giver, load.Good) < load.Amount)
            {
                break;
            }
            if (!Envoys.Send(world, promise.Giver, new(promise.Taker, Purpose.BringGift, entity.Id, Stage.Load, world.Now, load, Load.None)))
            {
                break;
            }
            missing -= load.Amount;
        }
    }
}
