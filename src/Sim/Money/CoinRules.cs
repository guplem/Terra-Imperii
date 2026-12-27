using Terra.Sim.Citizens;
using Terra.Sim.Costs;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;

namespace Terra.Sim.Money;

/// <summary>The numbers of the money, and the questions that the other rules and the screen ask.</summary>
public static class CoinRules
{
    /// <summary>
    /// The one switch of the whole feature. It is off until the player has the page of the chest and something nice to buy
    /// (#357). Then no city gets a chest, and the game plays as before. A test and a prepared scene call <see cref="Allow"/>.
    /// </summary>
    public static bool IsOn => false;

    /// <summary>The rules count hundredths, so that the pay of a short walk is a whole number.</summary>
    public const int Hundred = 100;

    /// <summary>The pay of a full day, in coins.</summary>
    public const int DayPay = 40;

    /// <summary>The work of a full day.</summary>
    public const int FullDay = Calendar.TicksPerDay * 7 / 12;

    /// <summary>All coins of a city, for each family.</summary>
    public const int ForFamily = 400;

    /// <summary>A family begins with so many of them, more than a day of food.</summary>
    public const int FirstPurse = 80;

    /// <summary>The site with the sign "First" pays so much more, in percent.</summary>
    public const int FirstBonus = 25;

    /// <summary>The chest of the city, or null when the city has no coins at all.</summary>
    public static Chest? Of(World world, int city = Ownership.FirstCity) => Find(world, city)?.Chest;

    /// <summary>The city pays for work.</summary>
    public static bool Pays(World world, int city = Ownership.FirstCity) => Of(world, city) is { PaySince: >= 0 };

    /// <summary>Families pay for what they take from a store that sells.</summary>
    public static bool Sells(World world, int city = Ownership.FirstCity) => Of(world, city) is { SaleSince: >= 0 } chest && world.Now >= chest.SaleSince;

    /// <summary>Gives a city its empty chest. The pay begins with the first market.</summary>
    public static void Allow(World world, int city = Ownership.FirstCity)
    {
        if (Of(world, city) is null)
        {
            world.Set(world.Create(), new Chest(city, 0));
        }
    }

    /// <summary>What the player chose for this city.</summary>
    public static Budget BudgetOf(World world, int city = Ownership.FirstCity) => Of(world, city)?.Budget ?? Budget.Normal;

    /// <summary>What a family pays for one unit, in hundredths, or 0 when the good is not for sale.</summary>
    public static int Price(Good good, Budget budget) => GoodKinds.Of(good).HomePrice * budget.Percent(Levers.Of(good)) * (Hundred / 100);

    /// <summary>What the city pays now, in percent of the normal pay: the step of the player, and what the chest can give.</summary>
    public static int PayPercent(World world, int city = Ownership.FirstCity) =>
        Of(world, city) is { } chest ? chest.Budget.Percent(CoinLever.Pay) * chest.Percent / 100 : 100;

    /// <summary>The normal pay for so much work, in hundredths.</summary>
    public static long PayFor(long ticks, bool isFirst = false) =>
        ticks * DayPay * Hundred * (100 + (isFirst ? FirstBonus : 0)) / (FullDay * 100);

    /// <summary>The coins for the work that a site still needs. It is the same work as in the time beside it.</summary>
    public static long PayFor(CostEstimate cost, bool isFirst = false) => PayFor(cost.Total, isFirst);

    /// <summary>All coins of a city: in the chest and in the purses. Who goes away keeps the purse until the edge of the map.</summary>
    public static long All(World world, int city = Ownership.FirstCity)
    {
        var coins = Of(world, city)?.Coins ?? 0;
        foreach (var (_, purse) in Ownership.All<Purse>(world, city))
        {
            coins += purse.Coins;
        }
        return coins;
    }

    internal static void Change(World world, int city, Func<Chest, Chest> change)
    {
        if (Find(world, city) is var (entity, chest))
        {
            world.Set(entity, change(chest));
        }
    }

    // There is one for each city, so a list of two is faster than a table.
    private static (Entity Entity, Chest Chest)? Find(World world, int city)
    {
        var all = world.All<Chest>();
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.City == city)
            {
                return all[i];
            }
        }
        return null;
    }
}
