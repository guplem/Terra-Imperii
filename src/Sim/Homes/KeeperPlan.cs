using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>What the keeper of a home fetches, and where. One walk brings all that the place has and the arms can carry.</summary>
internal sealed class KeeperPlan(World world, Ways ways, Ledger ledger, NeedPlan needs, Terms terms, OwnHands land)
{
    /// <summary>One log burns for a long time, so nobody walks for a single one.</summary>
    private const int FewLogs = Terms.FewLogs;

    /// <summary>A place with more of the wanted goods is worth this much more way, in the cost of a way.</summary>
    private const int FullerBasket = 300;

    /// <summary>With the first goods in the basket, another place is worth this much more way.</summary>
    private const int Detour = 400;

    private static readonly Good[] ForHomes = [.. GoodKinds.All.Where(good => GoodKinds.Of(good).Home != HomeUse.None)
        .OrderByDescending(good => GoodKinds.Of(good).Meal?.Mood ?? int.MinValue)];

    private readonly Dictionary<int, Good?> _plain = [];

    /// <summary>
    /// The next walk for the own home, or null. It promises nothing yet. A keeper with a job asks only while the own
    /// workplace has nothing to do, so no workplace waits for it.
    /// </summary>
    public Errand? Find(Entity person)
    {
        if (Keepers.HomeOf(world, person) is not { } home || !world.TryGet<Household>(home, out var household))
        {
            return null;
        }
        var held = world.Get<Stock>(home).Held;
        var here = Cell.Of(world.Get<Position>(person));
        // Without a way home, the goods would go out of the store and back into it for ever.
        if (!ways.CanReach(world, here, Actions.Reach.Goal(world, home)))
        {
            return null;
        }
        var plain = Plain(home, household);
        var logs = Missing(home, household, held, Good.Wood);
        var isHungry = IsHungry(home, household, held);

        // A cold home comes first, then an empty table, then the wood for later.
        var foodFirst = isHungry && !(Clock.IsWinter(world.Now) && Pantry.Hurry(world, home, Good.Wood) >= Pantry.Hungry);
        if (!foodFirst && land.Rest(person, home, logs) is { } rest)
        {
            return rest;
        }
        if (foodFirst && Meal() is { } meal)
        {
            return meal;
        }
        var places = needs.Places(Cities.Ownership.Of(world, person));
        var call = Loudest(here, home, household, held);
        var store = call is { } wanted ? Place(here, home, household, held, wanted, places) : null;
        if ((call ?? (logs >= FewLogs ? Good.Wood : null)) is { } need && (need == Good.Wood || GoodKinds.Of(need).Meal != null)
            && land.Instead(person, home, need, Missing(home, household, held, need), store) is { } own)
        {
            return own;
        }
        // A family that cannot pay looks at the land some time before it goes for the food of the city.
        if (call is null && plain is { } food && Missing(home, household, held, food) is > 0 and var meals
            && land.Instead(person, home, food, meals, Place(here, home, household, held, food, places)) is { } early)
        {
            return early;
        }
        if (call is not { } loud || store is not { } from)
        {
            return foodFirst ? land.Rest(person, home, logs) : isHungry ? Meal() : null;
        }
        var (list, spent) = (Amounts.Empty, 0L);
        Add(loud);
        foreach (var good in ForHomes)
        {
            if (good != loud)
            {
                Add(good);
            }
        }
        return list.Total == 0 ? null : new(ErrandKind.Fetch, home.Id, from.Id, loud, list[loud]) { List = list };

        // No store has food that the family can fetch, so only the land can still give some.
        Errand? Meal() => GoodKinds.Foods.Any(food => HasSome(here, home, food)) ? null
            : land.Instead(person, home, Good.Bread, Missing(home, household, held, Good.Bread), null);

        void Add(Good good)
        {
            if (!places.Contains((from, good, Actions.Reach.Goal(world, from))) || !IsFor(home, from, good))
            {
                return;
            }
            var most = Math.Min(Takes(home, household, held, from, good, spent), Basket.Room(world, person, list, good));
            if (most > 0)
            {
                (list, spent) = (list.With(good, most), spent + terms.Cost(home, good, most, from));
            }
        }
    }

    /// <summary>
    /// The same walk with one more stop, or null. The basket is packed, and another place near the way home has a good
    /// that the home lacks too, such as the store behind the bakery.
    /// </summary>
    public Errand? More(Entity person, Errand walk)
    {
        var home = new Entity(walk.To);
        if (Keepers.HomeOf(world, person) != home || !world.TryGet<Household>(home, out var household))
        {
            return null;
        }
        var basket = Basket.Of(world, person);
        var held = world.Get<Stock>(home).Held;
        var here = Cell.Of(world.Get<Position>(person));
        var door = Actions.Reach.Goal(world, home);
        Plain(home, household);
        var places = needs.Places(Cities.Ownership.Of(world, person));
        foreach (var good in ForHomes)
        {
            var most = Math.Min(Payable(home, household, held, good), Basket.Room(world, person, basket, good));
            if (basket[good] > 0 || most <= 0)
            {
                continue;
            }
            var near = new Closest(world, ways, here);
            foreach (var place in places)
            {
                if (place.Good == good && place.From.Id != walk.From && ledger.Available(place.From, good) > 0 && IsFor(home, place.From, good))
                {
                    near.See(place.From, place.At);
                }
            }
            if (near.Best() is not { } stop || stop.Cost + ways.Distance(world, stop.At, door) > ways.Distance(world, here, door) + Detour)
            {
                continue;
            }
            var units = Math.Min(most, Takes(home, household, held, stop.Place, good, 0));
            if (units <= 0)
            {
                continue;
            }
            ledger.Add(walk with { From = stop.Place.Id, List = Amounts.Of((good, units)) }, Hands.Empty);
            return walk with { From = stop.Place.Id, List = basket.With(good, units) };
        }
        return null;
    }

    /// <summary>The units of this good that a home takes now, from everybody who brings some. A child and a carrier ask here.</summary>
    public int Wishes(Entity home, Good good)
    {
        if (!world.TryGet<Household>(home, out var household))
        {
            return 0;
        }
        Plain(home, household);
        return Math.Max(0, Payable(home, household, world.Get<Stock>(home).Held, good));
    }

    private int Takes(Entity home, Household household, Amounts held, Entity from, Good good, long spent) =>
        Math.Min(Math.Min(Payable(home, household, held, good, spent, from), terms.Most(home, from, good)), ledger.Available(from, good));

    // Not each person has a meal at home, also when all food arrives that is on the way.
    private bool IsHungry(Entity home, Household household, Amounts held) =>
        Pantry.Hurry(world, home, Good.Bread) >= Pantry.Hungry && GoodKinds.Foods.Sum(food => held[food] + ledger.Coming(home, food)) < household.People;

    // The good that starts the walk: the wood of a cold home, then the best food that runs out, then the wood for later.
    // A good that nobody can fetch now never hides another one.
    private Good? Loudest(Cell here, Entity home, Household household, Amounts held)
    {
        Good? later = null;
        foreach (var good in ForHomes)
        {
            var missing = Payable(home, household, held, good);
            if (missing <= 0)
            {
                continue;
            }
            if (GoodKinds.Of(good).Home == HomeUse.Winter)
            {
                if (Pantry.Hurry(world, home, good) >= Pantry.Hungry && HasSome(here, home, good))
                {
                    return good;
                }
                later ??= missing >= FewLogs && HasSome(here, home, good) ? good : null;
            }
            else if (later is null or Good.Wood && IsLow(home, household, held, good) && HasSome(here, home, good))
            {
                later = good;
            }
        }
        return later;
    }

    private bool HasSome(Cell here, Entity home, Good good)
    {
        foreach (var place in needs.Places(Cities.Ownership.Of(world, home)))
        {
            if (place.Good == good && ledger.Available(place.From, good) > 0 && IsFor(home, place.From, good) && ways.CanReach(world, here, place.At))
            {
                return true;
            }
        }
        return false;
    }

    // The units that the home lacks. What the city gives for nothing is only what the family needs: the meals of a day in the
    // plainest food, and the wood that keeps it warm this winter.
    private int Missing(Entity home, Household household, Amounts held, Good good, Entity? from = null)
    {
        // What is in the pot is a part of the food of this day.
        var has = held[good] + ledger.Coming(home, good)
            + (GoodKinds.Of(good).Home is HomeUse.EachDay or HomeUse.WorseTimes ? held[Good.Stew] * Needs.FoodIn(Good.Stew) / Needs.FoodIn(good) : 0);
        if (GoodKinds.Of(good).Meal is not null && PlainOf(home) is { } plain)
        {
            return good != plain ? 0 : (int)Math.Min(Pantry.Limit(household, good, world.Now) - has, (MealsLeft(home, household, held) + Needs.FoodIn(good) - 1) / Needs.FoodIn(good));
        }
        return !IsGiven(home, good, from) ? Pantry.Limit(household, good, world.Now) - has
            : good == Good.Wood ? (Clock.IsWinter(world.Now) ? Pantry.WinterNeed(world.Now) : Pantry.Limit(household, good, world.Now)) - has
            : 0;
    }

    // The same, but not more than the family can pay with what is left in the purse.
    private int Payable(Entity home, Household household, Amounts held, Good good, long spent = 0, Entity? from = null)
    {
        var isGiven = GoodKinds.Of(good).Meal is not null ? PlainOf(home) is not null : IsGiven(home, good, from);
        var missing = Missing(home, household, held, good, from);
        return isGiven || missing <= 0 ? missing : Math.Min(missing, IsNice(home, good) ? terms.Enjoys(home, good, spent, from) : terms.Affords(home, good, spent, from));
    }

    private bool IsGiven(Entity home, Good good, Entity? from) => from is { } place ? terms.IsGiven(home, good, place) : terms.IsGiven(home, good);

    // The family may go there for it, and the walk is worth it.
    private bool IsFor(Entity home, Entity from, Good good) => terms.MayTake(home, from, good)
        && ((GoodKinds.Of(good).Meal is not null && PlainOf(home) is not null) || terms.CanPay(home, from, good, IsNice(home, good)));

    // Meat is no comfort when the city has nothing else to eat.
    private bool IsNice(Entity home, Good good) => GoodKinds.Of(good) is { IsComfort: true } kind
        && (kind.Meal is null || needs.Places(Cities.Ownership.Of(world, home)).Exists(place => GoodKinds.Of(place.Good) is { Meal: not null, IsComfort: false }));

    // The food that a home lacks for one day.
    private long MealsLeft(Entity home, Household household, Amounts held)
    {
        var left = (long)household.People * Needs.FoodPerDay;
        foreach (var food in GoodKinds.Foods)
        {
            left -= (long)(held[food] + ledger.Coming(home, food)) * Needs.FoodIn(food);
        }
        return Math.Max(0, left);
    }

    private bool IsLow(Entity home, Household household, Amounts held, Good good) => PlainOf(home) is not null
        ? IsHungry(home, household, held) || MealsLeft(home, household, held) * 2 >= (long)household.People * Needs.FoodPerDay
        : Pantry.Wants(household, good, held[good] + ledger.Coming(home, good), world.Now);

    private Good? PlainOf(Entity home) => _plain.GetValueOrDefault(home.Id);

    // The food that the city gives to this home, or null when the home buys what it likes. It is the plainest one near the home,
    // and dear food only when nothing else is left.
    private Good? Plain(Entity home, Household household)
    {
        if (_plain.TryGetValue(home.Id, out var known))
        {
            return known;
        }
        var (door, isGiven) = (Actions.Reach.Goal(world, home), terms.IsGiven(home, Good.Grain));
        if (!isGiven && (!terms.HasPrice(home, Good.Grain) || GoodKinds.Foods.Any(food => terms.Affords(home, food) > 0 && HasSome(door, home, food))))
        {
            return _plain[home.Id] = null;
        }
        var held = world.Get<Stock>(home).Held;

        // The home gets its shelf for grain at the next look of the city, a moment later. Until then a sack finds no room there.
        var plain = needs.Plainest(Cities.Ownership.Of(world, home), door,
            (from, food) => Pantry.Limit(household, food, world.Now) > held[food] + ledger.Coming(home, food) && ledger.Available(from, food) > 0 && terms.MayTake(home, from, food));
        return _plain[home.Id] = isGiven && !household.EatsGrain ? Good.None : plain?.Good ?? (isGiven ? Good.None : null);
    }

    // The nearest place with the good, or one that is a little farther and has more of the list.
    private Entity? Place(Cell here, Entity home, Household household, Amounts held, Good loud, List<(Entity From, Good Good, Cell At)> places)
    {
        var near = new Closest(world, ways, here);
        Dictionary<int, int> kinds = [];
        foreach (var place in places)
        {
            if (Missing(home, household, held, place.Good) <= 0 || ledger.Available(place.From, place.Good) <= 0 || !IsFor(home, place.From, place.Good))
            {
                continue;
            }
            kinds[place.From.Id] = kinds.GetValueOrDefault(place.From.Id) + 1;
            if (place.Good == loud)
            {
                near.See(place.From, place.At);
            }
        }
        if (near.Best() is not { } best)
        {
            return null;
        }
        var fuller = new Closest(world, ways, here);
        foreach (var place in places)
        {
            if (place.Good == loud && ledger.Available(place.From, loud) > 0 && kinds.GetValueOrDefault(place.From.Id) > kinds[best.Place.Id] && IsFor(home, place.From, loud))
            {
                fuller.See(place.From, place.At);
            }
        }
        return fuller.Best() is { } more && more.Cost <= (best.Cost * 2) + FullerBasket ? more.Place : best.Place;
    }
}
