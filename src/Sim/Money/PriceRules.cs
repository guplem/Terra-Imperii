using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;

namespace Terra.Sim.Money;

/// <summary>The three groups of what a family buys.</summary>
public enum PriceGroup : byte
{
    Food,

    /// <summary>Firewood.</summary>
    Fuel,

    /// <summary>What makes a home nicer, such as a pot.</summary>
    Comfort,
}

/// <summary>
/// The prices that the player set, in whole coins. The <see cref="Budget"/> has those of the city, and as a component it has those of one
/// store. All other goods cost the usual price, or in a store the price of the city.
/// </summary>
/// <param name="Own">One for each good with a price of the player, and zero for all others.</param>
/// <param name="Coins">These prices. Zero is a price too: the good is free.</param>
public sealed record Prices(Amounts Own, Amounts Coins)
{
    public static Prices None { get; } = new(Amounts.Empty, Amounts.Empty);

    public bool Has(Good good) => Own[good] > 0;

    public Prices With(Good good, int coins) => new(Own.With(good, 1 - Own[good]), Coins.With(good, coins - Coins[good]));

    public Prices Without(Good good) => new(Own.With(good, -Own[good]), Coins.With(good, -Coins[good]));
}

/// <summary>What one unit costs in a place, in hundredths.</summary>
/// <param name="coins">The price.</param>
/// <param name="isOwn">The place has a price of its own, and does not follow the city.</param>
public readonly struct Price(int coins, bool isOwn)
{
    public int Coins => coins;

    public bool IsOwn => isOwn;
}

/// <summary>What a family pays for a good, in the city and in one store. The rules, the panels and the forecast all ask here.</summary>
public static class PriceRules
{
    /// <summary>The highest price is so many times the usual one.</summary>
    private const int MostTimes = 5;

    /// <summary>The goods that families buy.</summary>
    public static IReadOnlyList<Good> Sold { get; } = [.. GoodKinds.All.Where(good => Usual(good) > 0)];

    /// <summary>The price at the start, in whole coins. It is 0 for a good that no family buys.</summary>
    public static int Usual(Good good) => GoodKinds.Of(good).HomePrice;

    /// <summary>The highest price that the player can set.</summary>
    public static int Most(Good good) => Usual(good) * MostTimes;

    public static PriceGroup GroupOf(Good good) => GoodKinds.Of(good) switch
    {
        { IsComfort: true } => PriceGroup.Comfort,
        { Home: HomeUse.Winter } => PriceGroup.Fuel,
        _ => PriceGroup.Food,
    };

    /// <summary>The price of the city.</summary>
    public static Price Base(World world, int city, Good good) => new(CoinRules.BudgetOf(world, city).Coins(good) * CoinRules.Hundred, false);

    /// <summary>The price in this place. Only a place that sells can have a price of its own.</summary>
    public static Price At(World world, Entity place, Good good, int city) =>
        IsOwn(world, place, good) ? new(world.Get<Prices>(place).Coins[good] * CoinRules.Hundred, true) : Base(world, city, good);

    /// <summary>The player set a price for this good in this place alone.</summary>
    public static bool IsOwn(World world, Entity place, Good good) => world.TryGet<Prices>(place, out var own) && own.Has(good) && Shops.Sells(world, place);

    /// <summary>Some store has a price of its own. Without one, no family has to compare two stores.</summary>
    internal static bool HasOwn(World world) => world.All<Prices>().Count > 0;

    /// <summary>The place sells this good to families, so it can have a price for it.</summary>
    public static bool CanChoose(World world, Entity place, Good good) =>
        Usual(good) > 0 && Shops.Sells(world, place) && Storage.Capacity(world, place, good) > 0;

    internal static bool IsWell(Good good, int coins) => Enum.IsDefined(good) && Usual(good) > 0 && coins >= 0 && coins <= Most(good);

    internal static Refusal Choose(World world, int city, Good good, int coins)
    {
        if (!CoinRules.Pays(world, city))
        {
            return Refusal.WrongPlace;
        }
        CoinRules.Change(world, city, chest => chest with { Budget = chest.Budget.With(good, coins) });
        return Refusal.None;
    }

    /// <summary>Gives one store its own price, or the price of the city back.</summary>
    internal static Refusal ChooseOwn(World world, Entity place, Good good, int? coins)
    {
        if (!world.Has<Building>(place))
        {
            return Refusal.Gone;
        }
        if (!CanChoose(world, place, good))
        {
            return Refusal.WrongPlace;
        }
        var now = world.TryGet<Prices>(place, out var own) ? own : Prices.None;
        var next = coins is { } price ? now.With(good, price) : now.Without(good);
        if (next == Prices.None)
        {
            world.Remove<Prices>(place);
        }
        else
        {
            world.Set(place, next);
        }
        return Refusal.None;
    }
}
