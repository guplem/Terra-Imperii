using Terra.Play.Cities;
using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Terra.Sim.Orders;

namespace Terra.Play.Money;

/// <summary>The way of the coins yesterday, in whole coins: chest, work, homes, market, chest.</summary>
/// <param name="Chest">What lies in the chest now.</param>
/// <param name="Homes">What lies in all purses now.</param>
/// <param name="Pay">From the chest to the people, for work and for a feast.</param>
/// <param name="Sales">From the homes to the market, and from there to the chest.</param>
/// <param name="Tax">From the homes straight to the chest.</param>
/// <param name="Struck">New coins. They are no income.</param>
public sealed record CoinRing(int Chest, int Homes, int Pay, int Sales, int Tax, int Struck);

/// <summary>The control of the tax.</summary>
/// <param name="Name">What it changes.</param>
/// <param name="Steps">The word of each step: a share of the savings.</param>
/// <param name="Chosen">The step that is on.</param>
public sealed record TaxRow(string Name, IReadOnlyList<string> Steps, int Chosen);

/// <summary>What the families paid yesterday, for the food, the firewood and the comforts.</summary>
/// <param name="Words">All of it, or nothing when nobody paid.</param>
/// <param name="More">Each of the three.</param>
public sealed record SaleRow(string Words, string More);

/// <summary>A place that sells, with its last day.</summary>
public sealed record ShopRow(int Place, string Name, CoinCount Coins, bool IsClosed);

/// <summary>The homes that cannot buy.</summary>
/// <param name="Homes">Their numbers.</param>
/// <param name="Words">How many they are, or nothing.</param>
/// <param name="More">What helps them.</param>
/// <param name="Store">The place near them that can help: one with no seller, or a store that can sell after one click. Or 0.</param>
public sealed record FarHomes(IReadOnlyList<int> Homes, string Words, string More, int Store);

/// <summary>The feast from the chest.</summary>
/// <param name="Why">Why there can be none now.</param>
/// <param name="IsOn">The player asked for it, and it did not end yet.</param>
/// <param name="More">What it costs and gives, and why it cannot be now.</param>
public sealed record FeastOffer(Refusal Why, bool IsOn, string More);

/// <summary>Everything on the page of the chest. Who reads only the first line knows if something is wrong.</summary>
/// <param name="Now">The chest lasts, or not.</param>
/// <param name="Prices">The price of each good in the city.</param>
/// <param name="Sale">What the sale of yesterday brought.</param>
/// <param name="Tax">The tax.</param>
/// <param name="Outlook">How the money stands in one year.</param>
/// <param name="Slow">Why a choice shows its result so late.</param>
/// <param name="Elsewhere">What families paid outside the places of the list, or nothing.</param>
/// <param name="More">Lines behind the arrow: where the coins go, and the new coins.</param>
public sealed record CoinSheet(
    CoinRing Ring, PageNow Now, IReadOnlyList<PriceRow> Prices, SaleRow Sale, TaxRow Tax, string Outlook, string Slow, FarHomes Far, FeastOffer Feast,
    IReadOnlyList<ShopRow> Shops, string Elsewhere, IReadOnlyList<string> More)
{
    // In one year, a smaller change of the chest is no change, in percent.
    private const int Steady = 5;
    private const int Fast = 33;

    /// <param name="world">The world.</param>
    /// <param name="texts">The words.</param>
    /// <param name="waiting">The orders of the player that the rules did not do yet. Each of them counts at once.</param>
    public static CoinSheet Of(World world, Texts texts, IReadOnlyList<Order> waiting)
    {
        texts = CoinWords.Own(world, texts);
        var chest = CoinRules.Of(world) ?? new Chest(Ownership.FirstCity, 0);
        var budget = BudgetOf(world, waiting);
        var outlook = CoinYear.Of(world).With(budget);
        var day = chest.Yesterday;
        return new(
            new(Whole(chest.Coins), Whole(Purses(world)), Whole(day.Paid + day.Feast), Whole(day.Sold), Whole(day.Tax), Whole(day.Struck)),
            State(world, texts, chest, outlook),
            PriceSheet.City(world, texts, waiting),
            SaleOf(world, texts, day),
            new(texts["budget.Tax"], [.. Budget.Taxes.Select((percent, step) => step == 0 ? texts["budget.none"] : $"{percent} %")], budget.Tax),
            outlook is null ? texts["budget.unknown"] : texts["budget.year", outlook.Left, outlook.Families, CoinWords.Name(world, texts, outlook.Chest)],
            texts["budget.slow"],
            FarOf(world, texts),
            FeastOf(world, texts, chest, waiting.OfType<HoldFeast>().Any()),
            [.. ShopsOf(world, texts)],
            ElsewhereOf(world, texts, chest),
            [.. Rest(world, texts, chest)]);
    }

    /// <summary>What the player chose, also when the order still waits.</summary>
    public static Budget BudgetOf(World world, IEnumerable<Order> waiting) => waiting.Aggregate(CoinRules.BudgetOf(world), (budget, order) => order switch
    {
        ChooseTax tax => budget with { Tax = tax.Step },
        ChoosePrice price => budget.With(price.Good, price.Coins),
        _ => budget,
    });

    /// <summary>What a step of the tax does, and how the city stands with it after four days. The page asks only for the step below the mouse.</summary>
    public static string TaxMore(World world, Texts texts, IReadOnlyList<Order> waiting, int step)
    {
        texts = CoinWords.Own(world, texts);
        var budget = BudgetOf(world, waiting);
        var year = CoinYear.Of(world);
        var next = budget with { Tax = step };
        var (now, then) = (year.With(budget), year.With(next));
        var meaning = step == 0 ? texts["budget.Tax.none"]
            : texts["budget.Tax.of", next.TaxPercent, CoinWords.Name(world, texts, then?.Tax ?? Purses(world) * next.TaxPercent / 100)];
        if (now is null || then is null)
        {
            return $"{meaning}\n{texts["budget.unknown"]}";
        }
        var result = PriceSheet.Result(world, texts, now, then);
        return string.Join('\n', [meaning, texts["budget.families", then.Left, then.Families] + Change(then.Left - now.Left), .. budget.Tax == step ? result.SkipLast(1) : result]);
    }

    private static int Whole(long hundredths) => CoinWords.Whole(hundredths);

    private static long Purses(World world) => CoinRules.All(world) - (CoinRules.Of(world)?.Coins ?? 0);

    internal static string Change(int more) => more == 0 ? "" : $" ({(more > 0 ? "+" : "−")}{Math.Abs(more)})";

    private static SaleRow SaleOf(World world, Texts texts, CoinDay day) => Whole(day.Sold) == 0 ? new("", "")
        : new(texts["sale.day", CoinWords.Name(world, texts, day.Sold)], texts["sale.day.more", Whole(day.Food), Whole(day.Fuel), Whole(day.Comfort)]);

    private static PageNow State(World world, Texts texts, Chest chest, CoinOutlook? outlook)
    {
        var reasons = CoinReasons.Say(world, texts);
        if (chest.Percent < 100)
        {
            return new(texts["budget.less", chest.Percent], Level.Bad, $"{texts["chest.less", chest.Percent]} {texts["budget.safe"]} {texts["budget.help"]} {reasons}".Trim());
        }
        if (!CoinRules.Sells(world))
        {
            return new(texts["budget.soon"], Level.Good, texts["chest.sale-soon"]);
        }
        if (outlook is null)
        {
            return new(texts["budget.begins"], Level.Good, texts["budget.unknown"]);
        }
        var change = (outlook.Chest - chest.Coins) * 100 / Math.Max(1, chest.Coins);
        return outlook.RunsDry ? new(texts["budget.ends"], Level.Low, $"{texts["budget.ends.help"]} {texts["budget.help"]} {reasons}".Trim())
            : change <= -Steady ? new(texts[change <= -Fast ? "budget.falls.fast" : "budget.falls"], Level.Good, $"{texts[outlook.ShortIn > 0 ? "budget.short" : "budget.falls.help"]} {reasons}".Trim())
            : new(texts[change >= Steady ? "budget.grows" : "budget.steady"], Level.Good, texts[outlook.ShortIn > 0 ? "budget.short" : change >= Steady ? "budget.grows.help" : "budget.steady.help"]);
    }

    private static FarHomes FarOf(World world, Texts texts)
    {
        int[] homes = CoinRules.Sells(world) ? [.. world.Ours<Household>().Select(item => item.Entity).Where(home => !Sim.Money.Shops.HasNear(world, home)).Select(home => home.Id)] : [];
        if (homes.Length == 0)
        {
            return new(homes, "", "", 0);
        }
        var help = texts["home.no-shop.help", Sim.Money.Shops.Near];
        var closed = homes.SelectMany(home => world.TryGet<NearShops>(new(home), out var near) ? (int[])[near.First, near.Second, near.Third] : [])
            .Where(shop => shop != 0 && Sim.Money.Shops.Sells(world, new(shop))).GroupBy(shop => shop)
            .Select(shop => (Id: shop.Key, Homes: shop.Count())).OrderByDescending(item => item.Homes).ThenBy(item => item.Id).FirstOrDefault();

        // A real way is longer than the straight line, so a store at the edge would help nobody.
        var places = homes.Select(home => world.Get<Position>(new(home))).ToArray();
        int Helped(Entity store) => places.Count(home => Metres(home, world.Get<Position>(store)) <= Sim.Money.Shops.Near * 2 / 3);
        var store = world.Ours<Building>().Select(item => item.Entity)
            .Where(place => Sim.Money.Shops.CanChoose(world, place) && !Sim.Money.Shops.Sells(world, place))
            .Select(place => (place.Id, Homes: Helped(place))).Where(item => item.Homes > 0).OrderByDescending(item => item.Homes).ThenBy(item => item.Id).FirstOrDefault();

        // The way out that helps most homes. A seller costs least, but one for a few homes would hide what the others need.
        if (closed.Homes > 0 && closed.Homes >= store.Homes && closed.Homes * 2 >= homes.Length)
        {
            return new(homes, texts["budget.far", homes.Length], $"{help} {texts["budget.far.seller"]}", closed.Id);
        }
        return new(homes, texts["budget.far", homes.Length], $"{help} {texts[store.Homes > 0 ? "budget.far.store" : "budget.far.market"]}", store.Id);
    }

    private static int Metres(Position from, Position to) => (int)(Math.Sqrt(Math.Pow(from.X - to.X, 2) + Math.Pow(from.Z - to.Z, 2)) / 1000);

    private static FeastOffer FeastOf(World world, Texts texts, Chest chest, bool isAsked)
    {
        var why = CityFeast.Check(world);
        var isOn = isAsked || CityFeast.Next(world) is not null || CityFeast.IsNow(world);
        var help = texts["feast.help", CoinWords.Name(world, texts, CityFeast.ForFamily * CoinRules.Hundred), CoinWords.Name(world, texts, CityFeast.Cost(world))];
        return new(why, isOn, CityFeast.IsNow(world) ? texts["feast.now"] : isOn ? texts["feast.comes", CityWords.Day(texts, CityFeast.Next(world) ?? world.Now)] : why switch
        {
            Refusal.None => help,
            Refusal.NotEnoughCoins => $"{help}\n{texts["feast.needs", CoinWords.Name(world, texts, CityFeast.Wanted(world)), Whole(chest.Coins)]}",
            Refusal.WrongPlace => $"{help}\n{texts["chest.sale-soon"]}",
            _ => $"{help}\n{texts[$"refusal.{why}"]}",
        });
    }

    private static IEnumerable<ShopRow> ShopsOf(World world, Texts texts) =>
        from place in Sim.Money.Shops.All(world, Ownership.FirstCity)
        let coins = CoinWords.Place(world, texts, place)
        where coins is not null
        select new ShopRow(place.Id, BuildingWords.Name(world, texts, world.Get<Building>(place)), coins, !Sim.Money.Shops.IsOpen(world, place));

    // The city carries much of it to the homes, so the list of the places shows only a part of all sales.
    private static string ElsewhereOf(World world, Texts texts, Chest chest)
    {
        var atShops = Sim.Money.Shops.All(world, Ownership.FirstCity).Sum(place => Till.Yesterday(world, place).Sold);
        return chest.Yesterday.Sold - atShops is >= CoinRules.Hundred and var rest ? texts["budget.doors", CoinWords.Name(world, texts, rest)] : "";
    }

    private static IEnumerable<string> Rest(World world, Texts texts, Chest chest)
    {
        if (chest.Percent > 100 && CoinWords.PartOfPay(texts, chest.Percent) is { } part)
        {
            yield return part;
        }
        foreach (var reason in CoinReasons.Of(world))
        {
            yield return CoinReasons.Say(world, texts, reason);
        }
        if (world.Ours<Purse>().Count(item => item.Component.Yesterday(world.Now).Given > 0) is > 0 and var fed)
        {
            yield return texts["drain.Fed.families", fed];
        }
        if (chest.Past.Items.TakeLast(Budget.Days).Sum(day => day.Struck) is > 0 and var struck)
        {
            yield return texts["budget.struck", CoinWords.Name(world, texts, struck)];
        }
    }
}
