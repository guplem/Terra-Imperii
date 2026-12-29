using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>How a work is paid.</summary>
public enum PayWay : byte
{
    /// <summary>For each thing that a person brings, makes or builds.</summary>
    Thing,

    /// <summary>For the time, with the walk in it.</summary>
    Day,
}

/// <summary>The kinds of work that have a pay of their own.</summary>
public enum PaidWork : byte
{
    /// <summary>The work of one type of building.</summary>
    Place,

    /// <summary>To build and to take down.</summary>
    Site,

    /// <summary>Soldiers on duty and messengers.</summary>
    Service,
}

/// <summary>The numbers of one pay, in whole coins.</summary>
/// <param name="Way">For each thing, or for the day.</param>
/// <param name="Coins">For the units of <see cref="PayKind"/>, or for a full day of work.</param>
/// <param name="Bring">To bring one full load of materials. With pay for the day it counts nothing, because the time has it.</param>
public sealed record PayRate(PayWay Way, int Coins, int Bring);

/// <summary>What the player chose for a kind of work in the whole city. It is its own entity. Without one, the city pays the usual number.</summary>
public sealed record PayBase(PaidWork Work, BuildingType Type, PayRate Rate);

/// <summary>What the player chose for one place. Without it, the place follows the city.</summary>
/// <param name="Rate">The numbers.</param>
/// <param name="IsSite">They are for the people who build here, and not for those who work here later.</param>
public sealed record OwnPay(PayRate Rate, bool IsSite);

/// <summary>What the pay of a kind of work counts, and its usual numbers. A usual worker earns about the same with both ways.</summary>
/// <param name="units">The coins are for so many units of the product. It is 0 when nobody can count the work.</param>
/// <param name="coins">The usual coins for these units.</param>
public sealed class PayKind(int units, int coins)
{
    /// <summary>Nobody can count this work, such as to sell and to defend.</summary>
    public static PayKind ForTime { get; } = new(0, 0) { First = PayWay.Day };

    /// <summary>The usual pay for a full load of materials.</summary>
    public int Bring { get; init; }

    /// <summary>The way at the start.</summary>
    public PayWay First { get; init; }

    public int Units => units;

    public int Coins => coins;

    /// <summary>The people here only bring, as in a store.</summary>
    public bool IsOnlyToBring => units == 0 && First == PayWay.Thing;

    /// <summary>The player can choose between the thing and the day.</summary>
    public bool HasBothWays => units > 0 || IsOnlyToBring;

    /// <summary>The units are full loads, because the people bring many kinds of goods.</summary>
    public bool IsForLoads { get; init; }

    /// <summary>The part of the coins that comes with the seed, in percent. Else a farmer gets a pay only in the summer.</summary>
    public int ForSeed { get; init; }

    public PayRate Usual => UsualFor(First);

    public PayRate UsualFor(PayWay way) => way == PayWay.Day ? new(way, CoinRules.DayPay, 0) : new(way, coins, Bring);
}

/// <summary>What the city pays for which work. The rules, the panels and the forecast all ask here.</summary>
public static class PayRules
{
    /// <summary>The highest pay of a day.</summary>
    public const int MostForDay = 200;

    /// <summary>The highest number is so many times the usual one.</summary>
    private const int MostTimes = 5;

    /// <summary>A number that begins with 0 still can grow to this.</summary>
    private const int LeastMost = 20;

    /// <summary>One unit of a site is an hour of work in its plan.</summary>
    public const int WorkInHour = Calendar.TicksPerDay / 24 * 100;

    /// <summary>A bad walk leaves at least this part of the day, in percent.</summary>
    private const int LeastDay = 20;

    /// <summary>Two places that differ by less coins in a day are the same for a person.</summary>
    private const int Same = 5;

    private static readonly PayKind Sites = new(5, 25) { Bring = 5 };

    public static PayKind KindOf(PaidWork work, BuildingType type) => work switch
    {
        PaidWork.Site => Sites,
        PaidWork.Service => PayKind.ForTime,
        _ => BuildingKinds.Shared(type).Pay,
    };

    /// <summary>What this place pays for: its own work, or to build it and to take it down.</summary>
    public static (PaidWork Work, BuildingType Type) WorkOf(World world, Entity place) =>
        world.TryGet<Building>(place, out var building) && !Crews.IsSite(world, place) ? (PaidWork.Place, building.Type) : (world.Has<Building>(place) ? PaidWork.Site : PaidWork.Service, default);

    public static PayKind KindOf(World world, Entity place) => WorkOf(world, place) is var (work, type) ? KindOf(work, type) : PayKind.ForTime;

    /// <summary>The numbers of the whole city.</summary>
    public static PayRate Base(World world, int city, PaidWork work, BuildingType type = default)
    {
        foreach (var (_, item) in Ownership.All<PayBase>(world, city))
        {
            if (item.Work == work && (work != PaidWork.Place || item.Type == type))
            {
                return item.Rate;
            }
        }
        return KindOf(work, type).Usual;
    }

    /// <summary>The numbers of this place. With no place, they are those of a soldier.</summary>
    public static PayRate Of(World world, Entity place, int city) =>
        IsOwn(world, place) ? world.Get<OwnPay>(place).Rate : WorkOf(world, place) is var (work, type) ? Base(world, city, work, type) : PayKind.ForTime.Usual;

    /// <summary>The player chose a pay for this place alone.</summary>
    public static bool IsOwn(World world, Entity place) => world.TryGet<OwnPay>(place, out var own) && own.IsSite == Crews.IsSite(world, place);

    /// <summary>The highest number that the player can choose.</summary>
    public static int MostCoins(PayKind kind, PayWay way) => way == PayWay.Day ? MostForDay : Math.Max(LeastMost, kind.Coins * MostTimes);

    public static int MostToBring(PayKind kind) => Math.Max(LeastMost, kind.Bring * MostTimes);

    /// <summary>The other way with the same worth: a usual worker earns as much as before.</summary>
    public static PayRate Turn(PayKind kind, PayRate rate)
    {
        var way = rate.Way == PayWay.Day ? PayWay.Thing : PayWay.Day;
        var (from, to) = (kind.UsualFor(rate.Way), kind.UsualFor(way));
        int Now(int number) => (int)WholeRound((long)number * (rate.Coins + rate.Bring), from.Coins + from.Bring);
        return new(way, kind.IsOnlyToBring && way == PayWay.Thing ? 0 : Math.Min(Now(to.Coins), MostCoins(kind, way)), Math.Min(Now(to.Bring), MostToBring(kind)));
    }

    /// <summary>What a usual worker of this place earns in a full day, in coins. The walk to it and back costs a part of the day.</summary>
    /// <param name="world">The world.</param>
    /// <param name="place">The place.</param>
    /// <param name="city">The city that pays.</param>
    /// <param name="with">Other numbers than those of now.</param>
    public static int InADay(World world, Entity place, int city, PayRate? with = null)
    {
        var (kind, rate) = (KindOf(world, place), with ?? Of(world, place, city));
        var usual = kind.UsualFor(rate.Way);
        long coins = rate.Way == PayWay.Day ? rate.Coins
            : kind.IsOnlyToBring ? (long)CoinRules.DayPay * rate.Bring / usual.Bring
            : (long)CoinRules.DayPay * (rate.Coins + rate.Bring) / (usual.Coins + usual.Bring);
        if (rate.Way == PayWay.Thing && world.TryGet<Building>(place, out var building))
        {
            // Who is paid for the day gets the walk paid too.
            coins = coins * Math.Max(LeastDay, 100 - WayPart(world, place, city)) / 100;
            coins = coins * LandGifts.Percent(world, building) / 100;
        }
        return (int)coins;
    }

    /// <summary>The part of a full day that somebody walks from the nearest home to this place and back, two times, in percent.</summary>
    public static int WayPart(World world, Entity place, int city)
    {
        var at = world.Get<Building>(place).Middle;
        var least = long.MaxValue;
        foreach (var (_, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Home is not null)
            {
                least = Math.Min(least, Apart(building.Middle, at));
            }
        }
        least = least == long.MaxValue ? Apart(Ownership.Middle(world, city), at) : least;
        return Part(least);
    }

    /// <summary>The same from the home of this person.</summary>
    public static int WayPart(World world, Entity person, Entity place) =>
        world.TryGet<Homes.Resident>(person, out var resident) && world.TryGet<Building>(new(resident.Home), out var home)
            ? Part(Apart(home.Middle, world.Get<Building>(place).Middle)) : 0;

    private static int Part(long apart) => (int)Math.Min(100, apart / Citizens.Body.UsualPace * 4 * 100 / CoinRules.FullDay);

    private static long Apart(Position a, Position b) => Math.Abs((long)a.X - b.X) + Math.Abs((long)a.Z - b.Z);

    /// <summary>The order of two places for somebody who looks for work. Nearly the same pay is the same.</summary>
    internal static int Rank(World world, Entity place, int city) => CoinRules.Pays(world, city) ? InADay(world, place, city) / Same : 0;

    internal static bool IsWell(PaidWork work, BuildingType type, PayRate rate) => Fits(KindOf(work, type), rate) && rate.Way == KindOf(work, type).First;

    private static bool Fits(PayKind kind, PayRate rate) =>
        (rate.Way == kind.First || kind.HasBothWays) && rate.Coins >= 0 && rate.Coins <= (rate.Way == PayWay.Thing && kind.IsOnlyToBring ? 0 : MostCoins(kind, rate.Way))
        && rate.Bring >= 0 && rate.Bring <= (rate.Way == PayWay.Day ? 0 : MostToBring(kind));

    internal static Refusal Choose(World world, int city, PaidWork work, BuildingType type, PayRate rate)
    {
        if (!CoinRules.Pays(world, city))
        {
            return Refusal.WrongPlace;
        }
        foreach (var (entity, item) in Ownership.All<PayBase>(world, city))
        {
            if (item.Work == work && item.Type == type)
            {
                world.Destroy(entity);
            }
        }
        if (rate != KindOf(work, type).Usual)
        {
            var entity = world.Create();
            world.Set(entity, new PayBase(work, type, rate));
            Ownership.Give(world, entity, city);
        }
        return Refusal.None;
    }

    /// <summary>Gives one place its own numbers, or the numbers of the city back.</summary>
    internal static Refusal ChooseOwn(World world, int city, Entity place, PayRate? rate)
    {
        if (!world.Has<Building>(place))
        {
            return Refusal.Gone;
        }
        var isSite = Crews.IsSite(world, place);
        if (!CoinRules.Pays(world, city) || (!isSite && Shops.Jobs(world, place) == 0) || (rate is not null && !Fits(KindOf(world, place), rate)))
        {
            return Refusal.WrongPlace;
        }
        if (rate is null)
        {
            world.Remove<OwnPay>(place);
        }
        else
        {
            world.Set(place, new OwnPay(rate, isSite));
        }
        return Refusal.None;
    }

    private static long WholeRound(long number, long by) => by == 0 ? number : (number + (by / 2)) / by;
}
