using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>The person thinks of leaving because of the pay, since this tick. All else can be good, so the mood alone does not say it.</summary>
public sealed record PayWorry(long Since);

/// <summary>
/// What a family really earned, against the usual pay for the same work. The number of the player and a nearly empty chest are one
/// thing here: a family sees only its coins. Who did little work is not angry with the city, because only the work that got done counts.
/// </summary>
/// <param name="Percent">100 is the usual pay.</param>
/// <param name="IsChest">The chest takes more of it than the number of the player.</param>
public readonly record struct FeltPay(int Percent, bool IsChest)
{
    /// <summary>Below this part of the usual pay, a work pays little, in percent.</summary>
    public const int Little = 80;

    /// <summary>Below this part, a family earns nearly nothing, in percent. After some days it can be a reason to leave.</summary>
    public const int VeryLittle = 25;

    /// <summary>A family that wanted to leave stays from this part on, in percent.</summary>
    private const int Enough = 50;

    /// <summary>From this part on, nobody complains, in percent.</summary>
    private const int Good = 94;

    /// <summary>So many days of work with nearly no pay are a reason to leave. One bad day is none.</summary>
    private const int BadDays = 2;

    /// <summary>The bad mood of a pay of nearly nothing.</summary>
    private const int Worst = 14;

    /// <summary>For each hundred percent that is missing. So a fifth less takes 3 points, half takes 8, and a tenth of the pay 14.</summary>
    private const int ForAll = 16;

    /// <summary>A fifth more gives all of the joy. Only a hard life gives a much higher pay more worth.</summary>
    private const int FeltMore = 20;

    /// <summary>The good mood of a good pay, and the most that it pays back of a long way or of a poor home.</summary>
    private const int Best = 3;

    /// <summary>What the family of this person felt on its last days, or null in a city with no pay and for who did no work.</summary>
    public static FeltPay? Of(World world, Entity person) =>
        CoinRules.Pays(world, Ownership.Of(world, person)) && Purses.Of(world, person) is { } purse ? Of(purse, world.Now) : null;

    /// <summary>What the last days of a family were, or null when nobody of it worked for the city today or yesterday.</summary>
    /// <remarks>People become angry slowly and forgive soon. So the better one counts: four days together, or only today and yesterday.</remarks>
    internal static FeltPay? Of(Purse purse, long now)
    {
        var (today, past) = (purse.Now(now), purse.At(now).Past.Items);

        // A young family has fewer days. It expects that the others are usual ones.
        return Of([.. past.TakeLast(Budget.Days), today], Math.Max(0, Budget.Days - past.Count));
    }

    /// <summary>The same for a list of days, the oldest first. The forecast asks here too.</summary>
    /// <param name="days">The days.</param>
    /// <param name="missing">So many more days count as usual ones.</param>
    internal static FeltPay? Of(IReadOnlyList<PurseDay> days, int missing = 0)
    {
        var soon = Sum(days.TakeLast(2));
        if (soon.Usual == 0)
        {
            return null;
        }
        var all = Sum(days);
        var more = all.Usual * missing / Math.Max(1, days.Count(day => day.Usual > 0));
        var (last, whole) = (Of(soon.Earned, soon.Work, soon.Usual), Of(all.Earned + more, all.Work + more, all.Usual + more));
        return whole.Percent > last.Percent ? whole : last;
    }

    /// <summary>A very full chest makes good a low number. It makes no number better than the usual one: only the player can do that.</summary>
    private static FeltPay Of(long earned, long work, long usual)
    {
        var number = (int)Math.Min(1_000, work * 100 / usual);
        var got = (int)Math.Min(Math.Max(100, number), earned * 100 / usual);
        return new(got, Math.Min(100, number) - got > 100 - number);
    }

    /// <summary>What people feel with this number of the player and this part of the pay from the chest, all in percent.</summary>
    public static int Promise(int number, int chest) => Math.Min(Math.Max(100, number), number * chest / 100);

    /// <summary>The number of the player against the usual one, in percent.</summary>
    public static int NumberOf(PayKind kind, PayRate rate) =>
        kind.UsualFor(rate.Way) is var usual && usual.Coins + usual.Bring is > 0 and var all ? (rate.Coins + rate.Bring) * 100 / all : 100;

    /// <summary>The same for a place of now.</summary>
    internal static int NumberOf(World world, Entity place, int city) => NumberOf(PayRules.KindOf(world, place), PayRules.Of(world, place, city));

    /// <summary>What a pay does to the mood.</summary>
    /// <param name="percent">The pay against the usual one.</param>
    /// <param name="isHard">The person walks far to the work or has a poor home. A high pay then is worth more.</param>
    public static int Value(int percent, bool isHard)
    {
        var more = percent - 100;
        return more < 0 ? -Math.Min(Worst, -more * ForAll / 100)
            : Math.Min(Best, more * Best / FeltMore) + (isHard ? Math.Clamp((more - FeltMore) / 10, 0, Best) : 0);
    }

    /// <summary>
    /// The family worked for days for nearly nothing, it cannot pay with that what it takes from the stores, and the pay of now is no better.
    /// Then it thinks of leaving, also when all else is good. While its goods cost nothing or its savings pay them, it stays.
    /// </summary>
    internal static bool IsUnpaid(World world, Entity person)
    {
        var city = Ownership.Of(world, person);
        if (!CoinRules.Sells(world, city) || Purses.Of(world, person) is not { } purse)
        {
            return false;
        }
        var today = purse.Now(world.Now);
        PurseDay[] days = [.. purse.At(world.Now).Past.Items.Where(day => day.Usual > 0).TakeLast(BadDays)];
        if (days.Length < BadDays || Of(purse, world.Now) is null || days.Any(day => Of(day.Earned, day.Work, day.Usual).Percent >= VeryLittle)
            || (today.Usual > 0 && Of(today.Earned, today.Work, today.Usual).Percent >= Enough))
        {
            return false;
        }
        var budget = CoinRules.BudgetOf(world, city);

        // What it truly had to pay, or less when the goods are cheaper now. So the city can take prices again with no flight at once.
        var cost = days.Sum(day => Math.Min(day.Due, day.Cost(budget)));
        return cost > days.Sum(day => day.Earned) && purse.Coins < cost && PaysNow(world, person, city).Best < Enough;
    }

    /// <summary>All work of this family promises about the usual pay again. What it remembers of the bad days passes soon.</summary>
    public static bool IsGoodNow(World world, Entity person) => PaysNow(world, person, Ownership.Of(world, person)).Least >= Good;

    // What the city promises to the family now, in percent: the worst and the best work of it. The player can have repaired it, and nobody has the
    // first coin yet. Who has no work lives from the sites.
    private static (int Least, int Best) PaysNow(World world, Entity person, int city)
    {
        var (head, chest) = (FamilyUnits.HeadOf(world, person), CoinRules.PayPercent(world, city));
        var numbers = Ownership.All<Job>(world, city).Where(item => world.Has<Building>(new(item.Component.Workplace)) && IsOfFamily(item.Entity))
            .Select(item => NumberOf(world, new(item.Component.Workplace), city))
            .Concat(Ownership.All<Duty>(world, city).Where(item => IsOfFamily(item.Entity)).Select(_ => NumberOf(PayKind.ForTime, PayRules.Base(world, city, PaidWork.Service))))
            .DefaultIfEmpty(NumberOf(PayRules.KindOf(PaidWork.Site, default), PayRules.Base(world, city, PaidWork.Site))).ToArray();
        return (Promise(numbers.Min(), chest), Promise(numbers.Max(), chest));

        bool IsOfFamily(Entity worker) => world.Has<Citizen>(worker) && FamilyUnits.HeadOf(world, worker) == head;
    }

    private static (long Earned, long Work, long Usual) Sum(IEnumerable<PurseDay> days)
    {
        var (earned, work, usual) = (0L, 0L, 0L);
        foreach (var day in days)
        {
            (earned, work, usual) = (earned + day.Earned, work + day.Work, usual + day.Usual);
        }
        return (earned, work, usual);
    }
}
