using Terra.Play.Goods;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Terra.Sim.Work;

namespace Terra.Play.Money;

/// <summary>What the last day of a purse or of a place says: what came, what went and what is there.</summary>
/// <param name="Coins">What is there, or what a place gave to the chest. A cost has a minus.</param>
/// <param name="Day">What came and went yesterday, such as "+40 −28", or nothing.</param>
/// <param name="More">The same in words.</param>
public sealed record CoinCount(string Coins, string Day, string More);

/// <summary>
/// The coins in words and numbers. The rules count hundredths, and the player reads whole coins. It says nothing in a city
/// that does not pay yet, so nobody meets a coin before the first market.
/// </summary>
public static class CoinWords
{
    /// <summary>The words of the coins belong to the people of the city: coins in Rome, and measures of grain in Egypt.</summary>
    internal static Texts Own(World world, Texts texts) => texts.In(Sim.Civilizations.Culture.Of(world, Ownership.FirstCity));

    /// <summary>A log of a near forest costs less than this.</summary>
    private const int DearLog = 6;

    /// <summary>Our city pays for work.</summary>
    public static bool HasCoins(World world) => CoinRules.Pays(world);

    /// <summary>Whole coins, such as 48.</summary>
    public static int Whole(long hundredths) => (int)(Math.Sign(hundredths) * ((Math.Abs(hundredths) + (CoinRules.Hundred / 2)) / CoinRules.Hundred));

    /// <summary>With the name, such as "48 coins".</summary>
    public static string Name(World world, Texts texts, long hundredths) => Own(world, texts)["coins", Whole(hundredths)];

    /// <summary>The chest cannot pay all of the work.</summary>
    public static bool IsShort(World world) => CoinRules.Of(world) is { PaySince: >= 0, Percent: < 100 };

    /// <summary>Why all earn less or more than usual now, or null.</summary>
    public static string? PartOfPay(Texts texts, int percent) => percent == 100 ? null : texts[percent < 100 ? "chest.less" : "chest.more", percent];

    /// <summary>The coins of the chest with their name.</summary>
    public static string ChestName(World world, Texts texts) => Name(world, texts, CoinRules.Of(world)?.Coins ?? 0);

    /// <summary>The number of the top bar.</summary>
    public static string Chest(World world) => $"{Whole(CoinRules.Of(world)?.Coins ?? 0)}";

    /// <summary>The lines of the tip of the chest: what it is, the day before, and the homes that the city feeds.</summary>
    public static string ChestMore(World world, Texts texts)
    {
        if (CoinRules.Of(world) is not { } chest)
        {
            return "";
        }
        var day = chest.Yesterday;
        List<string> lines = [texts["chest.help"]];
        if (day.Paid + day.Sold > 0)
        {
            lines.Add(texts["chest.day", Whole(day.Paid), Whole(day.Sold)]);
        }
        if (PartOfPay(texts, chest.Percent) is { } part)
        {
            lines.Add(part);
        }
        if (!CoinRules.Sells(world))
        {
            lines.Add(texts["chest.sale-soon"]);
        }
        else if (Shops.FarHomes(world, Ownership.FirstCity) is var far and > 0)
        {
            lines.Add(texts["chest.far", far]);
        }
        return string.Join('\n', lines);
    }

    /// <summary>
    /// A warning before the click, when the work costs more than the chest has. It is null when all is well. A very full chest pays more
    /// only while it is full, so the warning takes the usual pay.
    /// </summary>
    public static string? TooDear(World world, Texts texts, long? cost) =>
        CoinRules.Of(world) is { PaySince: >= 0 } chest && cost is { } price && price * Math.Min(100, chest.Percent) / 100 > chest.Coins
            ? texts["coins.too-dear", Name(world, texts, chest.Coins)] : null;

    /// <summary>What a site cost until now and what is still to go, or the true cost of a ready building, as a number and as words. Both are empty when nobody paid for it.</summary>
    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="place">The site or the building.</param>
    /// <param name="left">What a site still needs, or null when nobody can reach it.</param>
    public static (string Number, string Words) Site(World world, Texts texts, Entity place, CostEstimate? left)
    {
        var paid = world.TryGet<SitePay>(place, out var pay) ? pay.Paid : 0;
        if (!HasCoins(world) || (paid == 0 && !world.Has<Site>(place)))
        {
            return ("", "");
        }
        if (!world.Has<Site>(place) || left is null)
        {
            return ($"{Whole(paid)}", texts[world.Has<Site>(place) ? "coins.paid" : "coins.took", Name(world, texts, paid)]);
        }
        var still = Whole(Cost(world, SitePrices.Left(world, place, left)));
        return ($"{Whole(paid)} + {still}", texts["coins.site", Name(world, texts, paid), still]);
    }

    /// <summary>What the city paid for a site, and what it will have paid at the end. It is null when the site costs nothing.</summary>
    internal static (int Paid, int All)? OfSite(World world, Entity site, CostEstimate? left)
    {
        var paid = world.TryGet<SitePay>(site, out var pay) ? pay.Paid : 0;
        var all = paid + (left is null ? 0 : Cost(world, SitePrices.Left(world, site, left)));
        return HasCoins(world) && Whole(all) > 0 ? (Whole(paid), Whole(all)) : null;
    }

    /// <summary>The coins of a price before the click.</summary>
    public static GoodLine Priced(World world, Texts texts, GoodLine line, long cost)
    {
        if (!HasCoins(world))
        {
            return line;
        }
        var more = texts["coins.about", Name(world, texts, Cost(world, cost))];
        return line with { Coins = $"{Whole(Cost(world, cost))}", CoinsMore = more, Name = $"{line.Name}. {more}" };
    }

    /// <summary>What the work costs, such as "about 48 coins", or null in a city that does not pay.</summary>
    public static string? Work(World world, Texts texts, long cost) => HasCoins(world) ? texts["work.about", Name(world, texts, Cost(world, cost))] : null;

    /// <summary>The coins for this work now. While the chest is nearly empty, it costs less too, and while it is very full, more.</summary>
    internal static long Cost(World world, long full) => full * CoinRules.PayPercent(world) / 100;

    /// <summary>A home shows so many purses. Its other families show theirs at their people.</summary>
    public const int MostPurses = 3;

    /// <summary>The purses of the families of a home, the family of the first person first.</summary>
    public static IReadOnlyList<CoinCount> Home(World world, Texts texts, int home) => !HasCoins(world) ? []
        : [.. HomeWords.People(world, home).Select(person => FamilyUnits.HeadOf(world, new(person))).Distinct().Select(head => Purse(world, texts, head)).OfType<CoinCount>()];

    /// <summary>The purse of the family of this person, or null.</summary>
    public static CoinCount? Purse(World world, Texts texts, Entity person)
    {
        if (!HasCoins(world) || Purses.Of(world, person) is not { } purse)
        {
            return null;
        }
        var day = purse.Yesterday(world.Now);
        var words = texts["purse.day", Whole(day.Earned), Whole(day.Spent), Signed(Whole(day.Earned) - Whole(day.Spent) - Whole(day.Tax))];
        if (day.Tax > 0)
        {
            words += $"\n{texts["purse.tax", Name(world, texts, day.Tax)]}";
        }
        return new($"{Whole(purse.Coins)}", Day(day.Earned, day.Spent + day.Tax), day.Given > 0 ? $"{words}\n{texts["purse.given", Name(world, texts, day.Given)]}" : words);
    }

    /// <summary>What this person saves for, with the bar "48/80", or null for a person with no dream.</summary>
    public static (MeterState Way, string Words, string More)? Dream(World world, Texts texts, Entity person)
    {
        if (!HasCoins(world) || !world.TryGet<Dream>(person, out var dream) || Comforts.SavedFor(world, person) is not var (saved, price))
        {
            return null;
        }
        var way = new MeterState(Whole(saved), Whole(price));
        var isThere = world.TryGet<Resident>(person, out var home) && Shops.For(world, new(home.Home), dream.Good) is not null;
        return (way, texts[$"dream.{dream.Good}"], $"{texts["dream.help", Own(world, texts)["coins", way.Held], way.Most, Comforts.DaysLeft]}{(isThere ? "" : $"\n{texts["dream.gone"]}")}");
    }

    /// <summary>Why no family moves to this free home, or null. It needs savings when it is better than a hut.</summary>
    public static string? FreeHome(World world, Texts texts, Entity home) =>
        CoinRules.Sells(world) && world.TryGet<Building>(home, out var building) && building.Kind.Home is { Comfort: > 0 and var comfort } && Storage.IsReady(world, home) && !world.Has<Household>(home)
            ? texts["home.saves", Name(world, texts, Comforts.HomePrice(world, Ownership.FirstCity, comfort))] : null;

    /// <summary>Why a home pays nothing, in few words and in one sentence. It is null when it can buy near it.</summary>
    public static (string Words, string More)? Far(World world, Texts texts, int home) =>
        CoinRules.Sells(world) && !Shops.HasNear(world, new(home)) ? (texts["home.no-shop"], texts["home.no-shop.help", Shops.Near]) : null;

    /// <summary>What the people of a place cost yesterday, and for a place that sells also what families paid there. It is null before the first pay.</summary>
    public static CoinCount? Place(World world, Texts texts, Entity place, bool isFar = false)
    {
        if (!HasCoins(world) || Shops.Jobs(world, place) == 0 || !Storage.IsReady(world, place))
        {
            return null;
        }
        var day = Till.Yesterday(world, place);
        if (Shops.Sells(world, place))
        {
            return new(Signed(Whole(day.Sold) - Whole(day.Cost)), Day(day.Sold, day.Cost), texts["till.sold", Whole(day.Sold), Whole(day.Cost), Signed(Whole(day.Sold) - Whole(day.Cost))]);
        }
        var lines = texts["till.cost", Name(world, texts, day.Cost)];
        if (day.Units > 0 && MadeIn(world, place) is var good and not Good.None)
        {
            // One loaf costs less than a coin, so the panel says what ten of them cost.
            var some = day.Cost / day.Units >= CoinRules.Hundred ? 1 : 10;
            var isDear = isFar && good == Good.Wood && day.Cost / day.Units >= DearLog * CoinRules.Hundred;
            lines += $"\n{texts[isDear ? "till.piece.far" : "till.piece", texts[$"units.{good}", some], Name(world, texts, day.Cost * some / day.Units)]}";
        }
        return new(Signed(-Whole(day.Cost)), "", lines);
    }

    /// <summary>What a place that only makes and brings paid yesterday, such as "Paid yesterday: 14". It is null for a place that sells, which has a count of its own.</summary>
    public static (string Words, string More)? Yesterday(World world, Texts texts, Entity place, bool isFar = false) =>
        Shops.Sells(world, place) || Place(world, texts, place, isFar) is not { } count ? null
        : (texts["pay.yesterday", Whole(Till.Yesterday(world, place).Cost)], count.More);

    /// <summary>Why a place that sells is closed now, in few words and in one sentence, or null.</summary>
    public static (string Words, string More)? Closed(World world, Texts texts, Entity place) =>
        CoinRules.Of(world) is not null && Shops.Sells(world, place) && !Shops.IsOpen(world, place) ? (texts["shop.closed"], texts["shop.closed.help"]) : null;

    /// <summary>The player opened this store for families. A click counts at once, also when its order still waits.</summary>
    public static bool SellsAt(World world, IEnumerable<Sim.Orders.Order> waiting, int store) =>
        waiting.OfType<Sim.Orders.SellHere>().LastOrDefault(order => order.Store == store)?.IsOn ?? world.Has<Selling>(new(store));

    /// <summary>What the work at this place pays.</summary>
    public static string Job(World world, Texts texts, Entity place) => !HasCoins(world) || !world.Has<Building>(place) ? "" : PayWords.Say(world, texts, place);

    /// <summary>What a family pays for one unit in this place, or nothing when nobody sells it to a family.</summary>
    public static string Price(World world, Texts texts, Good good, Entity place) =>
        !HasCoins(world) || PriceRules.Usual(good) == 0 ? "" : PriceRules.At(world, place, good, Ownership.FirstCity).Coins is var price && price == 0 ? texts["price.free"] : texts["good.price", Name(world, texts, price)];

    // Nothing came and nothing went, so there is nothing to say.
    private static string Day(long came, long went) => Whole(came) == 0 && Whole(went) == 0 ? "" : $"+{Whole(came)} −{Whole(went)}";

    private static string Signed(int coins) => coins < 0 ? $"−{-coins}" : $"{coins}";

    // A place with several goods has no single price of a piece.
    private static Good MadeIn(World world, Entity place) => world.Get<Building>(place).Kind is var kind && kind.Recipe is { Out: not Good.None and var made } ? made : kind.Gathers;
}
