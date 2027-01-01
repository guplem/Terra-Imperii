using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;

namespace Terra.Sim.Money;

/// <summary>What a price is worth to a family, in time. So a family can compare a price with a walk and with work.</summary>
public static class Thrift
{
    /// <summary>With savings, a coin is worth less. This number says how fast.</summary>
    private const int Savings = 4;

    /// <summary>The family looks at so many of its last days.</summary>
    private const int Days = 3;

    /// <summary>The ticks of work that these coins, in hundredths, are worth to the family of this person.</summary>
    public static long Ticks(World world, Entity person, long coins) => Worth(world, person).Of(coins);

    /// <summary>What a coin is worth to the family of this person. Ask one time for many prices, because it looks at all people.</summary>
    internal static CoinWorth Worth(World world, Entity person)
    {
        var first = (long)CoinRules.FirstPurse * CoinRules.Hundred;
        var purse = Purses.Of(world, person)?.Coins ?? 0;

        // With an empty purse, a coin is worth the work that earns it.
        return new(CoinRules.FullDay * first, DayOf(world, person) * (first + (Savings * purse)));
    }

    /// <summary>
    /// What a day of work of this person brings home, in hundredths: the mean of the last days of the family, for each adult. It
    /// has limits, because a few days with much or little luck say little.
    /// </summary>
    private static long DayOf(World world, Entity person)
    {
        const long usual = CoinRules.DayPay * CoinRules.Hundred;
        if (Purses.Of(world, person)?.Past.Items is not { Count: >= Days } past)
        {
            return usual;
        }
        var head = FamilyUnits.HeadOf(world, person);
        var adults = world.All<Citizen>().Count(item => Body.IsAdult(item.Component, world.Now) && FamilyUnits.HeadOf(world, item.Entity) == head);
        return Math.Clamp(past.TakeLast(Days).Sum(day => day.Earned) / Days / Math.Max(1, adults), usual / 2, usual * 2);
    }
}

/// <summary>The ticks of work for a hundredth of a coin, as a part of two whole numbers.</summary>
internal readonly struct CoinWorth(long ticks, long coins)
{
    public long Of(long price) => price * ticks / coins;
}
