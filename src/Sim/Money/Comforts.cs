using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;

namespace Terra.Sim.Money;

/// <summary>
/// What a family buys from its savings: the comforts of its people, one after another, and a better home. It always keeps the
/// coins for its food of some days. So nobody gets hungry because of a pot.
/// </summary>
public static class Comforts
{
    /// <summary>After it buys a comfort, a family still has the food of so many days.</summary>
    public const int DaysLeft = 2;

    /// <summary>What a family pays for a better home, in coins for each point of comfort.</summary>
    private const int HomeCoins = 4;

    /// <summary>The comforts of the people of this city, the first one that a family buys first.</summary>
    public static IReadOnlyList<Good> Of(World world, int city = Ownership.FirstCity) => Culture.PeopleOf(world, city).Comforts;

    /// <summary>The coins, in hundredths, that a family of so many people keeps for its food.</summary>
    internal static long Kept(World world, int city, int people)
    {
        var budget = CoinRules.BudgetOf(world, city);
        var least = long.MaxValue;
        foreach (var food in GoodKinds.Foods)
        {
            if (GoodKinds.Of(food) is { HomePrice: > 0, IsComfort: false })
            {
                least = Math.Min(least, (long)CoinRules.Price(food, budget) * Needs.FoodPerDay * DaysLeft * people / Needs.FoodIn(food));
            }
        }
        return least;
    }

    /// <summary>What more comfort of a home costs now, in hundredths.</summary>
    public static long HomePrice(World world, int city, int comfort) =>
        (long)comfort * HomeCoins * CoinRules.Hundred * CoinRules.BudgetOf(world, city).Percent(CoinLever.Comfort) / 100;

    /// <summary>
    /// How much more comfort of a home these people can pay. Before coins, a better home has no price. A family buys a pot before a
    /// better home, when a store near it sells one.
    /// </summary>
    internal static int HomeFor(World world, IReadOnlyList<Entity> family, Terms terms)
    {
        var city = Ownership.Of(world, family[0]);
        if (!CoinRules.Sells(world, city))
        {
            return int.MaxValue / 2;
        }
        if (!world.TryGet<Resident>(family[0], out var resident) || Purses.Of(world, family[0]) is not { } purse)
        {
            return 0;
        }
        var first = Of(world, city)[0];
        return terms.Lacks(new(resident.Home), family[0], first) && Shops.For(world, new(resident.Home), first) is not null ? 0
            : (int)(Math.Max(0, purse.Coins - Kept(world, city, family.Count)) / Math.Max(1, HomePrice(world, city, 1)));
    }

    /// <summary>The family moves to a home with so much more comfort, and its coins go to the chest.</summary>
    internal static void PayHome(World world, Entity person, int comfort)
    {
        var city = Ownership.Of(world, person);
        if (comfort > 0 && CoinRules.Sells(world, city))
        {
            var price = HomePrice(world, city, comfort);
            var paid = Purses.Spend(world, person, price, (long)comfort * HomeCoins * CoinRules.Hundred, CoinLever.Comfort, isGiven: false);
            CoinRules.Change(world, city, chest => chest with { Coins = chest.Coins + paid, Today = chest.Today with { Comfort = chest.Today.Comfort + paid } });
        }
    }

    /// <summary>What the family of this person has for the dream, and the price, both in hundredths. It is null for a person with no dream.</summary>
    public static (long Saved, long Price)? SavedFor(World world, Entity person)
    {
        if (!world.TryGet<Dream>(person, out var dream) || Purses.Of(world, person) is not { } purse)
        {
            return null;
        }
        var city = Ownership.Of(world, person);
        long price = CoinRules.Price(dream.Good, CoinRules.BudgetOf(world, city));
        var saved = purse.Coins - Kept(world, city, new Terms(world).PeopleOf(person));
        return (Math.Clamp(saved, 0, price), price);
    }

    /// <summary>The families that would buy this good now, but no store near them sells it. They have the savings for it.</summary>
    public static IReadOnlyList<Entity> Wanting(World world, Good good, int city = Ownership.FirstCity)
    {
        List<Entity> all = [];
        if (!CoinRules.Sells(world, city))
        {
            return all;
        }
        var terms = new Terms(world);
        foreach (var (head, _) in Ownership.All<Purse>(world, city))
        {
            if (world.TryGet<Resident>(head, out var resident) && new Entity(resident.Home) is var home && world.Has<Household>(home)
                && terms.Lacks(home, head, good) && terms.Savings(head) >= CoinRules.Price(good, CoinRules.BudgetOf(world, city)) && Shops.For(world, home, good) is null)
            {
                all.Add(head);
            }
        }
        return all;
    }
}
