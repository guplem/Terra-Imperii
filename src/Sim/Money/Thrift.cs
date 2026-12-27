using Terra.Sim.Core;

namespace Terra.Sim.Money;

/// <summary>What a price is worth to a family, in time. So a family can compare a price with a walk and with work.</summary>
public static class Thrift
{
    /// <summary>With savings, a coin is worth less. This number says how fast.</summary>
    private const int Savings = 4;

    /// <summary>The ticks of work that these coins, in hundredths, are worth to the family of this person.</summary>
    public static long Ticks(World world, Entity person, long coins)
    {
        var first = (long)CoinRules.FirstPurse * CoinRules.Hundred;
        var purse = Purses.Of(world, person)?.Coins ?? 0;

        // With an empty purse, a coin is worth the work that earns it.
        return coins * CoinRules.FullDay * first / (CoinRules.DayPay * CoinRules.Hundred * (first + (Savings * purse)));
    }

    /// <summary>The purse does not have so many coins.</summary>
    public static bool IsTooDear(World world, Entity person, long coins) => coins > 0 && (Purses.Of(world, person)?.Coins ?? 0) < coins;
}
