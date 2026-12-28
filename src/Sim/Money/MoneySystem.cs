using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;

namespace Terra.Sim.Money;

/// <summary>
/// The life of the chest: the first market begins the pay, new families bring new coins, and a nearly empty chest pays less.
/// </summary>
public sealed class MoneySystem(Ways ways) : ISystem
{
    internal const int Beat = 100;

    /// <summary>Families pay so long after the first pay. So nobody meets a price with an empty purse.</summary>
    internal const int Before = Calendar.TicksPerDay;

    /// <summary>The city looks at its pay so many times in a day.</summary>
    internal const int LooksPerDay = 4;

    /// <summary>With less than the pay of so many hundredths of a day, all earn less.</summary>
    private const int LowChest = 50;

    /// <summary>The least part of the pay, in percent. The chest still gives no coin that it does not have.</summary>
    private const int LeastPay = 10;

    /// <summary>So many homes look for their stores in one beat.</summary>
    private const int HomesInBeat = 20;

    public void Tick(World world)
    {
        if (CoinRules.IsOn && world.Now % Beat == 0)
        {
            foreach (var city in Ownership.Cities(world))
            {
                CoinRules.Allow(world, city);
            }
        }
        if (world.All<Chest>().Count == 0)
        {
            return;
        }
        if (world.Now % Calendar.TicksPerDay == 0)
        {
            foreach (var (entity, chest) in world.All<Chest>())
            {
                var day = chest.Today with { Chest = chest.Coins, Purses = CoinRules.All(world, chest.City) - chest.Coins };
                world.Set(entity, chest with
                {
                    Number = Days.Of(world.Now),
                    Yesterday = day,
                    Today = CoinDay.None with { Percent = chest.Percent },
                    Past = chest.PaySince < 0 ? chest.Past : chest.Past.With(day),
                });
            }
        }
        if (world.Now % Beat != 0)
        {
            return;
        }
        Purses.Tidy(world);
        foreach (var city in world.All<Chest>().Select(item => item.Component.City).ToArray())
        {
            Tick(world, city);
        }
    }

    private void Tick(World world, int city)
    {
        var chest = CoinRules.Of(world, city)!;
        LookForShops(world, city, chest);
        if (chest.PaySince < 0)
        {
            if (FirstMarket(world, city) is { } market)
            {
                Begin(world, city, market);
            }
            return;
        }
        // The time of an old save can lie between two beats.
        if (world.Now - chest.SaleSince is >= 0 and < Beat)
        {
            Feast(world, city);
        }
        Strike(world, city);
        if (Clock.TimeOfDay(world.Now) == Clock.NightStart && CoinRules.Sells(world, city))
        {
            TakeTax(world, city, CoinRules.BudgetOf(world, city).Percent(CoinLever.Tax));
        }
        // The beat does not divide a quarter of a day, so the look comes at the first beat of each quarter.
        if (world.Now % (Calendar.TicksPerDay / LooksPerDay) < Beat)
        {
            SetPay(world, city);
            var soon = CoinYear.Of(world, city).With(CoinRules.BudgetOf(world, city)) is { RunsDry: true } year ? year.ShortIn : 0;
            CoinRules.Change(world, city, now => now with { ShortIn = soon });
        }
    }

    // In the evening, when the families are at home. A part of a full purse is much, and a part of an empty one is nothing.
    private static void TakeTax(World world, int city, int percent)
    {
        if (percent == 0)
        {
            return;
        }
        var tax = 0L;
        foreach (var (person, _) in Ownership.All<Purse>(world, city))
        {
            tax += world.Has<Leaving>(person) ? 0 : Purses.PayTax(world, person, percent);
        }
        CoinRules.Change(world, city, chest => chest with { Coins = chest.Coins + tax, Today = chest.Today with { Tax = chest.Today.Tax + tax } });
    }

    // A market with a seller, and with bread for a day of the city or as much as its tables call for.
    private static Entity? FirstMarket(World world, int city)
    {
        foreach (var (place, building) in Ownership.All<Building>(world, city))
        {
            if (building.Kind.Counter > 0 && Shops.IsOpen(world, place))
            {
                foreach (var food in GoodKinds.Foods)
                {
                    if (GoodKinds.Of(food).Home == HomeUse.EachDay && Storage.Held(world, place, food) >= Math.Min(ShelfRules.Of(world, place, food).Least,
                        Ownership.All<Needs>(world, city).Count * Needs.FoodPerDay / Needs.FoodIn(food)))
                    {
                        return place;
                    }
                }
            }
        }
        return null;
    }

    private static void Begin(World world, int city, Entity market)
    {
        CoinRules.Change(world, city, chest => chest with { PaySince = world.Now, SaleSince = world.Now + Before });
        Strike(world, city);
        foreach (var family in FamilyUnits.All(world, city))
        {
            Move(world, city, family[0], CoinRules.FirstPurse * CoinRules.Hundred);
        }
        News.Report(world, NoticeKind.PayBegins, Severity.Info, world.Get<Building>(market).Entrance.Center, market.Id, city: city);
    }

    // The first day of the sale is a small feast: everybody in the city hears of the market, as after a visit to it.
    private static void Feast(World world, int city)
    {
        var market = Shops.All(world, city).Where(place => Shops.IsCounter(world, place)).Select(place => (Entity?)place).FirstOrDefault();
        foreach (var (person, _) in market is null ? [] : Ownership.All<Needs>(world, city))
        {
            Joys.Remember(world, person, new(MoodCause.Market, world.Now, 0, Visits.GuestsOf(world, market!.Value)?.Joy ?? 0));
        }
        if (market is { } place)
        {
            News.Report(world, NoticeKind.SaleBegins, Severity.Info, world.Get<Building>(place).Entrance.Center, place.Id, city: city);
        }
    }

    // The city has 400 coins for each family. It counts all of them again only when there are more families than before, so
    // a family that went away with its purse makes nobody poorer for ever.
    private static void Strike(World world, int city)
    {
        var chest = CoinRules.Of(world, city)!;
        var families = FamilyUnits.All(world, city);
        if (families.Count > chest.Families)
        {
            var lacks = Math.Max(0, ((long)families.Count * CoinRules.ForFamily * CoinRules.Hundred) - CoinRules.All(world, city) + Leaves(world, city));
            CoinRules.Change(world, city, now => now with { Coins = now.Coins + lacks, Struck = now.Struck + lacks, Today = now.Today with { Struck = now.Today.Struck + lacks } });
        }
        foreach (var family in families)
        {
            // Who comes from far away has no coins of this city. A child who marries brings a part.
            if (chest.Families > 0 && Purses.Of(world, family[0]) is null)
            {
                Move(world, city, family[0], CoinRules.FirstPurse * CoinRules.Hundred);
            }
        }
        if (families.Count != chest.Families)
        {
            CoinRules.Change(world, city, now => now with { Families = families.Count });
        }
    }

    // The coins that are on their way out of the city.
    private static long Leaves(World world, int city) =>
        Ownership.All<Purse>(world, city).Where(item => world.Has<Leaving>(item.Entity)).Sum(item => item.Component.Coins);

    // From the chest into the purse of a family that begins.
    private static void Move(World world, int city, Entity person, long coins)
    {
        var given = Math.Min(coins, CoinRules.Of(world, city)!.Coins);
        CoinRules.Change(world, city, chest => chest with { Coins = chest.Coins - given });
        Purses.Give(world, person, given);
    }

    // When the coins do not last until the next looks, everybody earns less, and nobody stands without pay in the evening.
    private static void SetPay(World world, int city)
    {
        var chest = CoinRules.Of(world, city)!;
        var percent = PartOfPay(chest.Coins, Math.Max(chest.Yesterday.Due, Workers(world, city) * CoinRules.DayPay * CoinRules.Hundred / 4));
        if (percent == chest.Percent)
        {
            return;
        }
        CoinRules.Change(world, city, now => now with { Percent = percent, Today = now.Today with { Percent = Math.Min(now.Today.Percent, percent) } });
        if (percent < 100 && chest.Percent == 100)
        {
            News.Report(world, NoticeKind.LessPay, Severity.Warning, Ownership.Middle(world, city), city: city);
        }
    }

    /// <summary>The part of the pay that these coins can give, in percent. The forecast asks here too.</summary>
    /// <param name="coins">What lies in the chest.</param>
    /// <param name="full">The full pay of a day.</param>
    internal static int PartOfPay(long coins, long full)
    {
        var low = full * LowChest / 100;
        return low <= 0 || coins >= low ? 100 : (int)Math.Max(LeastPay, coins * 10 / low * 10);
    }

    private static int Workers(World world, int city) =>
        Ownership.All<Citizen>(world, city).Count(item => Body.IsAdult(item.Component, world.Now));

    private void LookForShops(World world, int city, Chest chest)
    {
        var shops = Shops.All(world, city);
        var number = shops.Aggregate(0L, (all, shop) => (all * 1_000_003) + shop.Id);
        if (number != chest.Shops)
        {
            CoinRules.Change(world, city, now => now with { Shops = number, ShopsSince = world.Now });
            chest = CoinRules.Of(world, city)!;
        }
        var left = HomesInBeat;
        foreach (var (home, _) in Ownership.All<Household>(world, city))
        {
            var isKnown = world.TryGet<NearShops>(home, out var near) && near.Asked >= chest.ShopsSince && world.Now - near.Asked < Calendar.TicksPerDay;
            if (!isKnown && left-- > 0)
            {
                world.Set(home, Shops.Look(world, ways, home, shops));
            }
        }
    }
}
