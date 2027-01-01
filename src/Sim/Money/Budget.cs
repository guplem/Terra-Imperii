using System.Collections.Immutable;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Money;

/// <summary>What the player can move in the budget of the city. Each one has a few steps.</summary>
public enum CoinLever : byte
{
    /// <summary>The price of all food.</summary>
    Food,

    /// <summary>The price of firewood.</summary>
    Fuel,

    /// <summary>The price of things that make a home nicer, such as a pot.</summary>
    Comfort,

    /// <summary>The part of the savings that goes to the chest in the evening.</summary>
    Tax,
}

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
/// The choices of the player for the prices and the tax. Each one is the number of its step. What the city pays for each work is in
/// <see cref="PayRules"/>.
/// </summary>
/// <param name="Food">0 is cheap, 1 is normal and 2 is dear. The next two are the same.</param>
/// <param name="Fuel">The price of firewood.</param>
/// <param name="Comfort">The price of comforts.</param>
/// <param name="Tax">0 is none.</param>
public sealed record Budget(int Food = 1, int Fuel = 1, int Comfort = 1, int Tax = 0)
{
    /// <summary>
    /// The books of the city look at so many days, back and ahead. It does not follow the year: a player who changes a price must
    /// see soon what it brings.
    /// </summary>
    public const int Days = 4;

    /// <summary>What a city has at the start.</summary>
    public static Budget Normal { get; } = new();

    public int this[CoinLever lever] => lever switch
    {
        CoinLever.Food => Food,
        CoinLever.Fuel => Fuel,
        CoinLever.Comfort => Comfort,
        _ => Tax,
    };

    public Budget With(CoinLever lever, int step) => lever switch
    {
        CoinLever.Food => this with { Food = step },
        CoinLever.Fuel => this with { Fuel = step },
        CoinLever.Comfort => this with { Comfort = step },
        _ => this with { Tax = step },
    };

    /// <summary>The step in percent: of the normal price, or of the savings.</summary>
    public int Percent(CoinLever lever) => Levers.Percents(lever)[this[lever]];
}

/// <summary>The steps of each lever.</summary>
public static class Levers
{
    // A quarter, so that each price is a whole number of coins: a loaf costs 3, 4 or 5.
    private static readonly ImmutableArray<int> Prices = [75, 100, 125];
    private static readonly ImmutableArray<int> Taxes = [0, 2, 5, 10];

    public static ImmutableArray<int> Percents(CoinLever lever) => lever switch
    {
        CoinLever.Tax => Taxes,
        _ => Prices,
    };

    /// <summary>The lever that moves the price of this good.</summary>
    public static CoinLever Of(Good good) => GoodKinds.Of(good) switch
    {
        { IsComfort: true } => CoinLever.Comfort,
        { Home: HomeUse.Winter } => CoinLever.Fuel,
        _ => CoinLever.Food,
    };

    internal static bool Has(CoinLever lever, int step) => step >= 0 && step < Percents(lever).Length;

    internal static Refusal Choose(World world, int city, CoinLever lever, int step)
    {
        if (!CoinRules.Pays(world, city))
        {
            return Refusal.WrongPlace;
        }
        CoinRules.Change(world, city, chest => chest with { Budget = chest.Budget.With(lever, step) });
        return Refusal.None;
    }
}
