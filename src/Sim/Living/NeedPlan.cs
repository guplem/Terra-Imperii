using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Sim.Living;

/// <summary>Decides when a person stops the work to eat, drink, sleep, get warm or dress.</summary>
internal sealed class NeedPlan(World world, Ways ways, Ledger ledger, Springs springs, Foraging foraging, Terms terms)
{
    // In the evening, a person eats and drinks a little earlier, and then sleeps through the night.
    private const int EveningFood = 700;
    private const int EveningWater = 600;

    // Soldiers who go to another city find no well and no bread there, and must not turn back for them.
    private const int DepartureWater = 850;
    private const int Exhausted = 100;
    private const int Chilly = 300;
    private const int Rested = 500;
    private const int WarmAgain = 700;

    /// <summary>A person who fetches food takes some for the family too: twelve loaves.</summary>
    private const int Basket = 1_800;
    private const int LogsInHurry = 2;

    /// <summary>Between two people who go to bed.</summary>
    private const int BedStep = Calendar.TicksPerDay / 150;

    private List<int>? _clothed;
    private readonly Dictionary<int, List<(Entity From, Good Good, Cell At)>> _sources = [];

    /// <summary>The errand for the most urgent need, or null when the person can go on.</summary>
    public Errand? Choose(Entity person, Errand? now)
    {
        if (!world.TryGet<Needs>(person, out var needs) || now?.Kind is ErrandKind.Eat or ErrandKind.Drink or ErrandKind.Dress)
        {
            return null;
        }
        var hands = world.Get<Hands>(person);
        var home = world.TryGet<Resident>(person, out var resident) ? new Entity(resident.Home) : default;
        var isFuel = now is { Good: Good.Wood } && home != default && now.To == home.Id;
        if ((now?.Kind == ErrandKind.Haul && (hands.Holds(now.Good) > 0 || isFuel)) || (now?.Kind == ErrandKind.Fetch && isFuel) || world.Has<Basket>(person))
        {
            // Goods in the hands go to their place first. Only thirst cannot wait, and a drink needs no free hand.
            // The way to the wood counts too: else a cold person turns back to bed at the door of the store, for ever.
            return needs.Water < Needs.Urgent ? Drink(person) : null;
        }
        var isOnTheWayToFood = now?.Kind == ErrandKind.Gather && needs.Food < Needs.Low && IsFood(now.To) && Meal(person) is null;
        var urgent = (needs.Water < Needs.Urgent ? Drink(person) : null)
            ?? (needs.Food < Needs.Urgent && !isOnTheWayToFood ? Eat(person) : null)
            ?? (needs.Warmth < Needs.Urgent && !Hearth.HasFuel(world, home) ? Heat(person, needs, home, false) : null);
        if (urgent != null || now?.Kind is ErrandKind.Sleep or ErrandKind.Warm)
        {
            return urgent;
        }
        if (home != default && Wounds.NeedsBed(world, person, needs))
        {
            return new(ErrandKind.Sleep, home.Id);
        }
        var isBedtime = IsBedtime(world, person);
        if (isOnTheWayToFood && !isBedtime)
        {
            return DrinkInTime(person, needs);
        }
        if (now is { Kind: ErrandKind.Haul, By: not 0 } && Carriers.Holds(world, person, now.Good) > 0 && needs.Sleep >= Exhausted && !(isBedtime && Clock.IsWinter(world.Now)))
        {
            // A full cart goes to its place before a small hunger. In real need it can stay on the road, because nobody
            // must hold it.
            return null;
        }
        var raid = Diplomacy.Raids.StageOf(world, person);
        if (raid == Diplomacy.RaidStage.March && !isBedtime)
        {
            return null;
        }
        // The hands must be free for a meal, so it comes before the weapon.
        var leaves = raid == Diplomacy.RaidStage.Gather;
        var eats = isBedtime || (leaves && hands.Weapon == Good.None);
        return (needs.Water < (leaves ? DepartureWater : isBedtime ? EveningWater : 0) ? Drink(person) : DrinkInTime(person, needs))
            ?? (needs.Food < (eats ? EveningFood : Needs.Low) ? Eat(person) : null)
            ?? Heat(person, needs, home, isBedtime)
            ?? (isBedtime || needs.Sleep < Exhausted ? new Errand(ErrandKind.Sleep, home.Id) : null)
            ?? (now == null ? Dress(person, hands) : null);
    }

    /// <summary>Not everybody goes to bed at the same moment.</summary>
    public static bool IsBedtime(World world, Entity person) =>
        Clock.IsNight(world.Now) && Clock.TimeOfDay(world.Now) >= Bedtime(world, person);

    /// <summary>It is true once in a winter night. A walk to work ends then, because who starts a long one at sunset freezes.</summary>
    public static bool IsColdBedtimeNow(World world, Entity person) =>
        Clock.IsWinter(world.Now) && Clock.TimeOfDay(world.Now) - Bedtime(world, person) is >= 0 and < NeedSystem.Interval;

    // With warm clothes, the walk home in the dark is no danger, so the winter day is longer.
    internal static int Bedtime(World world, Entity person) =>
        Clock.NightStart + (person.Id % 7 * BedStep) + (Clock.IsWinter(world.Now) && Garment.IsWarm(world, person) ? Garment.LongerDay : 0)
        // The best of a feast is its fire in the first dark, so the meal and the bed wait for it.
        + (world.TryGet<Visit>(person, out var visit) && visit.Deed == Deed.Celebrate ? StageFeast.Late : 0);

    /// <summary>A person sleeps until the morning, and longer after a bad night.</summary>
    public static bool StaysInBed(World world, Entity person, Needs needs) =>
        Clock.IsNight(world.Now) || needs.Sleep < Rested || Wounds.NeedsBed(world, person, needs);

    public static bool StaysAtTheFire(World world, Entity person, Entity home, Needs needs) =>
        Clock.IsWinter(world.Now) && (needs.Warmth < WarmAgain || WetRules.IsSoaked(world, person)) && Hearth.HasFuel(world, home);

    private Errand? Drink(Entity person) =>
        springs.Nearest(world, Cell.Of(world.Get<Position>(person)), Ownership.Of(world, person)) is { } water
            ? new(ErrandKind.Drink, water.Well.Id)
            : null;

    // Far from water, a person goes back earlier: the way takes water too.
    private Errand? DrinkInTime(Entity person, Needs needs)
    {
        if (needs.Water >= Needs.Low + Needs.Urgent
            || springs.Nearest(world, Cell.Of(world.Get<Position>(person)), Ownership.Of(world, person)) is not { } water)
        {
            return null;
        }
        return needs.Water < Math.Max(Needs.Low, Needs.Urgent + (water.Cost / 6)) ? new(ErrandKind.Drink, water.Well.Id) : null;
    }

    private Errand? Eat(Entity person) => Meal(person) is not { } meal ? (IsSated(person) ? null : Forage(person)) : meal.From == 0 ? meal : Promise(person, meal);

    // A bowl of porridge is large, so in the evening it can be too much for somebody who gets the food of the city. That is no
    // hunger, and nobody looks for bushes at bedtime.
    private bool IsSated(Entity person) =>
        world.Get<Needs>(person).Food >= Needs.Low && terms.IsFed(person, Cell.Of(world.Get<Position>(person)));

    // With no food in the city, a person eats what the land gives.
    private Errand? Forage(Entity person)
    {
        if (foraging.Food(world, person, id => ledger.Claims(id) > 0) is not { } source)
        {
            return null;
        }
        var errand = new Errand(ErrandKind.Gather, source.Id);
        ledger.Add(errand, Hands.Empty);
        return errand;
    }

    private bool IsFood(int source) => world.TryGet<Wild>(new(source), out var wild) && GoodKinds.Of(wild.Kind.Good).Meal != null;

    /// <summary>The next meal of this person, which nobody promised yet, or null when there is no food.</summary>
    internal Errand? Meal(Entity person)
    {
        var (needs, hands) = (world.Get<Needs>(person), world.Get<Hands>(person));
        if (needs.Appetite(hands.Load) > 0)
        {
            return new(ErrandKind.Eat, 0, 0, hands.Load, hands.Amount);
        }
        var home = world.TryGet<Resident>(person, out var resident) ? new Entity(resident.Home) : default;
        var here = Cell.Of(world.Get<Position>(person));
        var isAtHome = home != default && world.TryGet<Building>(home, out var building)
            && ways.CanReach(world, here, building.Entrance) && !EatsNearer(person, here, building.Entrance);
        if (isAtHome && Other(needs, home) is { } other)
        {
            return new(ErrandKind.Eat, 0, home.Id, other, 1);
        }
        if (terms.IsFed(person, here))
        {
            return Given();
        }
        var isTooDear = false;
        foreach (var good in GoodKinds.Foods)
        {
            if (needs.Appetite(good) == 0)
            {
                continue;
            }
            if (isAtHome && ledger.Available(home, good) > 0)
            {
                return new(ErrandKind.Eat, 0, home.Id, good, Math.Min(needs.Appetite(good), ledger.Available(home, good)));
            }
            var paid = terms.AffordsMeal(person, good);
            isTooDear |= paid == 0;
            if (paid > 0 && Find(person, good, here) is { } source)
            {
                // This place can have a price of its own.
                paid = terms.AffordsMeal(person, good, source);
                if (paid == 0)
                {
                    isTooDear = true;
                    continue;
                }
                var most = isAtHome && GoodKinds.Of(good).Home == HomeUse.EachDay ? Basket / Needs.FoodIn(good) : needs.Appetite(good);
                return new(ErrandKind.Eat, 0, source.Id, good, Math.Min(Math.Min(most, paid), ledger.Available(source, good)));
            }
        }
        return isTooDear ? Given() : null;

        // What lies at home belongs to the family. Else the city gives a meal of the plainest food, and nothing for later.
        Errand? Given()
        {
            foreach (var good in GoodKinds.Foods)
            {
                if (isAtHome && needs.Appetite(good) > 0 && ledger.Available(home, good) > 0)
                {
                    return new(ErrandKind.Eat, 0, home.Id, good, Math.Min(needs.Appetite(good), ledger.Available(home, good)));
                }
            }
            if (Plainest(Ownership.Of(world, person), here, (from, food) => ledger.Available(from, food) > 0) is not { } plain
                || needs.Appetite(plain.Good) == 0)
            {
                return null;
            }
            var source = terms.OnTheWay(ways, person, here, plain.Good, isGiven: true, shop => ledger.Available(shop, plain.Good) > 0) ?? plain.From;
            return new(ErrandKind.Eat, 0, source.Id, plain.Good, Math.Min(needs.Appetite(plain.Good), ledger.Available(source, plain.Good)));
        }
    }

    // Far from home, a person eats at a store on the way, and does not walk half of a day for the bread on the own shelf.
    private bool EatsNearer(Entity person, Cell here, Cell home) => CostMap.Straight(here, home) * (Land.CellSize / 1000) / CostMap.Flat > NearStore.LongWalk
        && HasNearerMeal(person, here, home);

    private bool HasNearerMeal(Entity person, Cell here, Cell home) => Places(Ownership.Of(world, person)).Exists(place => CostMap.Straight(here, place.At) * 4 < CostMap.Straight(here, home) && GoodKinds.Of(place.Good).Meal is not null && ledger.Available(place.From, place.Good) > 0
        && ways.CanReach(world, here, place.At));

    /// <summary>The plainest food that lies near here, with its nearest place. When nothing lies near, it looks at all places.</summary>
    internal (Good Good, Entity From)? Plainest(int city, Cell here, Func<Entity, Good, bool> has)
    {
        (Good Good, Entity From)? far = null;
        foreach (var food in GoodKinds.PlainFoods)
        {
            var closest = new Closest(world, ways, here);
            foreach (var place in Places(city))
            {
                if (place.Good == food && has(place.From, food))
                {
                    closest.See(place.From, place.At);
                }
            }
            if (closest.Best() is not { } best)
            {
                continue;
            }
            if (best.Cost <= Shops.NearCost)
            {
                return (food, best.Place);
            }
            far ??= (food, best.Place);
        }
        return far;
    }

    // A fresh food that lies at home and that nobody of the family ate today. Nobody walks for it.
    private Good? Other(Needs needs, Entity home)
    {
        var table = world.TryGet<Table>(home, out var known) ? known : null;
        foreach (var good in GoodKinds.Foods)
        {
            if (GoodKinds.Of(good).IsFresh && needs.Appetite(good) > 0 && table?.Has(good, world.Now, Calendar.TicksPerDay) != true && ledger.Available(home, good) > 0)
            {
                return good;
            }
        }
        return null;
    }

    // A cold person goes to the fire. Without wood at home, the person brings a log first.
    private Errand? Heat(Entity person, Needs needs, Entity home, bool isBedtime)
    {
        // Wet clothes take the warmth away, so the person does not wait until it is almost gone.
        var least = WetRules.IsSoaked(world, person) ? WarmAgain : Chilly;
        if (home == default || !Clock.IsWinter(world.Now) || (needs.Warmth > least && !isBedtime))
        {
            return null;
        }
        if (Hearth.HasFuel(world, home))
        {
            return isBedtime || needs.Warmth > least ? null : new(ErrandKind.Warm, home.Id);
        }
        return ledger.Coming(home, Good.Wood) == 0
            && Find(person, Good.Wood, Cell.Of(world.Get<Position>(person)), home) is { } source
                ? Promise(person, new(ErrandKind.Haul, home.Id, source.Id, Good.Wood, terms.IsGiven(home, Good.Wood) ? Math.Min(LogsInHurry, Pantry.WinterNeed(world.Now)) : LogsInHurry))
                : null;
    }

    // Between two pieces of work, a person without warm clothes takes some, in any season.
    private Errand? Dress(Entity person, Hands hands)
    {
        if (Garment.IsWarm(world, person) || !Garment.Wears(world, person))
        {
            return null;
        }
        var isSold = terms.HasSale(person, GoodKinds.Worn[0]);
        if (GoodKinds.Of(hands.Load).IsWorn && (!isSold || Sales.HasBought(world, person)))
        {
            return new(ErrandKind.Dress, 0, 0, hands.Load, 1);
        }
        // Most cities have none for a long time, so the look at all of them comes once in a tick.
        _clothed ??= WithClothes();
        if (!_clothed.Contains(Ownership.Of(world, person)))
        {
            return null;
        }
        foreach (var good in GoodKinds.Worn)
        {
            if (isSold)
            {
                // It is a comfort, so a person with no savings goes without it and lives well.
                if (terms.WornFor(person, good) is { } shop && ledger.Available(shop, good) > 0)
                {
                    return Promise(person, new(ErrandKind.Dress, 0, shop.Id, good, 1));
                }
                continue;
            }
            if (Find(person, good, Cell.Of(world.Get<Position>(person))) is { } source)
            {
                return Promise(person, new(ErrandKind.Dress, 0, source.Id, good, 1));
            }
        }
        return null;
    }

    // The cities where clothes lie. It runs in each tick, so it makes no object for a stock.
    private List<int> WithClothes()
    {
        List<int> cities = [];
        foreach (var (entity, stock) in world.All<Stock>())
        {
            foreach (var good in GoodKinds.Worn)
            {
                if (stock.Held[good] > 0)
                {
                    cities.Add(Ownership.Of(world, entity));
                }
            }
        }
        foreach (var (entity, pile) in world.All<Pile>())
        {
            if (GoodKinds.Of(pile.Good).IsWorn)
            {
                cities.Add(Ownership.Of(world, entity));
            }
        }
        return cities;
    }

    internal Errand Promise(Entity person, Errand errand)
    {
        ledger.Add(errand, world.Get<Hands>(person) with { Load = Good.None, Amount = 0 });
        return errand;
    }

    // The nearest own store, workshop, farm or pile with the good. In a city with coins, a family takes the wood where it buys,
    // and a hungry person on the way eats at a place that sells when one is near.
    private Entity? Find(Entity person, Good good, Cell here, Entity? home = null)
    {
        if (home is null && terms.OnTheWay(ways, person, here, good, isGiven: false, shop => ledger.Available(shop, good) > 0) is { } shop)
        {
            return shop;
        }
        var sources = Places(Ownership.Of(world, person));
        var closest = new Closest(world, ways, here);
        foreach (var source in sources)
        {
            var left = home is { } owner && OwnLogs.IsOf(world, source.From, owner) ? ledger.Left(source.From, good) : ledger.Available(source.From, good);
            if (source.Good == good && left > 0 && (home is not { } family || terms.MayTake(family, source.From, good)))
            {
                closest.See(source.From, source.At);
            }
        }
        return closest.Best()?.Place;
    }

    /// <summary>Where the goods for the people of this city lie, outside the homes. One look for the whole tick.</summary>
    internal List<(Entity From, Good Good, Cell At)> Places(int city) =>
        _sources.TryGetValue(city, out var sources) ? sources : _sources[city] = Sources(city);

    private List<(Entity, Good, Cell)> Sources(int city)
    {
        List<(Entity, Good, Cell)> all = [];
        foreach (var (entity, stock) in Ownership.All<Stock>(world, city))
        {
            if (world.Has<Household>(entity))
            {
                continue;
            }
            foreach (var good in GoodKinds.All)
            {
                if ((GoodKinds.Of(good).Home != HomeUse.None || GoodKinds.Of(good).IsWorn) && stock.Held[good] > 0 && Storage.Offers(world, entity, good))
                {
                    all.Add((entity, good, world.Get<Building>(entity).Entrance));
                }
            }
        }
        foreach (var (entity, pile) in Ownership.All<Pile>(world, city))
        {
            all.Add((entity, pile.Good, Cell.Of(world.Get<Position>(entity))));
        }
        return all;
    }
}
