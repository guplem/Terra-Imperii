using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>
/// The basket of a home keeper with several goods in it. It is a component of the person, and an empty basket is none. The
/// hands stay without a load, but both arms hold the basket.
/// </summary>
public sealed record Basket(Amounts Held)
{
    public static Amounts Of(World world, Entity person) => world.TryGet<Basket>(person, out var basket) ? basket.Held : Amounts.Empty;

    /// <summary>In kilograms.</summary>
    public static int WeightOf(Amounts goods)
    {
        var weight = 0;
        foreach (var good in GoodKinds.All)
        {
            weight += goods[good] * GoodKinds.Of(good).Weight;
        }
        return weight;
    }

    /// <summary>The units that still fit. A weak person can always lift one unit.</summary>
    internal static int Room(World world, Entity person, Amounts held, Good good)
    {
        var weight = WeightOf(held);
        var most = Body.MostWeight(world.Get<Citizen>(person), world.Now);
        return Math.Max(weight == 0 ? 1 : 0, (most - weight) / GoodKinds.Of(good).Weight);
    }

    /// <summary>The person fetches for the home now, so the goods go into the basket and not into the hands.</summary>
    internal static bool IsFilled(World world, Entity person) => world.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Fetch;

    internal static void Change(World world, Entity person, Good good, int change)
    {
        var next = Of(world, person).With(good, change);
        if (next.Total == 0)
        {
            world.Remove<Basket>(person);
            return;
        }
        world.Set(person, new Basket(next));
    }

    /// <summary>These actions leave the basket in the arms. For all others, it goes to the ground first.</summary>
    internal static bool Allows(Deed deed) => deed is Deed.Wait or Deed.Walk or Deed.Stride or Deed.Enter or Deed.Take or Deed.Put or Deed.Drink;

    /// <summary>All goods of the basket go to the ground, where a carrier finds them.</summary>
    internal static void SetDown(World world, Entity person)
    {
        if (!world.TryGet<Basket>(person, out var basket))
        {
            return;
        }
        var at = Reach.Ground(world, world.Get<Position>(person));
        foreach (var good in GoodKinds.All)
        {
            if (basket.Held[good] > 0)
            {
                var pile = Piles.Drop(world, at, good, basket.Held[good], Ownership.Of(world, person));
                Money.LoadPasts.SetDown(world, pile, basket.Held[good], Ownership.Of(world, person));
            }
        }
        world.Remove<Basket>(person);
    }
}
