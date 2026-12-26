using Terra.Sim.Core;

namespace Terra.Sim.Money;

/// <summary>What came in and went out in one day, in hundredths of a coin.</summary>
/// <param name="Made">The pay of who gathers, makes, teaches and sells.</param>
/// <param name="Carried">The pay of who carries goods.</param>
/// <param name="Built">The pay of all work for the sites: to carry, to build and to cut the trees.</param>
/// <param name="Food">What families paid for food.</param>
/// <param name="Fuel">What families paid for firewood.</param>
/// <param name="Given">The worth of the city bread: what families with an empty purse got for nothing.</param>
/// <param name="Struck">The new coins.</param>
/// <param name="Percent">The least part of the pay on this day.</param>
public sealed record CoinDay(long Made, long Carried, long Built, long Food, long Fuel, long Given, long Struck, int Percent = 100)
{
    public static CoinDay None { get; } = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>The normal pay of all this work, also when the chest gave less.</summary>
    public long Due { get; init; }

    public long Paid => Made + Carried + Built;

    public long Sold => Food + Fuel;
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
/// <param name="Percent">The part of the normal pay that all get now. It is less than 100 only while the chest is nearly empty.</param>
/// <param name="Number">The number of the day that <see cref="Today"/> counts.</param>
public sealed record Chest(int City, long Coins, long PaySince = -1, long SaleSince = -1, int Families = 0, int Percent = 100, long Number = 0)
{
    public CoinDay Today { get; init; } = CoinDay.None;

    public CoinDay Yesterday { get; init; } = CoinDay.None;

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
/// <param name="Given">What the city gave it for nothing, because the purse was empty.</param>
public sealed record PurseDay(long Earned, long Spent, long Given)
{
    public static PurseDay None { get; } = new(0, 0, 0);

    public long Saved => Earned - Spent;
}

/// <summary>The coins of one family. It is a component of the head of the family, and all its people share it.</summary>
public sealed record Purse(long Coins, long Number, PurseDay Today, PurseDay Before)
{
    /// <summary>The last whole day, also when nothing happened since.</summary>
    public PurseDay Yesterday(long now) => Days.Of(now) == Number ? Before : Days.Of(now) == Number + 1 ? Today : PurseDay.None;

    /// <summary>What happened since this sunrise.</summary>
    public PurseDay Now(long now) => Days.Of(now) == Number ? Today : PurseDay.None;

    internal Purse At(long now) => Days.Of(now) == Number ? this : new(Coins, Days.Of(now), PurseDay.None, Yesterday(now));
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

/// <summary>The work of a person for the city that nobody paid yet.</summary>
/// <param name="Kind">The kind of work.</param>
/// <param name="To">The thing of the errand.</param>
/// <param name="Site">The site that it is for, or 0.</param>
/// <param name="Since">The tick when it began, or when the last pay came.</param>
public sealed record Stint(Work.ErrandKind Kind, int To, int Site, long Since)
{
    /// <summary>The site had the sign "First" when this work began, so it pays more.</summary>
    public bool IsFirst { get; init; }
}

/// <summary>The last coins of a person, for the screen: the pay, or less than zero for what the person put on a table. It is zero for goods that
/// an empty purse could not pay.</summary>
public sealed record Pay(long At, long Coins);

/// <summary>The places near a home that sell to families, the nearest first, or 0. The way there is short.</summary>
/// <param name="Asked">The tick of the look.</param>
public sealed record NearShops(int First, int Second, int Third, long Asked);

/// <summary>The player opened this store for families.</summary>
public sealed record Selling;

internal static class Days
{
    public static long Of(long tick) => tick / Calendar.TicksPerDay;
}
