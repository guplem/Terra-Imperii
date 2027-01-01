using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Notices;
using Terra.Sim.Work;

namespace Terra.Sim.Money;

/// <summary>Moves the coins of a sale, at the moment when the goods change hands.</summary>
internal static class Sales
{
    /// <summary>
    /// Somebody takes goods from a place. A person who eats or dresses there or fetches for the own home pays now. Call it before the
    /// goods leave the shelf.
    /// </summary>
    public static void Take(World world, Entity person, Entity from, Good good, int units)
    {
        if (Buyers(world, person, from, good) is { } buyers)
        {
            var paid = Charge(world, buyers, from, PriceRules.At(world, from, good, Ownership.Of(world, person)), good, units);
            world.Set(person, new Pay(world.Now, -paid));
        }
    }

    /// <summary>
    /// The units that somebody at the shelf takes: as many as the purse can pay now, because a price can rise during the walk. Who cannot pay one
    /// gets what the city gives: the food of a day, or the wood of the winter. Nobody gets a comfort for nothing.
    /// </summary>
    public static int AtShelf(World world, Entity person, Entity from, Good good, int units)
    {
        if (units <= 0 || Buyers(world, person, from, good) is not { Count: > 0 } buyers
            || PriceRules.At(world, from, good, Ownership.Of(world, person)).Coins is not (> 0 and var price))
        {
            return units;
        }
        var (most, isPoor, terms) = (long.MaxValue, false, new Terms(world));
        foreach (var family in buyers.GroupBy(one => Families.FamilyUnits.HeadOf(world, one)))
        {
            most = Math.Min(most, (Purses.Of(world, family.Key)?.Coins ?? 0) * buyers.Count / family.Count() / price);
            isPoor |= terms.IsPoor(family.Key);
        }
        var kind = GoodKinds.Of(good);
        var given = world.Get<Errand>(person).Kind == ErrandKind.Eat ? world.Get<Living.Needs>(person).Appetite(good)
            : kind.Meal is not null ? ((buyers.Count * Living.Needs.FoodPerDay) + Living.Needs.FoodIn(good) - 1) / Living.Needs.FoodIn(good)
            : good != Good.Wood ? 0 : Clock.IsWinter(world.Now) ? Pantry.WinterNeed(world.Now) : units;
        var isGiven = kind.Meal is not null ? isPoor || most == 0 : most < (good == Good.Wood ? Terms.FewLogs : 1);
        return (int)Math.Min(units, isGiven ? given : most);
    }

    // Who pays for what this person takes there, or null when it is no sale.
    private static List<Entity>? Buyers(World world, Entity person, Entity from, Good good)
    {
        if (GoodKinds.Of(good).HomePrice == 0 || !CoinRules.Sells(world, Ownership.Of(world, person))
            || !world.TryGet<Errand>(person, out var errand) || !world.Has<Building>(from))
        {
            return null;
        }
        var home = world.TryGet<Resident>(person, out var resident) ? resident.Home : 0;
        // Who can buy near home also pays for a meal elsewhere, and for what the player keeps with a least.
        var hasNear = home != 0 && Shops.HasNear(world, new(home));
        var eats = errand.Kind == ErrandKind.Eat && from.Id != home && (hasNear || Shops.IsOpen(world, from));
        var dresses = errand.Kind == ErrandKind.Dress && (hasNear || Shops.Sells(world, from));
        return eats || dresses ? [person]
            : errand.Kind is ErrandKind.Fetch or ErrandKind.Haul && hasNear && errand.To == home && !Belongings.AreIn(world, person, from.Id) ? People(world, home) : null;
    }

    /// <summary>The goods in the hands of this person belong to the family: the last coins of the person went to a store.</summary>
    public static bool HasBought(World world, Entity person) => world.TryGet<Pay>(person, out var last) && last.Coins <= 0;

    /// <summary>
    /// Somebody brings goods to a building. A camp or a farm counts them as made. When a carrier of the city brings them to a
    /// home, the family pays at the door, if it could buy near its home.
    /// </summary>
    public static void Deliver(World world, Entity person, Entity home, Good good, int units)
    {
        if (world.Get<Building>(home).Kind.Gathers == good)
        {
            Till.Make(world, home, units);
        }
        if (GoodKinds.Of(good).HomePrice == 0 || !world.Has<Household>(home) || !CoinRules.Sells(world, Ownership.Of(world, home))
            || (world.TryGet<Resident>(person, out var own) && own.Home == home.Id) || !Shops.HasNear(world, home))
        {
            return;
        }
        // At the door, nobody pays more than in the store where the family would go.
        var (from, city) = (new Entity(world.TryGet<Errand>(person, out var errand) ? errand.From : 0), Ownership.Of(world, home));
        var (here, near) = (PriceRules.At(world, from, good, city), new Terms(world).PriceFor(home, good));
        Charge(world, People(world, home.Id), from, near.Coins < here.Coins ? near : here, good, units);
    }

    private static List<Entity> People(World world, int home)
    {
        List<Entity> people = [];
        foreach (var (person, resident) in world.All<Resident>())
        {
            if (resident.Home == home)
            {
                people.Add(person);
            }
        }
        return people;
    }

    // Two families can share one home and its shelf. Then each family pays for its people. A family that cannot pay its whole
    // part keeps its coins, and the city gives it the part.
    private static long Charge(World world, List<Entity> people, Entity place, Price each, Good good, int units)
    {
        var city = people.Count == 0 ? Ownership.FirstCity : Ownership.Of(world, people[0]);
        var price = (long)each.Coins * units;
        if (people.Count == 0)
        {
            return 0;
        }
        var group = PriceRules.GroupOf(good);
        var (paid, left, usual) = (0L, price, (long)PriceRules.Usual(good) * CoinRules.Hundred * units);
        var others = people.Count;
        var terms = new Terms(world);
        foreach (var family in people.GroupBy(person => Families.FamilyUnits.HeadOf(world, person)))
        {
            var count = family.Count();
            var (part, normal) = (left * count / others, usual * count / others);
            paid += Purses.Spend(world, family.Key, part, normal, good, each.IsOwn, isGiven: GoodKinds.Of(good).Meal is not null && terms.IsPoor(family.Key));
            (left, usual, others) = (left - part, usual - normal, others - count);
        }
        if (paid > 0 && CoinRules.Of(world, city) is { Today.Sold: 0 } chest && chest.Past.Items.All(day => day.Sold == 0))
        {
            News.Report(world, NoticeKind.FirstSale, Severity.Info, world.Get<Position>(people[0]), place.Id, (int)Math.Max(1, paid / CoinRules.Hundred), city);
        }
        CoinRules.Change(world, city, chest => chest with
        {
            Coins = chest.Coins + paid,
            Today = chest.Today with
            {
                Food = chest.Today.Food + (group == PriceGroup.Food ? paid : 0),
                Fuel = chest.Today.Fuel + (group == PriceGroup.Fuel ? paid : 0),
                Comfort = chest.Today.Comfort + (group == PriceGroup.Comfort ? paid : 0),
                Given = chest.Today.Given + price - paid,
            },
        });
        if (paid > 0 && Shops.Sells(world, place))
        {
            Till.Count(world, place, sold: paid);
        }
        return paid;
    }
}
