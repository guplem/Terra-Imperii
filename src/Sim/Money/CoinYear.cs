using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Moods;

namespace Terra.Sim.Money;

/// <summary>How the money stands in four days.</summary>
/// <param name="Families">All families with a purse.</param>
/// <param name="Left">The families that then still have a coin.</param>
/// <param name="Chest">What lies in the chest then.</param>
/// <param name="Purses">What lies in all purses then.</param>
/// <param name="Paid">The mean pay of a day.</param>
/// <param name="Sold">What families pay in the stores in a day.</param>
/// <param name="Tax">What comes from the savings in an evening.</param>
/// <param name="Percent">The part of the pay that the chest can give at the end.</param>
/// <param name="Mood">What the money adds to the mood of a person then, in hundredths.</param>
/// <param name="ShortIn">The days until all earn less, or 0 when the coins last.</param>
/// <param name="ShortLooks">How often the city finds its chest too empty in these days. It looks <see cref="MoneySystem.LooksPerDay"/> times in a day.</param>
public sealed record CoinOutlook(int Families, int Left, long Chest, long Purses, long Paid, long Sold, long Tax, int Percent, int Mood, int ShortIn, int ShortLooks)
{
    /// <summary>For a whole day in all, the chest is too empty for the pay. A shorter time is no reason to worry.</summary>
    public bool RunsDry => ShortLooks >= MoneySystem.LooksPerDay;
}

/// <summary>
/// The last four days of the money of a city. It plays these days again with other choices. It only
/// reads the world, and no chance is in it. New families, and what a family then buys in another way, are not in it. Only a
/// comfort above its usual price stays in the store when the purse is not enough, as in the rules.
/// </summary>
public sealed class CoinYear
{
    // The city looks at its pay as often.
    private const int Steps = MoneySystem.LooksPerDay;

    private readonly World _world;
    private readonly Chest _chest;
    private readonly int _known;
    private readonly List<(long Coins, IReadOnlyList<PurseDay> Days, int People)> _families = [];

    private CoinYear(World world, int city, Chest chest)
    {
        (_world, _chest) = (world, chest);
        _known = (int)Math.Min(Budget.Days, Days.Of(world.Now) - Days.Of(chest.SaleSince + Calendar.TicksPerDay - 1));
        if (_known <= 0)
        {
            return;
        }
        var people = new Dictionary<Entity, int>();
        foreach (var (person, _) in Ownership.All<Citizen>(world, city))
        {
            var head = FamilyUnits.HeadOf(world, person);
            people[head] = people.GetValueOrDefault(head) + 1;
        }
        foreach (var (head, purse) in Ownership.All<Purse>(world, city))
        {
            if (!world.Has<Leaving>(head))
            {
                _families.Add((purse.Coins, purse.At(world.Now).Past.Items, people.GetValueOrDefault(head, 1)));
            }
        }
    }

    /// <summary>The families sell and buy for at least one whole day, so there is something to play again.</summary>
    public bool IsKnown => _families.Count > 0;

    public static CoinYear Of(World world, int city = Ownership.FirstCity) =>
        new(world, city, CoinRules.Of(world, city) is { SaleSince: >= 0 } chest ? chest : new Chest(city, 0, SaleSince: world.Now));

    /// <summary>The next days with these choices, or null when the city has no whole day to look at.</summary>
    /// <param name="budget">The prices and the tax.</param>
    /// <param name="pay">The pay of all, in percent of the pay of now.</param>
    public CoinOutlook? With(Budget budget, int pay = 100)
    {
        if (!IsKnown)
        {
            return null;
        }
        var purses = _families.Select(family => family.Coins).ToArray();
        var bought = _families.Select(family => Enumerable.Range(0, _known).Select(day => At(family.Days, day)).ToArray()).ToArray();
        var costs = bought.Select(days => days.Select(day => day.Cost(budget)).ToArray()).ToArray();
        var fed = new bool[purses.Length];
        var taxed = new bool[purses.Length];

        // The pay of each replayed day, for the mood at the end.
        var pays = _families.Select(_ => Enumerable.Repeat(PurseDay.None, Budget.Days + 1).ToArray()).ToArray();
        var (chest, paid, sold, taxes, percent, shortIn, looks) = (_chest.Coins, 0L, 0L, 0L, _chest.Percent, 0, 0);
        var first = Clock.TimeOfDay(_world.Now) * Steps / Calendar.TicksPerDay;
        const int all = Budget.Days * Steps;

        // A young city fills its first four days of pay on the way. The days before are the best guess of the others.
        var paidDays = _chest.Past.Items.Count;
        var guess = Enumerable.Range(0, _known).Sum(day => _families.Sum(family => At(family.Days, day).Work)) * Budget.Days / _known * pay / 100;
        for (var step = 0; step < all; step++)
        {
            var day = (first + step) / Steps % _known;
            var due = _families.Sum(family => At(family.Days, day).Work) * pay / 100;
            percent = PayPart.Next(percent, chest, due, paidDays + ((first + step) / Steps) < Budget.Days ? 0 : guess);
            shortIn = shortIn == 0 && percent < 100 ? (step / Steps) + 1 : shortIn;
            looks += percent < 100 ? 1 : 0;
            for (var i = 0; i < purses.Length; i++)
            {
                var known = At(_families[i].Days, day);
                if (step == 0 || (first + step) % Steps == 0)
                {
                    bought[i][day] = known.WithinMeans(budget, purses[i] + (known.Work * pay / 100 * percent / 100));
                    costs[i][day] = bought[i][day].Cost(budget);
                }
                var wage = Math.Min(chest, known.Work * pay / 100 * percent / 100 / Steps);
                var price = costs[i][day] / Steps;
                var spent = Math.Min(price, purses[i] + wage);
                purses[i] += wage - spent;
                (chest, paid, sold) = (chest - wage + spent, paid + wage, sold + spent);
                var number = (first + step) / Steps;
                pays[i][number] = pays[i][number].Plus(new(wage, 0, 0) { Work = known.Work * pay / 100 / Steps, Usual = known.Usual / Steps }, 1);
                fed[i] = step >= all - Steps && (fed[i] || spent < price);
                if ((first + step) % Steps == Steps - 1)
                {
                    var tax = purses[i] * budget.TaxPercent / 100;
                    purses[i] -= tax;
                    (chest, taxes, taxed[i]) = (chest + tax, taxes + tax, tax >= CoinMood.Seen);
                }
            }
        }
        var (mood, people) = (0, 0);
        for (var i = 0; i < purses.Length; i++)
        {
            var family = _families[i];
            PurseDay[] days = [.. family.Days.SkipLast(_known), .. bought[i].TakeLast(family.Days.Count)];
            var felt = FeltPay.Of([.. pays[i].Take(((first + all - 1) / Steps) + 1)]);
            var money = new FamilyMoney(CoinMood.GoodsOf(budget, days), felt?.Percent, felt is { IsChest: true }, taxed[i], fed[i]);
            mood += CoinMood.Of(budget, money).Sum(reason => reason.Value) * family.People * 100;
            people += family.People;
        }
        return new(purses.Length, purses.Count(coins => coins >= CoinRules.Hundred), chest, purses.Sum(), paid / Budget.Days, sold / Budget.Days,
            taxes / Budget.Days, percent, mood / Math.Max(1, people), shortIn, looks);
    }

    // A young family has fewer days, and they are the last ones.
    private PurseDay At(IReadOnlyList<PurseDay> days, int day) => days.Count - _known + day is >= 0 and var number ? days[number] : PurseDay.None;
}
