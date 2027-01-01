using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Money;
using Terra.Sim.Orders;

namespace Terra.Play.Money;

/// <summary>The price of one good, for the page of the chest and for the panel of a store.</summary>
/// <param name="Good">What families buy.</param>
/// <param name="Name">Its name.</param>
/// <param name="Place">The store, or 0 for the whole city.</param>
/// <param name="Coins">The price of now in whole coins, also when the order of the player still waits.</param>
/// <param name="IsOwn">The player set it for this store alone.</param>
/// <param name="IsTooDear">Because of this price, a quarter of the families can pay the good no more.</param>
public sealed record PriceRow(Good Good, string Name, int Place, int Coins, bool IsOwn, bool IsTooDear)
{
    public PriceGroup Group => PriceRules.GroupOf(Good);

    public int Usual => PriceRules.Usual(Good);

    public int Most => PriceRules.Most(Good);
}

/// <summary>The prices that the player can set, what each one means, and the orders for them.</summary>
public static class PriceSheet
{
    /// <summary>From this part of the families on, a price is too dear, in percent.</summary>
    private const int Many = 25;

    // The player reads no number of the mood.
    private const int SomeMood = 50;
    private const int MuchMood = 500;

    // The forecast is not better than this part of all coins, in percent.
    private const int Known = 1;

    /// <summary>The prices of the city, for each good that it has.</summary>
    public static IReadOnlyList<PriceRow> City(World world, Texts texts, IReadOnlyList<Order> waiting)
    {
        if (!CoinWords.HasCoins(world))
        {
            return [];
        }
        var (budget, payers) = (CoinSheet.BudgetOf(world, waiting), new Payers(world));
        return [.. Goods(world, budget).Select(good => Row(texts, payers, good, 0, budget.Coins(good), false))];
    }

    /// <summary>
    /// The prices in one store: of the goods that lie there, of bread when the city has some, and of what has a price of its own. It is empty for a place that does not sell.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The orders that the rules did not do yet.</param>
    /// <param name="place">The store.</param>
    /// <param name="open">The good whose number the player reads now. It stays, also when the last unit is sold.</param>
    public static IReadOnlyList<PriceRow> Of(World world, Texts texts, IReadOnlyList<Order> waiting, Entity place, Good open = Good.None)
    {
        if (!CoinWords.HasCoins(world) || Ownership.Of(world, place) != Ownership.FirstCity || !world.Has<Building>(place) || !Shops.Sells(world, place))
        {
            return [];
        }
        var (budget, payers) = (CoinSheet.BudgetOf(world, waiting), new Payers(world));
        List<PriceRow> rows = [];

        // Bread is sold out on many evenings, and the player must still find its price.
        var daily = Goods(world, budget);
        foreach (var good in PriceRules.Sold.Where(good => PriceRules.CanChoose(world, place, good)).OrderBy(PriceRules.GroupOf))
        {
            var own = Own(world, waiting, place, good);
            if (own is not null || good == open || Storage.Held(world, place, good) > 0 || (GoodKinds.Of(good).Home == HomeUse.EachDay && daily.Contains(good)))
            {
                rows.Add(Row(texts, payers, good, place.Id, own ?? budget.Coins(good), own is not null));
            }
        }
        return rows;
    }

    /// <summary>The order that sets this price.</summary>
    public static Order OrderOf(PriceRow row, int coins) => row.Place == 0 ? new ChoosePrice(row.Good, coins) : new FixPrice(row.Place, row.Good, coins);

    /// <summary>A store gets the price of the city back, or it keeps the one of now.</summary>
    public static Order Turn(PriceRow row) => row.IsOwn ? new FreePrice(row.Place, row.Good) : new FixPrice(row.Place, row.Good, row.Coins);

    /// <summary>What a price would mean, before the player lets go: first who can pay it, and for the whole city also the chest and the mood.</summary>
    public static IReadOnlyList<string> Meaning(World world, Texts texts, IReadOnlyList<Order> waiting, PriceRow row, int coins)
    {
        texts = CoinWords.Own(world, texts);
        List<string> lines = [Payer(world, texts, row, coins)];
        if (row.Place != 0)
        {
            return lines;
        }
        var budget = CoinSheet.BudgetOf(world, waiting);
        var year = CoinYear.Of(world);
        if (year.With(budget.With(row.Good, row.Usual)) is not { } usual || year.With(budget.With(row.Good, coins)) is not { } then)
        {
            // The page says already when the forecast begins.
            return lines;
        }

        // The effect of a price lasts, so the words compare it with the usual price. Compared with the price of now, they would say "no effect"
        // as soon as the player lets go.
        var more = More(world, usual, then);
        lines.Add($"{texts[more > 0 ? "price.chest.more" : more < 0 ? "price.chest.less" : "price.chest", CoinWords.Name(world, texts, then.Chest), Math.Abs(more)]}."
            + (then.Percent < 100 || then.ShortIn > 0 ? $" {texts["budget.short"]}" : "")
            + (coins == row.Usual ? "" : $" {texts[Mood(usual, then) is var mood and not 0 ? $"budget.mood.{mood}" : "price.mood.same"]}"));
        return lines;
    }

    // The coins that the chest has more then, or 0 when the forecast is not so exact.
    private static int More(World world, CoinOutlook now, CoinOutlook then) =>
        Math.Abs(then.Chest - now.Chest) * 100 > CoinRules.All(world) * Known ? CoinWords.Whole(then.Chest) - CoinWords.Whole(now.Chest) : 0;

    private static int Mood(CoinOutlook now, CoinOutlook then) =>
        then.Mood - now.Mood is var mood && Math.Abs(mood) >= MuchMood ? 2 * Math.Sign(mood) : Math.Abs(mood) >= SomeMood ? Math.Sign(mood) : 0;

    /// <summary>How the chest and the mood would change with another choice.</summary>
    internal static IReadOnlyList<string> Result(World world, Texts texts, CoinOutlook now, CoinOutlook then)
    {
        List<string> lines = [texts["budget.chest", CoinWords.Name(world, texts, then.Chest)] + CoinSheet.Change(More(world, now, then))];
        if (then.Percent < 100 || then.ShortIn > 0)
        {
            lines.Add(texts["budget.short"]);
        }
        lines.Add(texts[$"budget.mood.{Mood(now, then)}"]);
        return lines;
    }

    /// <summary>The tip of a price: what it is, who pays it, and what a click does.</summary>
    public static string More(World world, Texts texts, PriceRow row)
    {
        texts = CoinWords.Own(world, texts);
        List<string> lines = [texts["good.price", CoinWords.Name(world, texts, (long)row.Coins * CoinRules.Hundred)], Payer(world, texts, row, row.Coins), texts[$"price.{row.Group}.help"]];
        if (row.Good == Comforts.Of(world)[0] && row.Place == 0)
        {
            lines.Add(texts["price.homes"]);
        }
        if (row.Coins != row.Usual)
        {
            lines.Add(texts[$"price.{(row.Coins > row.Usual ? "high" : "low")}{(CoinMood.IsFelt(row.Good, row.Coins) ? "" : ".little")}"]);
        }
        if (row.Place == 0)
        {
            var own = Own(world, row.Good);
            if (own > 0)
            {
                lines.Add(texts["price.own", own]);
            }
        }
        else
        {
            lines.Add(texts[row.IsOwn ? "price.right.free" : "price.right.fix"]);
        }
        return string.Join('\n', lines);
    }

    // The places with a price of their own for this good.
    private static int Own(World world, Good good) => world.Ours<Prices>().Count(item => PriceRules.IsOwn(world, item.Entity, good));

    private static string Payer(World world, Texts texts, PriceRow row, int coins)
    {
        var (can, all) = new Payers(world).Of(row.Place, row.Good, coins);
        return coins == 0 && (row.Place != 0 || Own(world, row.Good) == 0) ? texts["price.free"] : all == 0 ? texts["price.nobody"]
            : texts[$"price.can.{row.Group}", can, all] is var words && row.Place == 0 ? words : texts["price.near", words];
    }

    private static PriceRow Row(Texts texts, Payers payers, Good good, int place, int coins, bool isOwn)
    {
        var ((can, all), before) = (payers.Of(place, good, coins), payers.Of(place, good, PriceRules.Usual(good)).Can);
        return new(good, TopName(texts, good), place, coins, isOwn, coins > PriceRules.Usual(good) && all > 0 && (before - can) * 100 >= all * Many);
    }

    private static string TopName(Texts texts, Good good) => texts[$"good.{good}"] is { Length: > 0 } name ? char.ToUpper(name[0], System.Globalization.CultureInfo.InvariantCulture) + name[1..] : "";

    // What the city has or makes, and what the player set before.
    private static IReadOnlyList<Good> Goods(World world, Budget budget)
    {
        var all = world.Ours<Stock>().Aggregate(Amounts.Empty, (sum, item) => sum.Plus(item.Component.Held));
        Entity[] places = [.. world.Ours<Building>().Select(item => item.Entity).Where(place => Storage.IsReady(world, place))];
        return [.. PriceRules.Sold.Where(good => all[good] > 0 || budget.Prices.Has(good) || places.Any(place => Storage.IsMade(world, place, good)))];
    }

    private static int? Own(World world, IReadOnlyList<Order> waiting, Entity place, Good good)
    {
        int? own = PriceRules.IsOwn(world, place, good) ? world.Get<Prices>(place).Coins[good] : null;
        foreach (var order in waiting)
        {
            own = order switch
            {
                FixPrice fix when fix.Store == place.Id && fix.Good == good => fix.Coins,
                FreePrice free when free.Store == place.Id && free.Good == good => null,
                _ => own,
            };
        }
        return own;
    }
}
