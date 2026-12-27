using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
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

    /// <summary>Below this, a city is in need: nobody takes its food, and more carriers bring some.</summary>
    public const int LittleFood = 300;

    /// <summary>For people in need, a city also goes down to this.</summary>
    private const int FoodToHelp = 300;

    /// <summary>The same in percent of what the city wants to have.</summary>
    private const int HelpReserve = FoodToHelp * 100 / FoodToSell;

    /// <summary>In percent of what the city wants to have. More than the most changes no decision.</summary>
    private const int Enough = 110;
    private const int MostShare = 300;

    /// <summary>With less than these loads on each side, a trade would end after some days.</summary>
    private const int LeastLoads = 6;

    /// <summary>Hungry people pay with things that they can miss for some time. In percent of what they want.</summary>
    private const int HungryReserve = 40;

    /// <summary>With so much, a city can pay two different trades with the same good.</summary>
    private const int Plenty = 200;

    /// <summary>A trade must help both cities together at least so much, to be worth the walk.</summary>
    private const int LeastHelp = 60;

    /// <summary>The trades of each day with the city of the player.</summary>
    private const int MostAgreements = 3;

    /// <summary>The trades that a city keeps with other neighbors. Most of its people have work at home.</summary>
    private const int MostAbroad = 2;
    private const int MostCarriersAbroad = 2;
    private const int MostLoads = 12;
    private const int MostHelp = 4;

    /// <summary>A city of usual greed takes a full load for a hundredth of this, in points of a grievance.</summary>
    internal const int PointsForLoad = 800;

    public static int Value(Good good) => GoodKinds.Of(good).Price;

    /// <summary>
    /// The exchange that helps both cities most, or null. The messengers have eyes: they know what the stores of the
    /// other city show.
    /// </summary>
    public static Agreement? Offer(World world, int city, int partner, int trust)
    {
        var open = world.All<Agreement>().Where(item => item.Component.Carrier == city && item.Component.Partner == partner)
            .Select(item => item.Component).ToArray();
        if (Outlook.Stores(world, city, partner) is not { } theirs)
        {
            return null; // Nobody knows what they have.
        }
        var ours = StoreNews.Look(world, city, city);
        var goods = GoodKinds.Traded.Select(good => (Good: good, Own: Share(ours, good), Other: Share(theirs, good))).ToArray();
        var (ourPeople, theirPeople) = (Culture.PeopleOf(world, city), Culture.PeopleOf(world, partner));
        var best = (Give: Good.None, Want: Good.None, Help: LeastHelp - 1);
        foreach (var give in goods)
        {
            foreach (var want in goods)
            {
                if (!ourPeople.Uses(want.Good) || !theirPeople.Uses(give.Good))
                {
                    continue; // An Egyptian city has no work for clay.
                }
                var own = give.Own - want.Own;
                var help = own + want.Other - give.Other + (CanFeed(give.Good) ? MostShare : 0);
                if ((give.Own >= Enough || CanFeed(give.Good)) && want.Other >= Enough && (own >= -LeastHelp || CanFeed(give.Good)) && help > best.Help
                    && Spare(ours, give.Good, CanFeed(give.Good) ? HelpReserve : 100) >= LeastLoads * Most(give.Good)
                    && Spare(theirs, want.Good, CanFeed(give.Good) ? HungryReserve : 100) >= LeastLoads * Most(want.Good)
                    && open.All(deal => deal.Brings.Good != want.Good && deal.Takes.Good != give.Good
                        && (deal.Takes.Good != want.Good || (deal.Brings.Good != give.Good && want.Other >= Plenty))))
                {
                    best = (give.Good, want.Good, help);
                }
            }
        }
        bool CanFeed(Good good) => IsFood(good) && IsHungry(theirs) && ours.FoodDays >= FoodToHelp;

        if (best.Give == Good.None)
        {
            return null;
        }
        // A friend gets a better price, and a stranger or the partner of a greedy city a worse one.
        var price = 100 + Math.Clamp(trust / 2, -20, 20) - ((Character.Of(world, city).Greed - 50) * 6 / 10);
        var takes = Most(best.Want);
        var brings = ((takes * Value(best.Want) * price / 100) + (Value(best.Give) / 2)) / Value(best.Give);
        if (brings > Most(best.Give))
        {
            takes = Math.Clamp(((takes * Most(best.Give)) + (brings / 2)) / brings, 1, takes);
            brings = Most(best.Give);
        }
        var offer = new Agreement(city, partner, new(best.Give, Math.Max(1, brings)), new(best.Want, takes), 1, false, world.Now, 0, 0);
        return offer with { Carriers = Math.Max(1, Party(world, offer).Carriers) };
    }

    /// <summary>The city has people for one more trade with the other one. The offer on the table does not count.</summary>
    public static bool HasRoom(World world, int city, int partner, int offer = 0)
    {
        var trades = world.All<Agreement>().Where(item => item.Component.Owed == 0 && item.Entity.Id != offer).Select(item => item.Component).ToArray();
        bool IsAbroad(Agreement deal) => deal.Carrier != Ownership.FirstCity && deal.Partner != Ownership.FirstCity;
        return city == Ownership.FirstCity || partner == Ownership.FirstCity
            ? trades.Count(deal => deal.IsBetween(city, partner)) < MostAgreements
            : !trades.Any(deal => deal.IsBetween(city, partner)) && trades.Count(deal => IsAbroad(deal) && (deal.Carrier == city || deal.Partner == city)) < MostAbroad;
    }

    /// <summary>
    /// The carriers who can go today, or the reason why nobody goes. They leave in each store what its city needs for
    /// itself. Only hungry people give more than that, for food.
    /// </summary>
    public static (int Carriers, Pause Pause) Party(World world, Agreement deal)
    {
        var (city, partner) = (deal.Carrier, deal.Partner);
        var people = Ownership.All<Needs>(world, city).Count;
        // A promise has a last day, so more people go.
        var usual = world.Has<Promise>(new(deal.Reason)) ? CarriersOfPromises(people) : partner == Ownership.FirstCity ? Math.Clamp(people / 10, 2, 7) : MostCarriersAbroad;
        if (deal is { Owed: > 0, Takes.Amount: 0 })
        {
            // The own people bring what the city promised in a deal.
            var ready = JourneySteps.InStores(world, city, deal.Brings.Good) / deal.Brings.Amount;
            return ready == 0 ? (0, Pause.TheyNeedTheirs) : (Math.Min(Math.Min(deal.Owed, ready), usual), Pause.None);
        }
        if (Outlook.Stores(world, city, partner) is not { } known)
        {
            return (0, Pause.WeNeedOurs); // Somebody must go and look first.
        }
        var ours = StoreNews.Look(world, city, city);
        if (deal.Owed > 0)
        {
            var owed = Math.Max(1, known.Held[deal.Takes.Good] / deal.Takes.Amount / 2);
            return (Math.Min(Math.Min(deal.Owed, owed), usual), Pause.None);
        }
        var isHungry = IsHungry(known);
        var isUrgent = isHungry && IsFood(deal.Brings.Good) && ours.FoodDays >= FoodToHelp;
        var own = Spare(ours, deal.Brings.Good, isUrgent ? HelpReserve : 100) / deal.Brings.Amount;
        var theirs = isHungry && IsFood(deal.Takes.Good) ? 0
            : Spare(known, deal.Takes.Good, isUrgent ? HungryReserve : 100) / deal.Takes.Amount;
        return own == 0 ? (0, Pause.TheyNeedTheirs)
            : theirs == 0 ? (0, Pause.WeNeedOurs)
            : (Math.Min(Math.Min(own, theirs), isUrgent ? Math.Clamp(people / 4, 3, 16) : usual), Pause.None);
    }

    /// <summary>So many people of a city of this size carry the goods of a deal on one day.</summary>
    internal static int CarriersOfPromises(int people) => Math.Clamp(people / 4, 3, 16);

    /// <summary>What the city itself can spare.</summary>
    internal static int Spare(World world, int city, Good good, int percent) => Spare(StoreNews.Look(world, city, city), good, percent);

    /// <summary>What lies in the stores and is over this part of what the city wants to have.</summary>
    private static int Spare(StoreNews stores, Good good, int percent)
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

    /// <summary>The neighbor sells this, so its mayor makes more of it.</summary>
    public static bool Sells(World world, int city, params Good[] goods) => world.All<Agreement>().Any(item =>
        item.Component.IsAgreed && item.Component.Carrier == city && goods.Contains(item.Component.Brings.Good));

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

    // A full load of the good that the city lacks most, out of those that the other one has.
    private static Load Useful(World world, int city, StoreNews? payer, int loads)
    {
        var ours = StoreNews.Look(world, city, city);
        var good = GoodKinds.Traded.OrderByDescending(item => payer?.Held[item] >= loads * Most(item))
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

    private static int Share(StoreNews stores, Good good) => Math.Min(MostShare, Level(stores, good));

    private static int Level(StoreNews stores, Good good) => good switch
    {
        _ when IsFood(good) => stores.FoodDays * 100 / FoodToSell,
        Good.Wood => stores.Wood * 100 * 100 / WoodToSell / stores.WantedWood,
        _ when GoodKinds.Of(good).KeepsFresh > 0 => stores.All[good] * 100 / ShelfRules.MostPots,
        _ => stores.All[good] * 100 / StoneToSell,
    };
}
