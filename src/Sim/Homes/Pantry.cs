using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>The food and the wood of the homes, and the food of the whole city.</summary>
public static class Pantry
{
    /// <summary>The logs that a home burns in one day of winter, with some to spare.</summary>
    public const int LogsPerWinterDay = 5;

    /// <summary>The logs that a home burns in one whole winter.</summary>
    public const int LogsPerWinter = LogsPerWinterDay * Calendar.DaysPerSeason;

    /// <summary>The logs that a home keeps for the winter: one more than it burns.</summary>
    public const int WinterLogs = LogsPerWinter + 1;

    /// <summary>In winter, a home without wood calls louder than the oldest site: a wall can wait, and a cold child cannot.</summary>
    private const int ColdHome = 3_000;

    /// <summary>From this number on, <see cref="Hurry"/> means that somebody is hungry or cold soon.</summary>
    internal const int Hungry = 600;

    /// <summary>The most units that a home keeps: food for one day, and wood from autumn to the end of winter.</summary>
    internal static int Limit(Household household, Good good, long now) => GoodKinds.Of(good).Home switch
    {
        HomeUse.EachDay => household.People * Needs.FoodPerDay / Needs.FoodIn(good),
        HomeUse.Fresh => household.People,
        HomeUse.WorseTimes => household.EatsGrain ? household.People + 1 : 0,
        HomeUse.Winter => Clock.SeasonOf(now) >= Season.Autumn ? WinterLogs : 0,
        HomeUse.Kept => 1,
        _ => 0,
    };

    /// <summary>The logs that keep a home warm for this winter, or for the rest of it.</summary>
    internal static int WinterNeed(long now)
    {
        return ((LogsPerWinterDay * WinterLeft(now)) + Calendar.TicksPerDay - 1) / Calendar.TicksPerDay;
    }

    internal static bool Wants(Household household, Good good, int held, long now) => held < Least(household, good, now);

    /// <summary>Carriers come when half is gone. Else somebody walks through the village for each loaf.</summary>
    internal static int Least(Household household, Good good, long now)
    {
        var limit = Limit(household, good, now);
        return limit == 0 || GoodKinds.Of(good).Home == HomeUse.Winter ? limit : (limit / 2) + 1;
    }

    /// <summary>How much louder than other needs a home calls, in the cost of a way.</summary>
    internal static int Hurry(World world, Entity home, Good good)
    {
        if (!world.TryGet<Household>(home, out var household))
        {
            return 0;
        }
        var held = world.Get<Stock>(home).Held;
        if (GoodKinds.Of(good).Home == HomeUse.Winter)
        {
            // In winter, a home with the logs of one day is not cold. Else half of the homes would call before each site for a whole season.
            return Clock.IsWinter(world.Now) ? held[good] >= LogsPerWinterDay ? 200 : ColdHome
                : held[good] >= WinterLogs / 2 ? 200 : 800;
        }
        if (GoodKinds.Of(good).Home == HomeUse.Kept)
        {
            return 0;
        }
        var meals = 0;
        foreach (var food in GoodKinds.Foods)
        {
            meals += held[food];
        }
        return meals < household.People ? Hungry : 0;
    }

    /// <summary>The home has no meal for all, or no wood in the winter. This comes before each site.</summary>
    internal static bool IsInNeed(World world, Entity home) =>
        Hurry(world, home, Good.Bread) >= Hungry || (Clock.IsWinter(world.Now) && Hurry(world, home, Good.Wood) >= ColdHome);

    /// <summary>The own home, if it has room for these goods. Only who cooks brings water there: the jar of a baker is for the oven.</summary>
    internal static Entity? OwnHome(World world, Entity person, Good good) =>
        good != Good.Water && world.TryGet<Resident>(person, out var resident) && world.Has<Household>(new(resident.Home))
            && Storage.Room(world, new(resident.Home), good) > 0
                ? new Entity(resident.Home)
                : null;

    /// <summary>
    /// For how long the food of the city lasts, in hundredths of a day. The meals that people already ate count too:
    /// else the number jumps each evening.
    /// </summary>
    public static int FoodDays(World world, int guests = 0, int city = Ownership.FirstCity)
    {
        var need = guests * Needs.FoodPerDay;
        var food = Food(world, city);
        foreach (var (person, needs) in Ownership.All<Needs>(world, city))
        {
            food += needs.Food;
            var isAdult = Body.IsAdult(world.Get<Citizen>(person), world.Now);
            need += isAdult ? Needs.FoodPerDay : Needs.FoodPerDay * 3 / 5;
        }
        return need == 0 ? 0 : (int)Math.Min(100_000, food * 100L / need);
    }

    /// <summary>For how many days of winter the wood lasts, in hundredths of a day.</summary>
    public static int FuelDays(World world, int city = Ownership.FirstCity)
    {
        var need = Ownership.All<Household>(world, city).Count * LogsPerWinterDay;
        return need == 0 ? 0 : Math.Min(100_000, Wood(world, city) * 100 / need);
    }

    /// <summary>
    /// The logs that the homes still need for the winter, or for the rest of it. With enough wood, it is below zero. The work of the
    /// people follows it. The player reads <see cref="MissingWinterLogs"/>.
    /// </summary>
    public static int MissingFuel(World world, int city = Ownership.FirstCity) => FireNeed(world, city) - Wood(world, city);

    /// <summary>The same with <see cref="SafeLogs"/>: a site carries away the wood of the winter, and the player hears of it in time.</summary>
    public static int MissingWinterLogs(World world, int city = Ownership.FirstCity) => FireNeed(world, city) - SafeLogs(world, city);

    /// <summary>
    /// The logs that stay for the fires when each open site took what it still needs. What lies in a home is safe, because nobody
    /// takes it from there for a wall.
    /// </summary>
    public static int SafeLogs(World world, int city = Ownership.FirstCity)
    {
        var atHome = Ownership.All<Household>(world, city).Sum(item => world.Get<Stock>(item.Entity).Held[Good.Wood]);
        return atHome + Math.Max(0, Wood(world, city) - atHome - ForSites(world, city));
    }

    /// <summary>The logs that the open sites still take.</summary>
    public static int ForSites(World world, int city = Ownership.FirstCity) =>
        Ownership.All<Site>(world, city).Sum(item => Math.Max(0, Storage.Room(world, item.Entity, Good.Wood)));

    /// <summary>The logs that this number of homes burns in one whole winter, with some to spare.</summary>
    public static int WholeWinter(int homes) => FireNeed(homes, Calendar.TicksPerSeason);

    private static int FireNeed(World world, int city) =>
        FireNeed(Ownership.All<Household>(world, city).Count, WinterLeft(world.Now));

    // The rest of this winter, or the whole next one.
    private static int WinterLeft(long now) => Clock.IsWinter(now) ? Calendar.TicksPerSeason - Clock.TimeOfSeason(now) : Calendar.TicksPerSeason;

    private static int FireNeed(int homes, int ticks) => (int)((long)homes * LogsPerWinterDay * ticks / Calendar.TicksPerDay);

    /// <summary>
    /// Some home still needs more logs for this winter than lie free in the city. The logs in another home or beside the
    /// fire of a workplace are not free: a full home gives none to the cold one next to it.
    /// </summary>
    internal static bool LacksFuel(World world, int city)
    {
        var need = WinterNeed(world.Now);
        var (lacks, kept) = (0, 0);
        foreach (var (home, _) in Ownership.All<Household>(world, city))
        {
            var held = world.Get<Stock>(home).Held[Good.Wood];
            (lacks, kept) = (lacks + Math.Max(0, need - held), kept + held);
        }
        return lacks > 0 && lacks > Wood(world, city) - kept - WorkFire.Beside(world, city);
    }

    /// <summary>
    /// The logs that the homes take from the stores soon, before a new site gets them. They begin with the autumn, so the end
    /// of the summer counts too. Some homes wait, so it is not all that they miss.
    /// </summary>
    internal static int WinterWishes(World world, int city, Ledger ledger)
    {
        if (Clock.SeasonOf(world.Now + (Calendar.TicksPerDay / 3)) < Season.Autumn && Clock.SeasonOf(world.Now) < Season.Autumn)
        {
            return 0;
        }
        var missing = Ownership.All<Household>(world, city).Sum(item => Math.Max(0, WinterLogs - world.Get<Stock>(item.Entity).Held[Good.Wood] - ledger.Coming(item.Entity, Good.Wood)));
        return missing * 3 / 5;
    }

    /// <summary>All the wood that can go into a fire.</summary>
    public static int Wood(World world, int city = Ownership.FirstCity) => Count(world, city, Good.Wood);

    // The same places as in `Count`, but one look for all foods. The rules ask this many times in a tick.
    private static long Food(World world, int city)
    {
        var food = 0L;
        foreach (var (entity, stock) in Ownership.All<Stock>(world, city))
        {
            food += world.Has<Site>(entity) ? 0 : Needs.FoodIn(stock.Held) - (world.TryGet<Deals.Gathered>(entity, out var kept) ? Needs.FoodIn(Promised(world, entity, kept)) : 0);
        }
        foreach (var (_, pile) in Ownership.All<Pile>(world, city))
        {
            food += (long)pile.Amount * Needs.FoodIn(pile.Good);
        }
        foreach (var (_, hands) in Ownership.All<Hands>(world, city))
        {
            food += (long)hands.Holds(hands.Load) * Needs.FoodIn(hands.Load);
        }
        foreach (var (_, basket) in Ownership.All<Basket>(world, city))
        {
            food += Needs.FoodIn(basket.Held);
        }
        foreach (var (_, carrier) in Ownership.All<Carrier>(world, city))
        {
            food += (long)carrier.Holds(carrier.Load) * Needs.FoodIn(carrier.Load);
        }
        return food;
    }

    private static Amounts Promised(World world, Entity square, Deals.Gathered kept) =>
        Amounts.Of([.. GoodKinds.Foods.Where(food => kept.Calls[food] > 0).Select(food => (food, Deals.Squares.Kept(world, square, food)))]);

    /// <summary>All units of the good in the city that are not part of a site or of a deal.</summary>
    internal static int Count(World world, int city, Good good)
    {
        var all = 0;
        foreach (var (entity, stock) in Ownership.All<Stock>(world, city))
        {
            // The logs of a site are already walls, and the grain in a mill is on its way to be bread.
            // What waits in a square is for a neighbor.
            all += world.Has<Site>(entity) ? 0 : stock.Held[good] - Deals.Squares.Kept(world, entity, good);
        }
        foreach (var (_, pile) in Ownership.All<Pile>(world, city))
        {
            all += pile.Good == good ? pile.Amount : 0;
        }
        foreach (var (_, hands) in Ownership.All<Hands>(world, city))
        {
            all += hands.Holds(good);
        }
        foreach (var (_, basket) in Ownership.All<Basket>(world, city))
        {
            all += basket.Held[good];
        }
        foreach (var (_, carrier) in Ownership.All<Carrier>(world, city))
        {
            all += carrier.Holds(good);
        }
        return all;
    }
}
