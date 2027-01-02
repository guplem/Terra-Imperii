using System.Collections.Immutable;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Moods;

namespace Terra.Sim.Money;

/// <summary>What the money does with one family.</summary>
/// <param name="Goods">What its prices of today and yesterday add to the mood, or null when it took no goods that have a price.</param>
/// <param name="Pay">What it earned, in percent of the usual pay for the same work, or null when nobody of it worked.</param>
/// <param name="IsChest">The chest is the reason for a low pay, and not the number of the player.</param>
/// <param name="IsTaxed">At least one coin went to the city in the evening.</param>
/// <param name="IsFed">The purse could not pay, and the city gave it something for nothing.</param>
/// <param name="IsHard">The person walks far or has a poor home, so a high pay is worth more.</param>
internal readonly record struct FamilyMoney(int? Goods, int? Pay, bool IsChest, bool IsTaxed, bool IsFed, bool IsHard = false);

/// <summary>
/// The part of the mood that comes from money. It has a floor, so dear goods and a tax alone make nobody leave. Only a family that
/// earns nearly nothing for days can go: see <see cref="FeltPay.IsUnpaid"/>. It has a ceiling too, or cheap goods with a high pay would
/// always be the best choice.
/// </summary>
public static class CoinMood
{
    /// <summary>The good reasons together give no more.</summary>
    public const int Most = 5;

    /// <summary>The bad reasons together take no more. It is less than what makes a person leave.</summary>
    public const int Least = Mood.VeryLow + 1;

    /// <summary>A person sees one coin of tax, and not less.</summary>
    internal const int Seen = CoinRules.Hundred;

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

    // When one person in so many thinks of leaving because of the pay, no new family comes. Else families come and go without end.
    private const int Warned = 4;

    /// <summary>
    /// The part of the families that still comes, in percent. People talk of dear bread, of a low pay and of a high tax. A low pay counts half here, because its points are many. It is
    /// 100 in a city with no coins. An empty chest does not count here: it passes, and the mood of the people says it already.
    /// </summary>
    internal static int StillCome(World world, int city)
    {
        if (CoinRules.Of(world, city) is not { PaySince: >= 0 })
        {
            return 100;
        }
        var all = Ownership.All<Mood>(world, city);
        var bad = all.Sum(item => item.Component.Reasons.Items.Where(reason => reason.Cause is MoodCause.DearGoods or MoodCause.LowPay or MoodCause.CityTax).Sum(reason => reason.Cause == MoodCause.LowPay ? reason.Value / 2 : reason.Value));
        var worried = Ownership.All<PayWorry>(world, city).Count;
        return Math.Max(10, 100 + (bad * StayAway / Math.Max(1, all.Count))) * Math.Max(0, all.Count - (worried * Warned)) / Math.Max(1, all.Count);
    }

    /// <param name="world">The world.</param>
    /// <param name="person">The person.</param>
    /// <param name="isHard">The person walks far to the work or has a poor home.</param>
    internal static IReadOnlyList<MoodReason> Of(World world, Entity person, bool isHard = false)
    {
        if (CoinRules.Of(world, Ownership.Of(world, person)) is not { PaySince: >= 0 } chest || Purses.Of(world, person) is not { } purse)
        {
            return [];
        }
        var (today, before, pay) = (purse.Now(world.Now), purse.Yesterday(world.Now), FeltPay.Of(purse, world.Now));
        return Of(chest.Budget, new(
            GoodsOf(chest.Budget, [today, before]), pay?.Percent, pay is { IsChest: true }, Math.Max(today.Tax, before.Tax) >= Seen, today.Given + before.Given > 0, isHard));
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

    /// <summary>The reasons with these choices. The rules and the forecast both ask here.</summary>
    /// <param name="budget">The choices.</param>
    /// <param name="family">What the family does.</param>
    internal static IReadOnlyList<MoodReason> Of(Budget budget, FamilyMoney family)
    {
        List<MoodReason> all = [];
        var (pay, most) = (family.Pay is { } percent ? FeltPay.Value(percent, family.IsHard) : 0, Most);
        if (pay < 0)
        {
            all.Add(new(family.IsChest ? MoodCause.LessPay : MoodCause.LowPay, pay));

            // Cheap goods do not hide a low pay: they pay back at most half of it. A pay that is only a little lower takes their joy away slowly.
            most = Math.Min(Most, Math.Max(-pay / 2, Most + pay));
        }
        if (family.IsTaxed && budget.Tax > 0)
        {
            all.Add(new(MoodCause.CityTax, TaxMoods[budget.Tax]));
        }
        if (family.Goods is { } goods)
        {
            all.Add(goods < 0 ? new(MoodCause.DearGoods, goods) : new(MoodCause.CheapGoods, (goods + 1) / 2));
        }
        if (pay > 0)
        {
            // What the pay gives for a hard life is no joy from money, so it is above the limit.
            most = Math.Max(Most, pay);
            all.Add(new(MoodCause.GoodPay, pay));
        }
        all.Add(new(MoodCause.CityBread, family.IsFed ? -4 : 0));
        all.Add(new(MoodCause.NoTax, budget.Tax == 0 ? TaxMoods[0] : 0));
        var (good, bad) = (most, Least);

        // The strongest bad one first, because the last ones lose what is over the limit.
        foreach (var i in Enumerable.Range(0, all.Count).OrderBy(i => Math.Min(0, all[i].Value)).ToArray())
        {
            var value = Math.Clamp(all[i].Value, bad, good);
            (good, bad) = (good - Math.Max(0, value), bad - Math.Min(0, value));
            all[i] = all[i] with { Value = value };
        }
        all.RemoveAll(reason => reason.Value == 0);
        return all;
    }
}
