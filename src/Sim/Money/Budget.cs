using System.Collections.Immutable;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Money;

/// <summary>The kinds of work that the chest pays.</summary>
public enum WorkPart : byte
{
    /// <summary>To gather, make, teach and sell.</summary>
    Gather,
    Carry,

    /// <summary>All work for a site: to bring its goods, to build and to cut the trees there.</summary>
    Build,
}

/// <summary>
/// The choices of the player for the prices and the tax. What the city pays for each work is in <see cref="PayRules"/>.
/// </summary>
/// <param name="Tax">The step of the tax. 0 is none.</param>
public sealed record Budget(int Tax = 0)
{
    /// <summary>
    /// The books of the city look at so many days, back and ahead. It does not follow the year: a player who changes a price must
    /// see soon what it brings.
    /// </summary>
    public const int Days = 4;

    /// <summary>The part of the savings that goes to the chest in the evening, in percent, for each step.</summary>
    public static ImmutableArray<int> Taxes { get; } = [0, 2, 5, 10];

    /// <summary>What a city has at the start.</summary>
    public static Budget Normal { get; } = new();

    /// <summary>The prices that are not the usual ones.</summary>
    public Prices Prices { get; init; } = Prices.None;

    /// <summary>The part of the savings that goes to the chest, in percent.</summary>
    public int TaxPercent => Taxes[Tax];

    /// <summary>The price of one unit in the whole city, in whole coins.</summary>
    public int Coins(Good good) => Prices.Has(good) ? Prices.Coins[good] : PriceRules.Usual(good);

    public Budget With(Good good, int coins) =>
        this with { Prices = coins == PriceRules.Usual(good) ? Prices.Without(good) : Prices.With(good, coins) };

    internal static bool HasTax(int step) => step >= 0 && step < Taxes.Length;

    internal static Refusal ChooseTax(World world, int city, int step)
    {
        if (!CoinRules.Pays(world, city))
        {
            return Refusal.WrongPlace;
        }
        CoinRules.Change(world, city, chest => chest with { Budget = chest.Budget with { Tax = step } });
        return Refusal.None;
    }
}
