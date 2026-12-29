using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;

namespace Terra.Play.Money;

/// <summary>What a work pays, in words and whole coins.</summary>
public static class PayWords
{
    /// <summary>What the coins are for, such as "2 logs", "5 h of building" or "a full day".</summary>
    /// <param name="texts">The words.</param>
    /// <param name="work">The kind of work.</param>
    /// <param name="building">The row of the building, or null for a site and for a soldier.</param>
    /// <param name="way">For each thing, or for the day.</param>
    public static string Measure(Texts texts, PaidWork work, BuildingKind? building, PayWay way)
    {
        var pay = building?.Pay ?? PayRules.KindOf(work, default);
        return way == PayWay.Day ? texts["pay.day"]
            : work == PaidWork.Site ? texts["pay.site", pay.Units]
            : pay.IsForLoads || pay.IsOnlyToBring || building is null ? texts["pay.load"]
            : Product(building) is var good and not Good.None ? texts[$"units.{good}", pay.Units]
            : texts["pay.tools", pay.Units];
    }

    /// <summary>One sentence for the work at this place, such as "Pays 7 coins for 2 logs".</summary>
    public static string Say(World world, Texts texts, Entity place)
    {
        var (work, _) = PayRules.WorkOf(world, place);
        var (kind, rate) = (PayRules.KindOf(world, place), PayRules.Of(world, place, Ownership.FirstCity));
        var measure = Measure(texts, work, work == PaidWork.Place ? world.Get<Building>(place).Kind : null, rate.Way);
        return kind.IsOnlyToBring && rate.Way == PayWay.Thing ? texts["pay.bring", Coins(world, texts, rate.Bring), measure]
            : rate.Bring > 0 ? texts["pay.both", Coins(world, texts, rate.Coins), measure, Shown(world, rate.Bring)]
            : texts["pay.for", Coins(world, texts, rate.Coins), measure];
    }

    /// <summary>What people get now for a number of the player: a nearly empty chest gives less.</summary>
    public static int Shown(World world, int coins) => CoinWords.Whole((long)coins * CoinRules.PayPercent(world));

    private static string Coins(World world, Texts texts, int coins) => CoinWords.Own(world, texts)["coins", Shown(world, coins)];

    // A place that makes several things, such as a tool bench, has no single one.
    private static Good Product(BuildingKind kind) => kind.Gathers != Good.None ? kind.Gathers : kind.Recipe?.Out ?? Good.None;
}
