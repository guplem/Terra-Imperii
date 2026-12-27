using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Moods;
using Terra.Sim.Pastimes;

namespace Terra.Sim.Money;

/// <summary>
/// A feast from a full chest. Each family cooks something for it, and the chest pays this work. In the evening, people go to
/// the market. Who was there remembers it for some days, as each visit.
/// </summary>
public static class CityFeast
{
    /// <summary>The pay of a family for what it prepares, in coins. It is half a day of work.</summary>
    public const int ForFamily = CoinRules.DayPay / 2;

    /// <summary>After the feast, the chest still pays the work of so many days.</summary>
    private const int DaysLeft = 2;

    /// <summary>The families need so long to cook.</summary>
    private const int Cooking = Calendar.TicksPerDay / 4;

    /// <summary>The market is open for the feast until the last people come.</summary>
    private const int Evening = Calendar.TicksPerDay / 6;

    /// <summary>What a visit at the feast adds to the mood. It fades as the joy of a market does.</summary>
    internal static Pastime Joy { get; } = new(Buildings.Role.Market, Actions.Deed.Browse, 0) { Joy = 8, Cause = MoodCause.Feast, FarCause = MoodCause.Feast };

    public static long Cost(World world, int city = Ownership.FirstCity) => (long)Families(world, city).Count * ForFamily * CoinRules.Hundred;

    /// <summary>What must lie in the chest before a feast.</summary>
    public static long Wanted(World world, int city = Ownership.FirstCity) =>
        Cost(world, city) + ((CoinRules.Of(world, city)?.Yesterday.Due ?? 0) * DaysLeft);

    /// <summary>Why there can be no feast now, or none.</summary>
    public static Refusal Check(World world, int city = Ownership.FirstCity) =>
        CoinRules.Of(world, city) is not { SaleSince: >= 0 } chest || !CoinRules.Sells(world, city) ? Refusal.WrongPlace
        : !Shops.All(world, city).Any(place => Shops.IsCounter(world, place) && Shops.IsOpen(world, place)) ? Refusal.NoOpenMarket
        : chest.FeastAt >= 0 && world.Now < chest.FeastAt + Calendar.TicksPerYear ? Refusal.TooSoon
        : chest.Coins < Wanted(world, city) || Cost(world, city) == 0 ? Refusal.NotEnoughCoins
        : Refusal.None;

    /// <summary>The feast is on now.</summary>
    public static bool IsNow(World world, int city = Ownership.FirstCity) =>
        CoinRules.Of(world, city) is { FeastAt: >= 0 and var at } && world.Now >= at && world.Now < at + Evening;

    /// <summary>The evening of a feast that did not begin yet, or null.</summary>
    public static long? Next(World world, int city = Ownership.FirstCity) =>
        CoinRules.Of(world, city) is { FeastAt: >= 0 and var at } && world.Now < at ? at : null;

    /// <summary>This person was not at the feast of this evening yet.</summary>
    internal static bool Calls(World world, Entity person) => IsNow(world, Ownership.Of(world, person))
        && !(Joys.Of(world, person, MoodCause.Feast) is { } joy && joy.At >= CoinRules.Of(world, Ownership.Of(world, person))!.FeastAt);

    internal static Refusal Hold(World world, int city)
    {
        var refusal = Check(world, city);
        if (refusal != Refusal.None)
        {
            return refusal;
        }
        var families = Families(world, city);
        long paid = 0;
        foreach (var head in families)
        {
            Purses.Earn(world, head, ForFamily * CoinRules.Hundred, 0);
            paid += ForFamily * CoinRules.Hundred;
        }
        CoinRules.Change(world, city, chest => chest with
        {
            Coins = chest.Coins - paid,
            FeastAt = Date(world.Now),
            Today = chest.Today with { Feast = chest.Today.Feast + paid },
        });
        return Refusal.None;
    }

    // In winter, nobody goes out in the evening.
    private static long Date(long now)
    {
        var at = (now / Calendar.TicksPerDay * Calendar.TicksPerDay) + Clock.NightStart;
        while (at < now + Cooking || Clock.IsWinter(at))
        {
            at += Calendar.TicksPerDay;
        }
        return at;
    }

    private static List<Entity> Families(World world, int city) =>
        [.. Ownership.All<Purse>(world, city).Where(item => !world.Has<Leaving>(item.Entity)).Select(item => item.Entity)];
}
