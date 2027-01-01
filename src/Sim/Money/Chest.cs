using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Money;

/// <summary>What came in and went out in one day, in hundredths of a coin.</summary>
/// <param name="Made">The pay of who gathers, makes, teaches and sells.</param>
/// <param name="Carried">The pay of who carries goods.</param>
/// <param name="Built">The pay of all work for the sites: to carry, to build and to cut the trees.</param>
/// <param name="Food">What families paid for food.</param>
/// <param name="Fuel">What families paid for firewood.</param>
/// <param name="Given">The worth of what families that cannot pay got for nothing.</param>
/// <param name="Struck">The new coins.</param>
/// <param name="Percent">The least part of the pay on this day.</param>
public sealed record CoinDay(long Made, long Carried, long Built, long Food, long Fuel, long Given, long Struck, int Percent = 100)
{
    public static CoinDay None { get; } = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>The full pay of all this work, also when the chest gave less.</summary>
    public long Due { get; init; }

    /// <summary>What families paid for comforts, such as a pot.</summary>
    public long Comfort { get; init; }

    /// <summary>What came from the savings in the evening.</summary>
    public long Tax { get; init; }

    /// <summary>What the chest gave for a feast.</summary>
    public long Feast { get; init; }

    /// <summary>What lay in the chest at the end of the day.</summary>
    public long Chest { get; init; }

    /// <summary>What lay in all purses at the end of the day.</summary>
    public long Purses { get; init; }

    public long Paid => Made + Carried + Built;

    public long Sold => Food + Fuel + Comfort;
}

/// <summary>The last days of the chest, the oldest first. The list has a text of its own, so that the state hash sees it.</summary>
public sealed class CoinDays(IEnumerable<CoinDay> items)
{
    /// <summary>32 days.</summary>
    public const int Most = 8 * Budget.Days;

    // An array, because a save can keep it.
    private readonly CoinDay[] _items = [.. items];

    public static CoinDays None { get; } = new([]);

    public IReadOnlyList<CoinDay> Items => _items;

    internal CoinDays With(CoinDay day) => new(_items.Append(day).TakeLast(Most));

    public override string ToString() => string.Join(' ', Items);
}

/// <summary>
/// The one chest of a city. It pays for the work, and the coins of each sale go back to it. It is a component of its own
/// entity, and a city without it plays as before coins. All coins are hundredths, in whole numbers.
/// </summary>
/// <param name="City">The number of the city.</param>
/// <param name="Coins">What lies in it.</param>
/// <param name="PaySince">The tick of the first pay, or -1 before the first market.</param>
/// <param name="SaleSince">The tick when families begin to pay, or -1.</param>
/// <param name="Families">The families for whom the city struck coins the last time.</param>
/// <param name="Percent">The part of the normal pay that all get now. A nearly empty chest gives less than 100, and a very full one more.</param>
/// <param name="Number">The number of the day that <see cref="Today"/> counts.</param>
public sealed record Chest(int City, long Coins, long PaySince = -1, long SaleSince = -1, int Families = 0, int Percent = 100, long Number = 0)
{
    public CoinDay Today { get; init; } = CoinDay.None;

    public CoinDay Yesterday { get; init; } = CoinDay.None;

    /// <summary>The whole days since the first pay. The last one is <see cref="Yesterday"/>.</summary>
    public CoinDays Past { get; init; } = CoinDays.None;

    /// <summary>What the player chose.</summary>
    public Budget Budget { get; init; } = Budget.Normal;

    /// <summary>The evening of the last or the next feast, or -1.</summary>
    public long FeastAt { get; init; } = -1;

    /// <summary>In so many days all earn less, when the next four days are like the last ones. It is 0 when the coins last longer.</summary>
    public int ShortIn { get; init; }

    /// <summary>All coins that the city ever struck.</summary>
    public long Struck { get; init; }

    /// <summary>What families took with them when they went away.</summary>
    public long Gone { get; init; }

    /// <summary>The places that sell, as one number. When it changes, each home looks again for the nearest ones.</summary>
    public long Shops { get; init; }

    /// <summary>The tick of the last such change.</summary>
    public long ShopsSince { get; init; }
}

/// <summary>What one family earned and spent in one day.</summary>
/// <param name="Earned">The pay of all its people.</param>
/// <param name="Spent">What it paid in the stores.</param>
/// <param name="Given">What the city gave it for nothing, because the purse could not pay.</param>
public sealed record PurseDay(long Earned, long Spent, long Given)
{
    public static PurseDay None { get; } = new(0, 0, 0);

    /// <summary>The full pay for the work of this day, also when the chest gave less. The forecast plays the day again.</summary>
    public long Work { get; init; }

    /// <summary>The pay for the same work with the usual numbers.</summary>
    public long Usual { get; init; }

    /// <summary>What the food of this day costs at the normal price, paid or not.</summary>
    public long Food { get; init; }

    /// <summary>The same for the firewood.</summary>
    public long Fuel { get; init; }

    /// <summary>The same for the comforts.</summary>
    public long Comfort { get; init; }

    /// <summary>
    /// Of it, what came at the price of the city, for each good at the usual price. So the forecast can play the day again with other
    /// prices.
    /// </summary>
    public Amounts AtBase { get; init; } = Amounts.Empty;

    /// <summary>What the rest cost, for each good: it came from a store with its own price.</summary>
    public Amounts AtOwn { get; init; } = Amounts.Empty;

    /// <summary>What went to the city in the evening.</summary>
    public long Tax { get; init; }

    /// <summary>The usual price of all that the family took.</summary>
    public long AtUsual => Food + Fuel + Comfort;

    /// <summary>What the goods of this day cost with these prices of the city, paid or not.</summary>
    internal long Cost(Budget budget, PriceGroup? group = null)
    {
        var all = 0L;
        foreach (var good in PriceRules.Sold)
        {
            if ((AtBase[good] | AtOwn[good]) != 0 && (group is not { } only || PriceRules.GroupOf(good) == only))
            {
                all += AtOwn[good] + ((long)AtBase[good] * budget.Coins(good) / PriceRules.Usual(good));
            }
        }
        return all;
    }

    /// <summary>
    /// The same day without the comforts that these coins cannot pay. At the usual price and below it, the day stays as it was.
    /// </summary>
    internal PurseDay WithinMeans(Budget budget, long coins)
    {
        var dear = PriceRules.Sold.Where(good => AtBase[good] > 0 && PriceRules.GroupOf(good) == PriceGroup.Comfort && budget.Coins(good) > PriceRules.Usual(good)).ToArray();
        if (dear.Length == 0)
        {
            return this;
        }
        var (next, left) = (this, coins - Cost(budget) + dear.Sum(good => (long)AtBase[good] * budget.Coins(good) / PriceRules.Usual(good)));
        foreach (var good in dear)
        {
            // Two families of one home pay a pot together, so a part can be less than one unit.
            var units = Math.Max(1, AtBase[good] / (PriceRules.Usual(good) * CoinRules.Hundred));
            var each = Math.Max(1, (long)AtBase[good] * budget.Coins(good) / PriceRules.Usual(good) / units);
            var paid = Math.Clamp(left / each, 0, units);
            var gone = (int)(AtBase[good] * (units - paid) / units);
            left -= paid * each;
            next = next with { Comfort = next.Comfort - gone, AtBase = next.AtBase.With(good, -gone) };
        }
        return next;
    }

    public long Saved => Earned - Spent - Tax;

    /// <summary>The price of all that the family took from the stores that sell.</summary>
    public long Due => Spent + Given;

    /// <summary>Two families become one, or a person brings a part of the old one along.</summary>
    internal PurseDay Plus(PurseDay other, int parts) => new(Earned + (other.Earned / parts), Spent + (other.Spent / parts), Given + (other.Given / parts))
    {
        Work = Work + (other.Work / parts),
        Usual = Usual + (other.Usual / parts),
        Food = Food + (other.Food / parts),
        Fuel = Fuel + (other.Fuel / parts),
        Comfort = Comfort + (other.Comfort / parts),
        AtBase = AtBase.Plus(other.AtBase.Part(parts)),
        AtOwn = AtOwn.Plus(other.AtOwn.Part(parts)),
        Tax = Tax + (other.Tax / parts),
    };
}

/// <summary>The last whole days of a purse, the oldest first. The list has a text of its own, so that the state hash sees it.</summary>
public sealed class PurseDays(IEnumerable<PurseDay> items)
{
    // An array, because a save can keep it.
    private readonly PurseDay[] _items = [.. items];

    public static PurseDays None { get; } = new([]);

    public IReadOnlyList<PurseDay> Items => _items;

    // The last days of both are the same day.
    internal PurseDays Plus(PurseDays other, int parts)
    {
        var count = Math.Max(_items.Length, other._items.Length);
        return new(Enumerable.Range(0, count).Select(i => Day(this, i).Plus(Day(other, i), parts)));

        PurseDay Day(PurseDays days, int number) => number - count + days._items.Length is >= 0 and var at ? days._items[at] : PurseDay.None;
    }

    // After a gap, the days between were empty.
    internal PurseDays With(PurseDay day, long empty) =>
        new(_items.Append(day).Concat(Enumerable.Repeat(PurseDay.None, (int)Math.Min(empty, Budget.Days))).TakeLast(Budget.Days));

    public override string ToString() => string.Join(' ', Items);
}

/// <summary>The coins of one family. It is a component of the head of the family, and all its people share it.</summary>
public sealed record Purse(long Coins, long Number, PurseDay Today, PurseDay Before)
{
    /// <summary>The last whole day, also when nothing happened since.</summary>
    public PurseDay Yesterday(long now) => Days.Of(now) == Number ? Before : Days.Of(now) == Number + 1 ? Today : PurseDay.None;

    /// <summary>What happened since this sunrise.</summary>
    public PurseDay Now(long now) => Days.Of(now) == Number ? Today : PurseDay.None;

    /// <summary>The pay of four days does not cover the food and the firewood at the normal prices. A family with less days says nothing.</summary>
    public bool EarnsTooLittle => Past.Items.Count >= Budget.Days
        && Past.Items.TakeLast(Budget.Days).Sum(day => day.Earned) < Past.Items.TakeLast(Budget.Days).Sum(day => day.Food + day.Fuel);

    /// <summary>The last whole days, at most four.</summary>
    public PurseDays Past { get; init; } = PurseDays.None;

    internal Purse At(long now) => Days.Of(now) == Number ? this
        : new(Coins, Days.Of(now), PurseDay.None, Yesterday(now)) { Past = Past.With(Today, Days.Of(now) - Number - 1) };
}

/// <summary>What one place cost and sold in one day.</summary>
/// <param name="Cost">The pay of its people.</param>
/// <param name="Sold">What families paid there.</param>
/// <param name="Units">The units that its people made.</param>
public sealed record TillDay(long Cost, long Sold, int Units)
{
    public static TillDay None { get; } = new(0, 0, 0);
}

/// <summary>The two last days of a workplace or a store. A place has no money of its own: it only counts.</summary>
public sealed record Till(long Number, TillDay Today, TillDay Before)
{
    public static TillDay Yesterday(World world, Entity place) => !world.TryGet<Till>(place, out var till) ? TillDay.None
        : Days.Of(world.Now) == till.Number ? till.Before : Days.Of(world.Now) == till.Number + 1 ? till.Today : TillDay.None;

    public static TillDay Now(World world, Entity place) =>
        world.TryGet<Till>(place, out var till) && Days.Of(world.Now) == till.Number ? till.Today : TillDay.None;

    /// <summary>The people of the place made so many units, or brought them from the land.</summary>
    internal static void Make(World world, Entity place, int units)
    {
        if (units > 0 && CoinRules.Pays(world, Cities.Ownership.Of(world, place)))
        {
            Count(world, place, units: units);
        }
    }

    internal static void Count(World world, Entity place, long cost = 0, long sold = 0, int units = 0)
    {
        var now = Now(world, place);
        world.Set(place, new Till(Days.Of(world.Now), new(now.Cost + cost, now.Sold + sold, now.Units + units), Yesterday(world, place)));
    }
}

/// <summary>What the city paid for this site until now, in hundredths of a coin. The ready building keeps it as its true cost.</summary>
public sealed record SitePay(long Paid);

/// <summary>The city paid this person on that day to fetch a tool.</summary>
/// <param name="Number">The number of the day.</param>
public sealed record ToolPay(long Number);

/// <summary>The work of a person for the city that nobody paid yet.</summary>
/// <param name="Kind">The kind of work.</param>
/// <param name="To">The thing of the errand.</param>
/// <param name="Place">The place that pays, or 0 for a soldier and a messenger.</param>
/// <param name="Since">The tick when it began, or when the last pay came.</param>
/// <param name="Rate">The numbers when it began. A new choice of the player counts from the next task on.</param>
public sealed record Stint(Work.ErrandKind Kind, int To, int Place, long Since, PayRate Rate)
{
    /// <summary>What a pay for each thing gives until now, in <see cref="Wages.Grains"/>.</summary>
    public long Owed { get; init; }

    /// <summary>The same at the usual numbers.</summary>
    public long Usual { get; init; }

    public WorkPart Part { get; init; } = WorkPart.Gather;
}

/// <summary>What one person earned, in hundredths of a coin. The family has the coins.</summary>
/// <param name="Number">The number of the day.</param>
/// <param name="Today">On this day.</param>
/// <param name="Before">On the day before.</param>
public sealed record Income(long Number, long Today, long Before)
{
    /// <summary>What the person earned on the last whole day.</summary>
    public static long Yesterday(World world, Entity person) => !world.TryGet<Income>(person, out var income) ? 0
        : Days.Of(world.Now) == income.Number ? income.Before : Days.Of(world.Now) == income.Number + 1 ? income.Today : 0;

    internal static void Add(World world, Entity person, long coins)
    {
        var (day, before) = (Days.Of(world.Now), Yesterday(world, person));
        world.Set(person, new Income(day, (world.TryGet<Income>(person, out var income) && income.Number == day ? income.Today : 0) + coins, before));
    }
}

/// <summary>The last coins of a person, for the screen: the pay, or less than zero for what the person put on a table. It is zero for goods that
/// an empty purse could not pay.</summary>
public sealed record Pay(long At, long Coins);

/// <summary>The places near a home that sell to families, the nearest first, or 0. The way there is short.</summary>
/// <param name="Asked">The tick of the look.</param>
public sealed record NearShops(int First, int Second, int Third, long Asked)
{
    /// <summary>The cost of the way to the first one. A family compares it with the prices, so nobody searches a way again.</summary>
    public int FirstWay { get; init; }

    public int SecondWay { get; init; }

    public int ThirdWay { get; init; }
}

/// <summary>The player opened this store for families.</summary>
public sealed record Selling;

internal static class Days
{
    public static long Of(long tick) => tick / Calendar.TicksPerDay;
}
