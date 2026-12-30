using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Living;
using Terra.Sim.Work;

namespace Terra.Sim.Diplomacy;

/// <summary>What a city lacks, what it can give, and what is fair.</summary>
internal static class Market
{
    /// <summary>A city keeps food for this time before it sells any, in hundredths of a day.</summary>
    private const int FoodToSell = 450;

    /// <summary>The part of the usual wood that a city keeps before it sells any, in percent. The cutters stop at the whole of it.</summary>
    private const int WoodToSell = 75;
    private const int StoneToSell = 30;

    /// <summary>Below this, a city is in need, and others offer it food.</summary>
    public const int LittleFood = 300;

    /// <summary>For people in need, a city also goes down to this.</summary>
    private const int FoodToHelp = 300;

    /// <summary>The same in percent of what the city wants to have.</summary>
    internal const int HelpReserve = FoodToHelp * 100 / FoodToSell;

    /// <summary>In percent of what the city wants to have. More than this changes no decision.</summary>
    private const int MostShare = 300;

    /// <summary>So many people fetch a payment for another neighbor. Most people of a city have work at home.</summary>
    private const int MostCarriersAbroad = 2;
    private const int MostLoads = 12;
    private const int MostHelp = 4;

    /// <summary>A city of usual greed takes a full load for a hundredth of this, in points of a grievance.</summary>
    internal const int PointsForLoad = 800;

    public static int Value(Good good) => GoodKinds.Of(good).Price;

    /// <summary>
    /// The carriers who can go today for what one city still owes the other one, or the reason why nobody goes.
    /// </summary>
    public static (int Carriers, Pause Pause) Party(World world, Agreement debt)
    {
        var (city, partner) = (debt.Carrier, debt.Partner);
        var people = Ownership.All<Needs>(world, city).Count;
        var most = Math.Min(debt.Owed, partner == Ownership.FirstCity ? Math.Clamp(people / 10, 2, 7) : MostCarriersAbroad);
        if (debt.Takes.Amount == 0)
        {
            var ready = JourneySteps.InStores(world, city, debt.Brings.Good) / debt.Brings.Amount;
            return ready == 0 ? (0, Pause.TheyNeedTheirs) : (Math.Min(ready, most), Pause.None);
        }
        return Outlook.Stores(world, city, partner) is { } known
            ? (Math.Min(Math.Max(1, known.Held[debt.Takes.Good] / debt.Takes.Amount / 2), most), Pause.None)
            : (0, Pause.WeNeedOurs); // Somebody must go and look first.
    }

    /// <summary>What the city itself can spare.</summary>
    internal static int Spare(World world, int city, Good good, int percent) => Spare(StoreNews.Look(world, city, city), good, percent);

    /// <summary>What lies in the stores and is over this part of what the city wants to have.</summary>
    internal static int Spare(StoreNews stores, Good good, int percent)
    {
        var share = Level(stores, good);
        return share <= percent ? 0 : (int)(stores.Held[good] * (long)(share - percent) / share);
    }

    /// <summary>What a warm friend brings each autumn: the good that we lack most, out of those that it can spare.</summary>
    public static Load? Present(World world, int city, int friend, int loads)
    {
        var (ours, theirs) = (StoreNews.Look(world, city, city), Outlook.Stores(world, city, friend));
        var good = GoodKinds.Traded.Where(item => Spare(ours, item, 100) >= loads * Most(item)).OrderBy(item => theirs == null ? 0 : Share(theirs, item))
            .ThenBy(item => item).FirstOrDefault(Good.None);
        return good == Good.None ? null : new(good, Most(good));
    }

    public static bool IsHungry(StoreNews stores) => stores.FoodDays < LittleFood;

    /// <summary>The news about the stores of the other city are older than one day, or there are none.</summary>
    public static bool IsOld(World world, int city, int other) =>
        !(world.Now - Outlook.Stores(world, city, other)?.Seen <= Calendar.TicksPerDay);

    /// <summary>The city still owes this to another one, so its mayor makes more of it.</summary>
    public static bool Owes(World world, int city, params Good[] goods) => world.All<Promise>().Any(item =>
        item.Component is { Left: > 0, Part.Kind: DealKind.Goods } && item.Component.Giver == city && goods.Contains(item.Component.Part.Load.Good));

    public static bool IsFood(Good good) => Needs.FoodIn(good) > 0;

    /// <summary>
    /// The payment for a wrong, in full loads of the good that is most useful here, out of those that the other city
    /// has. It follows the grievance and the value of the place, and a greedy city asks for more.
    /// </summary>
    public static (Load Load, int Loads) Price(World world, int city, StoreNews? payer, Grievance wrong)
    {
        var place = Outlook.Building(world, city, wrong.Offender, wrong.Place) is { } known ? Grievances.Weight(known.Building.Role) : 0;
        var loads = Math.Clamp((wrong.Points + place) * (50 + Character.Of(world, city).Greed) / PointsForLoad, 1, MostLoads);
        return (Useful(world, city, payer, loads), loads);
    }

    /// <summary>A friend pays one load for a year of the view, and a warm friend a half.</summary>
    public static Load PriceOfView(World world, int city, StoreNews? payer)
    {
        var load = Useful(world, city, payer, 1);
        return Relations.Of(world, city, payer?.Of ?? Ownership.FirstCity).Trust >= Relation.Warm ? load with { Amount = Math.Max(1, load.Amount / 2) } : load;
    }

    // A village has no use for blocks before it can build with them.
    private static bool CanUse(World world, int city, Good good) => GoodKinds.Of(good).Group != GoodGroup.Building || good == Good.Wood
        || Culture.PeopleOf(world, city) is var people && people.Buildings.Any(type => people.Of(type).Cost[good] > 0 && KnowledgeRules.Check(world, type, city) == Refusal.None);

    // A full load of the good that the city lacks most, out of those that the other one has.
    private static Load Useful(World world, int city, StoreNews? payer, int loads)
    {
        var ours = StoreNews.Look(world, city, city);
        var good = GoodKinds.Traded.Where(item => CanUse(world, city, item)).OrderByDescending(item => payer?.Held[item] >= loads * Most(item))
            .ThenBy(item => Share(ours, item)).ThenBy(item => item).First();
        return new(good, Most(good));
    }

    /// <summary>The help that the other city can spare: at most half of what its stores show.</summary>
    public static (Load Load, int Loads) Help(StoreNews giver, params Good[] goods)
    {
        var good = goods.OrderByDescending(item => giver.Held[item] / Most(item)).First();
        return (new(good, Most(good)), Math.Clamp(giver.Held[good] / Most(good) / 2, 1, MostHelp));
    }

    /// <summary>Food that hungry people can eat at once: the best one that lies in the stores.</summary>
    public static Load Meals(World world, int city)
    {
        var ready = GoodKinds.Foods.Where(item => GoodKinds.Of(item).Home == HomeUse.EachDay).ToArray();
        var good = ready.FirstOrDefault(item => JourneySteps.InStores(world, city, item) >= Most(item), ready[0]);
        return new(good, Most(good));
    }

    /// <summary>A small present from the fullest shelf.</summary>
    public static Load Present(StoreNews giver)
    {
        var good = GoodKinds.Traded.OrderByDescending(item => giver.Held[item] * 10 / Most(item)).ThenBy(item => item).First();
        return new(good, Math.Max(1, Most(good) / 2));
    }

    /// <summary>One load of a normal adult.</summary>
    public static int Most(Good good) => Hands.Empty.Room(good, 45);

    /// <summary>What the city itself has, in percent of what it wants to have.</summary>
    internal static int Share(World world, int city, Good good) => Share(StoreNews.Look(world, city, city), good);

    internal static int Share(StoreNews stores, Good good) => Math.Min(MostShare, Level(stores, good));

    /// <summary>A city that lacks a good counts it higher, and one that has too much counts it lower. In percent.</summary>
    internal static int Wish(StoreNews stores, Good good) => Share(stores, good) is var share && share < 60 ? 150 : share > 200 ? 70 : 100;

    private static int Level(StoreNews stores, Good good) => good switch
    {
        _ when IsFood(good) => stores.FoodDays * 100 / FoodToSell,
        Good.Wood => stores.Wood * 100 * 100 / WoodToSell / stores.WantedWood,
        _ when GoodKinds.Of(good).KeepsFresh > 0 => stores.All[good] * 100 / ShelfRules.MostPots,
        _ => stores.All[good] * 100 / StoneToSell,
    };
}
