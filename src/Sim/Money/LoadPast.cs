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
                Move(world, from, holder, units);
            }
            return;
        }
        var paid = Math.Min(PaidIn(world, from, good), Storage.Held(world, from, good));
        if (world.Has<Household>(from))
        {
            // What lies in a home is of the family. The city paid for it before.
            paid = units;
        }
        else if (Storage.IsStore(world, from) || Storage.IsMade(world, from, good))
        {
            paid = Math.Min(paid, units);
            Pay(world, from, good, -paid);
        }
        else
        {
            Pay(world, from, good, paid = units);
        }
        if (!isInBasket)
        {
            Add(world, holder, new(from.Id, units, paid));
        }
    }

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
        var part = Cut(world, HolderOf(world, person), units);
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

    /// <summary>The goods go from hands to the ground or on a cart, or back.</summary>
    public static void Move(World world, Entity from, Entity to, int units)
    {
        if (Cut(world, from, units) is { Old: > 0 } part)
        {
            Add(world, to, part);
        }
    }

    /// <summary>The family puts down what it fetched. It is of the family, so nobody gets a pay for it.</summary>
    public static void SetDown(World world, Entity pile, int units, int city)
    {
        if (CoinRules.Pays(world, city))
        {
            Add(world, pile, new(0, units, units));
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

    // A tool and an arm stay in the hand beside the load, and to bring one is a small part of other work.
    private static bool Counts(World world, Entity person, Good good) =>
        !GoodKinds.IsTool(good) && !GoodKinds.IsArm(good) && CoinRules.Pays(world, Ownership.Of(world, person));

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
