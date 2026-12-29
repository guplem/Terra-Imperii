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
    /// <summary>What the coins are for, such as "2 logs", "5 h of the planned work" or "a full day".</summary>
    /// <param name="texts">The words.</param>
    /// <param name="work">The kind of work.</param>
    /// <param name="building">The row of the building, or null for a site and for a soldier.</param>
    /// <param name="way">For each thing, or for the day.</param>
    public static string Measure(Texts texts, PaidWork work, BuildingKind? building, PayWay way)
    {
        var pay = building?.Pay ?? PayRules.KindOf(work, default);
        return way == PayWay.Day ? texts["pay.day"]
            : work == PaidWork.Site ? texts["pay.site", pay.Units]
            : building?.Role == Role.Square ? texts["pay.trip"]
            : pay.IsForLoads || pay.IsOnlyToBring || building is null ? texts["pay.load"]
            : Product(building) is var good and not Good.None ? texts[$"units.{good}", pay.Units]
            : texts["pay.tools", pay.Units];
    }

    /// <summary>The name of the work, such as "Wood camp", "To build" or "Soldiers and messengers".</summary>
    public static string Name(Texts texts, PayRow row) => row.Work == PaidWork.Place ? texts[$"building.{row.Type}"] : texts[$"pay.{row.Work}"];

    /// <summary>The name for a robot game, such as "WoodCamp" or "Site".</summary>
    public static string Key(PayRow row) => row.Work == PaidWork.Place ? $"{row.Type}" : $"{row.Work}";

    /// <summary>What the coins of this row are for, such as "2 logs".</summary>
    public static string Measure(Texts texts, PayRow row) => Measure(texts, row.Work, row.Work == PaidWork.Place ? BuildingKinds.Of(row.Type, default) : null, row.Rate.Way);

    /// <summary>The line of a panel, such as "Pays 7 coins for 2 logs".</summary>
    public static string Line(World world, Texts texts, PayRow row) => Line(world, texts, row.Kind, row.Rate, Measure(texts, row));

    /// <summary>How the pay works, what a day here brings, and which work people take first.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="row">The pay.</param>
    /// <param name="canChoose">The player can change it with a click.</param>
    /// <param name="isFar">The good trees near the camp are gone, so nobody knows what a day here brings.</param>
    public static string More(World world, Texts texts, PayRow row, bool canChoose, bool isFar = false)
    {
        var (place, isDay) = (new Entity(row.Place), row.Rate.Way == PayWay.Day);
        List<string> lines = [texts[isDay ? "pay.day.help" : "pay.thing.help"]];
        if (row.Kind.ForSeed > 0 && !isDay)
        {
            lines.Add(texts["pay.seed", row.Kind.ForSeed]);
        }
        if (row.Kind.IsOnlyToBring && !isDay && (row.Place == 0 || Shops.Sells(world, place)))
        {
            lines.Add(texts["pay.seller", CoinWords.Own(world, texts)["coins", Shown(world, CoinRules.DayPay)]]);
        }
        if (world.Has<Building>(place) && !isDay && !isFar)
        {
            var coins = CoinWords.Own(world, texts)["coins", Shown(world, PayRules.InADay(world, place, Ownership.FirstCity, row.Rate))];
            lines.Add(texts["pay.here", coins]);
        }
        if (CoinRules.PayPercent(world) < 100)
        {
            lines.Add(texts["chest.less", CoinRules.PayPercent(world)]);
        }
        if (row.Work == PaidWork.Place)
        {
            // The sites have an order of their own.
            lines.Add(texts["pay.order"]);
        }
        if (canChoose)
        {
            lines.Add($"{texts["pay.click"]} {texts[row.IsOwn ? "pay.right.free" : "pay.right.fix"]}");
        }
        return string.Join('\n', lines);
    }

    /// <summary>One sentence for the work at this place, such as "Pays 7 coins for 2 logs".</summary>
    public static string Say(World world, Texts texts, Entity place)
    {
        var (work, _) = PayRules.WorkOf(world, place);
        var (kind, rate) = (PayRules.KindOf(world, place), PayRules.Of(world, place, Ownership.FirstCity));
        return Line(world, texts, kind, rate, Measure(texts, work, work == PaidWork.Place ? world.Get<Building>(place).Kind : null, rate.Way));
    }

    private static string Line(World world, Texts texts, PayKind kind, PayRate rate, string measure) =>
        kind.IsOnlyToBring && rate.Way == PayWay.Thing ? texts["pay.bring", Coins(world, texts, rate.Bring), measure]
            : rate.Bring > 0 ? texts["pay.both", Coins(world, texts, rate.Coins), measure, Shown(world, rate.Bring)]
            : texts["pay.for", Coins(world, texts, rate.Coins), measure];

    /// <summary>What people get now for a number of the player: a nearly empty chest gives less.</summary>
    public static int Shown(World world, int coins) => CoinWords.Whole((long)coins * CoinRules.PayPercent(world));

    private static string Coins(World world, Texts texts, int coins) => CoinWords.Own(world, texts)["coins", Shown(world, coins)];

    // A place that makes several things, such as a tool bench, has no single one.
    private static Good Product(BuildingKind kind) => kind.Gathers != Good.None ? kind.Gathers : kind.Recipe?.Out ?? Good.None;
}
