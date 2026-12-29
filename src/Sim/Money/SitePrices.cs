using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Goods;

namespace Terra.Sim.Money;

/// <summary>
/// What the city pays for a building: its loads, its work and the trees that stand there, times the two numbers of a site. Only the
/// trees are an estimate. With pay for the day, the whole time counts.
/// </summary>
public static class SitePrices
{
    /// <summary>The coins, in hundredths, for buildings that nobody began yet.</summary>
    /// <param name="world">The world.</param>
    /// <param name="kind">The building.</param>
    /// <param name="cost">The time for all of them.</param>
    /// <param name="copies">So many equal ones.</param>
    /// <param name="down">The work to take the old ones down first.</param>
    public static long Of(World world, BuildingKind kind, CostEstimate cost, int copies = 1, long down = 0) =>
        Coins(world, default, kind.Cost.Times(copies), ((long)kind.Work * copies) + down, cost);

    /// <summary>The coins that a site or a demolition still needs.</summary>
    public static long Left(World world, Entity site, CostEstimate left)
    {
        var goods = world.Has<Site>(site) ? world.Get<Building>(site).Kind.Cost.Minus(world.Get<Stock>(site).Held) : Amounts.Empty;
        var work = !world.Has<Site>(site) ? Demolishing.Left(world, site)
            : LandGifts.WorkToBuild(world, world.Get<Building>(site)) - (world.TryGet<WorkDone>(site, out var done) ? done.Amount : 0);
        return Coins(world, site, goods, work, left);
    }

    private static long Coins(World world, Entity site, Amounts goods, long work, CostEstimate time)
    {
        var rate = world.Has<Building>(site) ? PayRules.Of(world, site, Ownership.FirstCity) : PayRules.Base(world, Ownership.FirstCity, PaidWork.Site);
        if (rate.Way == PayWay.Day)
        {
            return CoinRules.PayFor(time.Total, rate.Coins);
        }
        var bring = 0L;
        foreach (var good in GoodKinds.All)
        {
            bring += goods[good] > 0 ? (long)goods[good] * rate.Bring * CoinRules.Hundred / GoodKinds.Of(good).MostInLoad : 0;
        }
        return bring + ((work + CostEstimates.WorkToClear(time)) * rate.Coins * CoinRules.Hundred / ((long)PayRules.KindOf(PaidWork.Site, default).Units * PayRules.WorkInHour));
    }
}
