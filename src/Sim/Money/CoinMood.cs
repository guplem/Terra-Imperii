using System.Collections.Immutable;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Moods;

namespace Terra.Sim.Money;

/// <summary>What the money does with one family.</summary>
/// <param name="Goods">What its prices of today and yesterday add to the mood, or null when it took no goods that have a price.</param>
/// <param name="Works">Somebody of it got a pay.</param>
/// <param name="IsTaxed">At least one coin went to the city in the evening.</param>
/// <param name="IsFed">The purse could not pay, and the city gave it something for nothing.</param>
/// <param name="Pay">The numbers of the player for its work, in percent of the usual ones.</param>
internal readonly record struct FamilyMoney(int? Goods, bool Works, bool IsTaxed, bool IsFed, int Pay = 100);

/// <summary>
/// The part of the mood that comes from money. It has a floor, so nobody goes away because of coins alone. It has a
/// ceiling too, or cheap goods with a high pay would always be the best choice.
/// </summary>
public static class CoinMood
{
    /// <summary>The good reasons together give no more.</summary>
    public const int Most = 5;

    /// <summary>The bad reasons together take no more. It is less than what makes a person leave.</summary>
    public const int Least = Mood.VeryLow + 1;

    /// <summary>A person sees one coin of tax, and not less.</summary>
    internal const int Seen = CoinRules.Hundred;

    /// <summary>A pay that differs so much from the usual one, in percent, has its whole effect.</summary>
    private const int FeltPay = 20;

    /// <summary>So many percent over the usual price of food take four points, and those of firewood two.</summary>
    private const int FeltPrice = 25;

    private static readonly ImmutableArray<int> TaxMoods = [2, -2, -5, -10];

    /// <summary>All reasons that come from money.</summary>
    public static ImmutableArray<MoodCause> Causes { get; } =
    [
        MoodCause.CityBread, MoodCause.LessPay, MoodCause.DearGoods, MoodCause.CheapGoods, MoodCause.LowPay, MoodCause.GoodPay, MoodCause.CityTax, MoodCause.NoTax,
    ];

    // For each point of the mean mood that a hard choice takes, so many percent of the families stay away. A family looks at
    // the city many times in a day, so a small loss would keep nobody away.
    private const int StayAway = 6;

    /// <summary>
    /// The part of the families that still comes, in percent. People talk of dear bread, of a low pay and of a high tax. It is
    /// 100 in a city with no coins.
    /// </summary>
    internal static int StillCome(World world, int city)
    {
        if (CoinRules.Of(world, city) is not { PaySince: >= 0 })
        {
            return 100;
        }
        var all = Ownership.All<Mood>(world, city);
        var bad = all.Sum(item => item.Component.Reasons.Items.Where(reason => reason.Cause is MoodCause.DearGoods or MoodCause.LowPay or MoodCause.CityTax).Sum(reason => reason.Value));
        return Math.Max(10, 100 + (bad * StayAway / Math.Max(1, all.Count)));
    }

    internal static IReadOnlyList<MoodReason> Of(World world, Entity person)
    {
        if (CoinRules.Of(world, Ownership.Of(world, person)) is not { PaySince: >= 0 } chest || Purses.Of(world, person) is not { } purse)
        {
            return [];
        }
        var (today, before) = (purse.Now(world.Now), purse.Yesterday(world.Now));
        return Of(chest.Budget, chest.Percent < 100, new(
            GoodsOf(chest.Budget, [today, before]), today.Usual + before.Usual > 0, Math.Max(today.Tax, before.Tax) >= Seen, today.Given + before.Given > 0,
            PercentOf(today.Work + before.Work, today.Usual + before.Usual, chest.Percent)));
    }

    /// <summary>
    /// What the prices of these days add to the mood of a family: what its goods cost against the usual price. Food counts most. The prices of the
    /// city are those of now, so people talk of a new price at once. It is null for a family that took nothing.
    /// </summary>
    internal static int? GoodsOf(Budget budget, IReadOnlyList<PurseDay> days)
    {
        var (food, fuel, comfort) = (days.Sum(day => day.Food), days.Sum(day => day.Fuel), days.Sum(day => day.Comfort));
        return food + fuel + comfort == 0 ? null
            : (int)-((Dearer(PriceGroup.Food, food) * Weight(PriceGroup.Food)) + (Dearer(PriceGroup.Fuel, fuel) * Weight(PriceGroup.Fuel))
                + (Dearer(PriceGroup.Comfort, comfort) * Weight(PriceGroup.Comfort))) / FeltPrice;

        // In percent. Twice the usual price has the whole effect.
        long Dearer(PriceGroup group, long usual) => usual == 0 ? 0 : Math.Clamp((days.Sum(day => day.Cost(budget, group)) * 100 / usual) - 100, -100, 100);
    }

    /// <summary>A family that takes only this good feels this price. A small difference alone changes no mood.</summary>
    public static bool IsFelt(Good good, int coins) =>
        Math.Clamp((coins * 100 / PriceRules.Usual(good)) - 100, -100, 100) * Weight(PriceRules.GroupOf(good)) / FeltPrice != 0;

    private static int Weight(PriceGroup group) => group switch { PriceGroup.Food => 4, PriceGroup.Fuel => 2, _ => 1 };

    /// <summary>
    /// A pay against the usual one, in percent. A very full chest makes good a low number, so nobody complains about a pay that is not
    /// low. It makes no number better than the usual one: only the player can do that.
    /// </summary>
    internal static int PercentOf(long pay, long usual, int part)
    {
        var number = usual <= 0 ? PayPart.Usual : (int)Math.Min(1_000, pay * 100 / usual);
        return number >= PayPart.Usual || part <= PayPart.Usual ? number : Math.Min(PayPart.Usual, number * part / 100);
    }

    /// <summary>The reasons with these choices. The rules and the forecast both ask here.</summary>
    /// <param name="budget">The choices.</param>
    /// <param name="isShort">The chest is nearly empty, and all earn less.</param>
    /// <param name="family">What the family does.</param>
    internal static IReadOnlyList<MoodReason> Of(Budget budget, bool isShort, FamilyMoney family)
    {
        // The strongest one first, because the last ones lose what is over the limit.
        List<MoodReason> all = [];
        if (family.IsTaxed && budget.Tax > 0)
        {
            all.Add(new(MoodCause.CityTax, TaxMoods[budget.Tax]));
        }
        if (family.Goods is { } goods)
        {
            all.Add(goods < 0 ? new(MoodCause.DearGoods, goods) : new(MoodCause.CheapGoods, (goods + 1) / 2));
        }
        if (family.Works)
        {
            // A fifth less takes the most, and a fifth more gives the most. Nobody enjoys a high pay that the chest does not give.
            var more = Math.Clamp(family.Pay - 100, -FeltPay, FeltPay);
            all.Add(more < 0 ? new(MoodCause.LowPay, more * 5 / FeltPay) : new(MoodCause.GoodPay, isShort ? 0 : more * 3 / FeltPay));
        }
        all.Add(new(MoodCause.CityBread, family.IsFed ? -4 : 0));
        all.Add(new(MoodCause.LessPay, isShort ? -3 : 0));
        all.Add(new(MoodCause.NoTax, budget.Tax == 0 ? TaxMoods[0] : 0));
        var (good, bad) = (Most, Least);
        for (var i = 0; i < all.Count; i++)
        {
            var value = Math.Clamp(all[i].Value, bad, good);
            (good, bad) = (good - Math.Max(0, value), bad - Math.Min(0, value));
            all[i] = all[i] with { Value = value };
        }
        all.RemoveAll(reason => reason.Value == 0);
        return all;
    }
}
