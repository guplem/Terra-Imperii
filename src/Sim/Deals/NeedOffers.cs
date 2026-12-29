using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;

namespace Terra.Sim.Deals;

/// <summary>
/// The deal that a city offers because somebody needs something: it buys food, firewood or a material, or it sells food to
/// hungry people. The goods go one time. A need is a true cause, so the yearly limit of <see cref="Proposals"/> does not count.
/// </summary>
internal static class NeedOffers
{
    /// <summary>At most one such offer in this time to each city.</summary>
    internal const int Season = Calendar.TicksPerYear / 4;

    /// <summary>In hundredths of a day. After a bad harvest, a city acts before its people starve.</summary>
    internal const int HungryCity = 220;

    /// <summary>In hundredths of a day of winter.</summary>
    internal const int ColdCity = 150;

    /// <summary>So long before the winter, a cold city buys wood.</summary>
    private const int DaysForWood = 2 * Calendar.TicksPerDay;

    /// <summary>A hungry city buys so much that its food lasts so long. In hundredths of a day.</summary>
    private const int EnoughFood = 500;

    /// <summary>The city buys a material when it has less than the first number, and up to the second one.</summary>
    private const int LittleMaterial = 30;
    private const int EnoughMaterial = 40;

    /// <summary>In percent of what a city wants to have. People in need pay with things that they can miss for some time.</summary>
    private const int NeedReserve = 40;
    private const int UsualReserve = 100;

    /// <summary>Fewer stones are not worth the walk.</summary>
    private const int LeastMaterialLoads = 3;

    /// <summary>What somebody needs, and how many loads of it.</summary>
    private sealed record Need(Topic Topic, Good Good, int Loads)
    {
        public bool IsMaterial => Topic == Topic.Material;
    }

    /// <summary>So many loads for a need, and so many loads for them.</summary>
    /// <param name="Lack">How much the seller has of the payment already, in percent. A low number is a welcome payment.</param>
    private sealed record Swap(Need Need, int Loads, Good Paid, int Price, int Lack)
    {
        /// <summary>What it helps. Only goods for the same need are compared.</summary>
        public int Size => Loads * Feeds(Need.Good);
    }

    /// <summary>The city offered this deal because of a need. The topic says which one.</summary>
    public static bool IsNeed(Journey journey) => journey is { Purpose: Purpose.Propose, Topic: not Topic.None };

    /// <summary>The messenger with the offer, or null when nobody needs something or nobody can pay.</summary>
    /// <param name="world">The world.</param>
    /// <param name="city">The city that offers.</param>
    /// <param name="other">The city that hears it.</param>
    /// <param name="relation">What the first one feels about the other one.</param>
    /// <param name="isUrgent">Only for hunger and cold. A material can wait for the other words.</param>
    public static Journey? Choose(World world, int city, int other, Relation relation, bool isUrgent)
    {
        var deals = DealRules.Between(world, city, other);
        // A no is a no, also about food. A friend still brings a present.
        if (relation.NextOffer > world.Now || relation.Trust <= Character.Of(world, city).LeastTrust || deals.Count >= DealRules.Most || deals.Any(item => item.Deal.State == DealState.Offered)
            || Outlook.Stores(world, city, other) is not { } theirs)
        {
            return null;
        }
        var ours = StoreNews.Look(world, city, city);
        if (!isUrgent)
        {
            return Say(Buy(world, city, other, theirs, ours, Materials(world, city, ours)), false);
        }
        return Say(Buy(world, city, other, theirs, ours, Dangers(world, city, ours)), false) ?? Say(Sell(world, city, other, relation, ours, theirs), true);

        Journey? Say(Swap? swap, bool isSale)
        {
            if (swap is null)
            {
                return null;
            }
            DealParts goods = new([DealPart.Goods(swap.Need.Good, swap.Loads)]), price = new([DealPart.Goods(swap.Paid, swap.Price)]);
            var (gives, gets) = isSale ? (goods, price) : (price, goods);
            return DealTalks.Offer(world, city, other, gives, gets) is { } journey ? journey with { Topic = swap.Need.Topic } : null;
        }
    }

    private static Swap? Buy(World world, int city, int other, StoreNews theirs, StoreNews ours, IEnumerable<Need> needs)
    {
        var (we, they) = (Culture.PeopleOf(world, city), Culture.PeopleOf(world, other));
        // They say yes to a stranger for the usual price. Who lost their trust pays more.
        var pressed = 100 + (Math.Max(0, -Relations.Of(world, other, city).Trust) / 2);
        foreach (var topic in needs.Where(need => we.Uses(need.Good)).GroupBy(need => need.Topic).Select(some => some.ToArray()))
        {
            var all = topic.SelectMany(need => GoodKinds.Traded.Where(good => good != need.Good && they.Uses(good) && !(Market.IsFood(good) && Market.IsFood(need.Good))).Select(good =>
            {
                // Nobody gets warm by getting hungry.
                var reserve = need.IsMaterial || Market.IsFood(good) ? UsualReserve : NeedReserve;
                var percent = pressed * Market.Wish(theirs, need.Good) / Market.Wish(theirs, good);
                return Trade(need, Loads(theirs, need.Good, UsualReserve), good, Free(world, city, ours, good, reserve), percent, Market.Share(theirs, good));
            }));
            if (Best(all) is { } swap)
            {
                return swap;
            }
        }
        return null;
    }

    private static Swap? Sell(World world, int city, int other, Relation relation, StoreNews ours, StoreNews theirs)
    {
        // The own people come first.
        if (!Market.IsHungry(theirs) || Market.IsHungry(ours))
        {
            return null;
        }
        var (we, they) = (Culture.PeopleOf(world, city), Culture.PeopleOf(world, other));
        // A player decides alone what to miss. The judge of a computer city keeps the usual part.
        var payment = other == Ownership.FirstCity ? NeedReserve : UsualReserve;
        // A friend gets a better price, and the partner of a greedy city a worse one.
        var price = 100 - Math.Clamp(relation.Trust / 2, -20, 20) + ((Character.Of(world, city).Greed - 50) * 6 / 10);
        return Best(Foods(Topic.YourHunger, Outlook.People(world, city, other), theirs.FoodDays).Where(need => they.Uses(need.Good)).SelectMany(need => GoodKinds.Traded.Where(good => !Market.IsFood(good) && we.Uses(good))
            .Select(good => Trade(need, Free(world, city, ours, need.Good, Market.HelpReserve), good, Loads(theirs, good, payment), price * 100 / Market.Wish(ours, good), Market.Share(ours, good)))));
    }

    // Hunger comes before the cold. What another deal brings counts as if it were here.
    private static IEnumerable<Need> Dangers(World world, int city, StoreNews ours)
    {
        if (IsHungry(world, ours) && !IsFoodComing(world, city))
        {
            foreach (var need in Foods(Topic.Hungry, Ownership.All<Living.Needs>(world, city).Count, ours.FoodDays))
            {
                yield return need;
            }
        }
        if (IsCold(world, ours) && ToLoads(ours.WantedWood - ours.Wood - Coming(world, city, Good.Wood), Good.Wood) is > 0 and var logs)
        {
            yield return new(Topic.Cold, Good.Wood, logs);
        }
    }

    // A city without a place to dig still wants to build. The first material of the table is the stone.
    private static IEnumerable<Need> Materials(World world, int city, StoreNews ours)
    {
        foreach (var good in MaterialKinds.All.Select(kind => kind.Good))
        {
            if (DigTalks.Needs(world, city, good) && !DigRights.HasPlace(world, city, good) && ours.All[good] + Coming(world, city, good) is < LittleMaterial and var has)
            {
                yield return new(Topic.Material, good, ToLoads(EnoughMaterial - has, good));
            }
        }
    }

    /// <summary>The city needs food from others. On the first day of a game, each city thinks only of its own bread.</summary>
    public static bool IsHungry(World world, StoreNews ours) => ours.FoodDays < HungryCity && world.Now > Calendar.TicksPerDay;

    /// <summary>The winter is near, and the homes have too little wood for it. The answer and the carriers need some days, so the city thinks of it early.</summary>
    public static bool IsCold(World world, StoreNews ours) => !Clock.IsWinter(world.Now) && Clock.IsWinter(world.Now + DaysForWood) && ours.FuelDays < ColdCity;

    private static IEnumerable<Need> Foods(Topic topic, int people, int foodDays) => GoodKinds.Foods.Where(GoodKinds.Traded.Contains)
        .Select(good => new Need(topic, good, (((EnoughFood - foodDays) * people * Living.Needs.FoodPerDay / 100) + Feeds(good) - 1) / Feeds(good)));

    // The largest payment that both can agree on. A smaller one buys less.
    private static Swap? Trade(Need need, int mostLoads, Good paid, int mostPaid, int percent, int lack)
    {
        var (worth, coin) = (Worth(need.Good) * percent, Worth(paid) * 100);
        var loads = Math.Min(Math.Min(need.Loads, mostLoads), Math.Min(DealPart.MostLoads, Math.Min(mostPaid, DealPart.MostLoads) * coin / worth));
        return loads < (need.IsMaterial ? LeastMaterialLoads : 1) ? null : new(need, loads, paid, ((loads * worth) + coin - 1) / coin, lack);
    }

    // The payment that they lack most, out of those that buy nearly as much as the best one.
    private static Swap? Best(IEnumerable<Swap?> all)
    {
        var swaps = all.OfType<Swap>().ToArray();
        return swaps.Length == 0 ? null : swaps.Where(swap => swap.Size * 4 >= swaps.Max(other => other.Size) * 3).OrderBy(swap => swap.Lack).ThenByDescending(swap => swap.Size).First();
    }

    /// <summary>Somebody promised food or wood, so nobody begs for it.</summary>
    public static bool IsFoodComing(World world, int city) => GoodKinds.Foods.Any(good => Coming(world, city, good) > 0);

    public static bool IsWoodComing(World world, int city) => Coming(world, city, Good.Wood) > 0;

    private static int Coming(World world, int city, Good good) => world.All<Promise>().Select(item => item.Component)
        .Where(promise => promise.Taker == city && promise.Part.Kind == DealKind.Goods && promise.Part.Load.Good == good).Sum(promise => promise.Left * promise.Part.Load.Amount);

    private static int Loads(StoreNews stores, Good good, int reserve) => Market.Spare(stores, good, reserve) / Market.Most(good);

    // What the city promised to somebody is not free.
    private static int Free(World world, int city, StoreNews ours, Good good, int reserve) =>
        Math.Max(0, Market.Spare(ours, good, reserve) - DealRules.Owed(world, city, good, DealParts.None)) / Market.Most(good);

    private static int ToLoads(int units, Good good) => (Math.Max(0, units) + Market.Most(good) - 1) / Market.Most(good);

    private static int Worth(Good good) => Market.Most(good) * Market.Value(good);

    private static int Feeds(Good good) => Market.Most(good) * Math.Max(1, Living.Needs.FoodIn(good));
}
