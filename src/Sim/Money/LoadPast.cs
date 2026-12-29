using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Transport;

namespace Terra.Sim.Money;

/// <summary>
/// Where a load lay before. It is on a person, a pile or a cart, and only in a city that pays. Goods that are new from the land or
/// from a workshop have none.
/// </summary>
/// <param name="Place">The last building that had it.</param>
/// <param name="Old">The units that lay in a building before, so nobody gathers them again.</param>
/// <param name="Paid">Of these, the units that no store pays for again.</param>
public sealed record LoadPast(int Place, int Old, int Paid);

/// <summary>
/// The units in a building that already had their pay. In a store, no other store pays for them again. In every other place, somebody
/// took them away again, so the next ones come for nothing.
/// </summary>
public sealed record PaidGoods(Amounts Units);

/// <summary>
/// Follows the goods through hands, piles, carts and shelves, so that no way in a circle gives coins. A store pays one time for a
/// unit from outside, and one time more when it comes from another store.
/// </summary>
internal static class LoadPasts
{
    /// <summary>A person takes units. Call it before they leave their place.</summary>
    public static void Take(World world, Entity person, Entity from, Good good, int units)
    {
        if (!Counts(world, person, good))
        {
            return;
        }
        var holder = HolderOf(world, person);
        var isInBasket = Basket.IsFilled(world, person);
        if (!isInBasket && Carriers.Holds(world, person, good) == 0)
        {
            // The old load was eaten, or it is a tool now.
            world.Remove<LoadPast>(holder);
        }
        if (!world.Has<Building>(from))
        {
            if (!isInBasket)
            {
                Move(world, from, holder, good, units);
            }
            return;
        }
        var paid = PaidOf(world, from, good, units);
        if (IsKept(world, from, good))
        {
            Pay(world, from, good, -paid);
        }
        else if (!world.Has<Household>(from))
        {
            Pay(world, from, good, paid);
        }
        if (!isInBasket)
        {
            Add(world, holder, new(from.Id, units, paid));
        }
    }

    /// <summary>
    /// So many units of a place already had their last pay. In a store and at the place that made them, only some had it. What lies in
    /// a home is of the family, and what lies at a site or in a workshop had its pay on the way there.
    /// </summary>
    public static int PaidOf(World world, Entity place, Good good, int units) => IsKept(world, place, good) ? Math.Min(PaidIn(world, place, good), units) : units;

    // Also while people empty it to take it down: to bring its goods to another store is work.
    private static bool IsKept(World world, Entity place, Good good) =>
        !world.Has<Household>(place) && !world.Has<Site>(place) && (world.Get<Building>(place).Kind.ShelfLimit > 0 || Storage.IsMade(world, place, good));

    /// <summary>A person puts units down. The answer says for how many the city pays. Call it while the person still holds them.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">The person.</param>
    /// <param name="to">The building, or 0 for the ground. For a cart, <see cref="Move"/> does it.</param>
    /// <param name="good">The good.</param>
    /// <param name="units">The units.</param>
    public static (int Units, bool IsNew) Put(World world, Entity person, Entity to, Good good, int units)
    {
        if (!Counts(world, person, good) || !world.TryGet<Building>(to, out var building))
        {
            return default;
        }
        var part = IsInBasket(world, person, good) ? new(0, units, units) : Cut(world, HolderOf(world, person), units);
        if (world.Has<Household>(to))
        {
            return (units, part.Old == 0);
        }

        // What came from a store has its last pay with this way.
        var isBack = part.Place == to.Id;
        var paid = !isBack && Storage.IsStore(world, new(part.Place)) ? part.Old : part.Paid;
        if (Storage.IsStore(world, to))
        {
            Pay(world, to, good, paid);
            return (units - (isBack ? part.Old : part.Paid), part.Old == 0);
        }
        if (building.Kind.Makes(good) && Storage.IsReady(world, to))
        {
            Pay(world, to, good, paid);
            return (units - part.Old, part.Old == 0);
        }
        var free = Math.Min(PaidIn(world, to, good), units);
        Pay(world, to, good, -free);
        return (units - free, part.Old == 0);
    }

    /// <summary>A person puts units on the ground. What the family fetched in the basket is of the family, so nobody gets a pay for it.</summary>
    public static void Drop(World world, Entity person, Entity pile, Good good, int units)
    {
        if (IsInBasket(world, person, good))
        {
            SetDown(world, pile, units, Ownership.Of(world, person));
            return;
        }
        Move(world, HolderOf(world, person), pile, good, units);
    }

    /// <summary>The goods go from hands to the ground or on a cart, or back.</summary>
    public static void Move(World world, Entity from, Entity to, Good good, int units)
    {
        if (HasPast(good) && Cut(world, from, units) is { Old: > 0 } part)
        {
            Add(world, to, part);
        }
    }

    /// <summary>Goods that lay in a building or in a basket go to the ground, and no person carried them there.</summary>
    /// <param name="world">The world.</param>
    /// <param name="pile">Where they lie now.</param>
    /// <param name="units">The units that lay there before.</param>
    /// <param name="city">Whose they are.</param>
    /// <param name="paid">Of these, the units that already had their last pay. Without a number, it is all of them.</param>
    public static void SetDown(World world, Entity pile, int units, int city, int? paid = null)
    {
        if (units > 0 && CoinRules.Pays(world, city) && HasPast(world.Get<Pile>(pile).Good))
        {
            Add(world, pile, new(0, units, paid ?? units));
        }
    }

    /// <summary>A load that somebody ate or used has no past.</summary>
    public static void Tidy(World world)
    {
        foreach (var (holder, _) in world.All<LoadPast>())
        {
            if (world.TryGet<Hands>(holder, out var hands) ? hands.Load == Good.None : world.TryGet<Carrier>(holder, out var cart) && cart.Load == Good.None)
            {
                world.Remove<LoadPast>(holder);
            }
        }
    }

    /// <summary>Who holds the load of this person: the hands, or the cart.</summary>
    public static Entity HolderOf(World world, Entity person) => Carriers.Led(world, person) ?? person;

    // The new units go first, so a mixed load is paid for them at once.
    private static LoadPast Cut(World world, Entity holder, int units)
    {
        if (!world.TryGet<LoadPast>(holder, out var past))
        {
            return new(0, 0, 0);
        }
        var held = world.TryGet<Pile>(holder, out var pile) ? pile.Amount : world.TryGet<Carrier>(holder, out var cart) ? cart.Amount : world.Get<Hands>(holder).Amount;
        var old = Math.Clamp(units - Math.Max(0, held - past.Old), 0, past.Old);
        var paid = Math.Max(0, old - (past.Old - past.Paid));
        if (old == past.Old)
        {
            world.Remove<LoadPast>(holder);
        }
        else
        {
            world.Set(holder, past with { Old = past.Old - old, Paid = past.Paid - paid });
        }
        return new(past.Place, old, paid);
    }

    private static void Add(World world, Entity holder, LoadPast more) =>
        world.Set(holder, world.TryGet<LoadPast>(holder, out var past) ? more with { Old = past.Old + more.Old, Paid = past.Paid + more.Paid } : more);

    // A tool and an arm stay in the hand beside the load. Wages.FetchTool has their pay.
    private static bool HasPast(Good good) => !GoodKinds.IsTool(good) && !GoodKinds.IsArm(good);

    private static bool IsInBasket(World world, Entity person, Good good) => Basket.Of(world, person)[good] > 0;

    private static bool Counts(World world, Entity person, Good good) => HasPast(good) && CoinRules.Pays(world, Ownership.Of(world, person));

    private static int PaidIn(World world, Entity place, Good good) => world.TryGet<PaidGoods>(place, out var paid) ? paid.Units[good] : 0;

    private static void Pay(World world, Entity place, Good good, int units)
    {
        if (units != 0)
        {
            var next = (world.TryGet<PaidGoods>(place, out var paid) ? paid.Units : Amounts.Empty).With(good, units);
            if (next.Total == 0)
            {
                world.Remove<PaidGoods>(place);
            }
            else
            {
                world.Set(place, new PaidGoods(next));
            }
        }
    }
}
