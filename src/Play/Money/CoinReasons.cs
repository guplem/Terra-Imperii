using Terra.Play.Words;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Money;

namespace Terra.Play.Money;

/// <summary>Where the coins of the chest go and do not come back soon.</summary>
public enum Drain
{
    /// <summary>Families earn more than they spend, so the coins rest in their purses.</summary>
    Saved,

    /// <summary>A building sells nothing.</summary>
    Built,

    /// <summary>To carry goods costs coins, and a short way costs less.</summary>
    Carried,

    /// <summary>Homes with no store near get their food for nothing.</summary>
    Far,

    /// <summary>Families with an empty purse get their food for nothing.</summary>
    Fed,
}

/// <param name="Drain">The kind.</param>
/// <param name="Coins">The coins of a day, in hundredths.</param>
public sealed record CoinReason(Drain Drain, long Coins);

/// <summary>Why the chest falls. The notice and the page say the same.</summary>
public static class CoinReasons
{
    /// <summary>The largest first. The numbers are the mean of the last days, at most of a year.</summary>
    public static IReadOnlyList<CoinReason> Of(World world)
    {
        CoinDay[] days = [.. (CoinRules.Of(world)?.Past.Items ?? []).TakeLast(Calendar.DaysPerYear)];
        if (days.Length == 0)
        {
            return [];
        }
        long Mean(Func<CoinDay, long> value) => days.Sum(value) / days.Length;
        CoinReason[] all =
        [
            new(Drain.Saved, days.Length == 1 ? 0 : (days[^1].Purses - days[0].Purses) / (days.Length - 1)),
            new(Drain.Built, Mean(day => day.Built)),
            new(Drain.Carried, Mean(day => day.Carried)),
            new(Shops.FarHomes(world, Ownership.FirstCity) > 0 ? Drain.Far : Drain.Fed, Mean(day => day.Given)),
        ];
        return [.. all.Where(reason => reason.Coins >= CoinRules.Hundred).OrderByDescending(reason => reason.Coins)];
    }

    /// <summary>The two largest reasons in one or two sentences, or nothing.</summary>
    public static string Say(World world, Texts texts) => string.Join(' ', Of(world).Take(2).Select(reason => Say(world, texts, reason)));

    public static string Say(World world, Texts texts, CoinReason reason) => texts[$"drain.{reason.Drain}", CoinWords.Name(world, texts, reason.Coins)];
}
