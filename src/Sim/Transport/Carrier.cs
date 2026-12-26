using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Transport;

/// <summary>
/// A cart, an animal or a boat. The entity also has a <see cref="Position"/>: the middle, where the wheels stand. A
/// carrier with no leader stays where it is, with its load.
/// </summary>
/// <param name="Type">The row in <see cref="CarrierKinds"/>.</param>
/// <param name="Home">The number of the building where it belongs.</param>
/// <param name="Leader">The number of the person who leads it, or 0. Only this says it: a person holds no second copy.</param>
/// <param name="Load">The good on it, or None.</param>
/// <param name="Amount">The units on it.</param>
/// <param name="Poles">The place of the leader, or the place to stand for the next one.</param>
public sealed record Carrier(CarrierType Type, int Home, int Leader, Good Load, int Amount, Position Poles)
{
    public CarrierKind Kind => CarrierKinds.Of(Type);

    public int Holds(Good good) => good == Load ? Amount : 0;

    /// <summary>The units that still fit. A second good never fits.</summary>
    public int Room(Good good) => good == Good.None || (Load != Good.None && Load != good) ? 0 : Kind.Capacity(good) - Amount;

    public Carrier With(Good good, int change) =>
        Amount + change == 0 ? this with { Load = Good.None, Amount = 0 } : this with { Load = good, Amount = Amount + change };

    // The text of the state hash: the row of the table is no state.
    public override string ToString() =>
        $"Carrier {{ Type = {Type}, Home = {Home}, Leader = {Leader}, Load = {Load}, Amount = {Amount}, Poles = {Poles} }}";
}

/// <summary>Who leads what, and what a person moves now: the load of the hands, or the one of the carrier.</summary>
public static class Carriers
{
    /// <summary>The carrier that this person leads, or null.</summary>
    public static Entity? Led(World world, Entity person)
    {
        // Everybody asks this in each step, so a `foreach` over the list would be much new memory.
        var all = world.All<Carrier>();
        for (var i = 0; i < all.Count; i++)
        {
            if (all[i].Component.Leader == person.Id)
            {
                return all[i].Entity;
            }
        }
        return null;
    }

    /// <summary>The ways of this person: those of the wheels, for somebody with a cart.</summary>
    public static Ways WaysOf(World world, Ways ways, Entity person) =>
        Led(world, person) is { } led ? ways.For(world.Get<Carrier>(led).Kind.Travel) : ways;

    /// <summary>The steps of a tick at a place with this cost, in millimetres.</summary>
    public static int Pace(World world, Entity person, int cost)
    {
        var citizen = world.Get<Citizen>(person);
        if (Led(world, person) is not { } led)
        {
            var more = world.TryGet<Basket>(person, out var basket) ? Basket.WeightOf(basket.Held) : 0;
            return Body.Pace(citizen, world.Get<Hands>(person), world.Now, more) * CostMap.Flat / cost;
        }
        // A full hand cart takes the same share of the speed as a full load on the shoulders.
        var carrier = world.Get<Carrier>(led);
        var share = carrier.Amount == 0 ? 0 : carrier.Amount * 100 / carrier.Kind.Capacity(carrier.Load);
        var free = Body.Pace(citizen, Hands.Empty, world.Now) * carrier.Kind.Pace * Beasts.Pace(world, led) / 10_000;
        return Math.Max(1, free * (100 - (share * carrier.Kind.Drag / 100)) / 100 * CostMap.Flat / cost);
    }

    /// <summary>The units of the good that the person has in the hands or on the carrier.</summary>
    public static int Holds(World world, Entity person, Good good) =>
        Led(world, person) is { } led ? world.Get<Carrier>(led).Holds(good) : InArms(world, person, good);

    /// <summary>The units that the person can take now, in one movement. A cart gets its load in several ones.</summary>
    internal static int Room(World world, Entity person, Good good) =>
        Led(world, person) is { } led
            ? Math.Min(Handful(good), world.Get<Carrier>(led).Room(good))
            : Basket.IsFilled(world, person) ? Basket.Room(world, person, Basket.Of(world, person), good)
            : world.Get<Hands>(person).Room(good, Body.MostWeight(world.Get<Citizen>(person), world.Now));

    /// <summary>The most units that a person puts down in one movement.</summary>
    internal static int Out(World world, Entity person, Good good) =>
        Led(world, person) is { } led ? Math.Min(Handful(good), world.Get<Carrier>(led).Holds(good)) : InArms(world, person, good);

    /// <summary>Changes what the person has in the hands or on the carrier.</summary>
    internal static void Change(World world, Entity person, Good good, int change)
    {
        if (Led(world, person) is { } led)
        {
            world.Set(led, world.Get<Carrier>(led).With(good, change));
            return;
        }
        if (change > 0 ? Basket.IsFilled(world, person) : world.Get<Hands>(person).Holds(good) == 0)
        {
            Basket.Change(world, person, good, change);
            return;
        }
        world.Set(person, world.Get<Hands>(person).With(good, change));
    }

    /// <summary>The person lets go. The carrier stays there with its load, and somebody else can take it.</summary>
    internal static void Release(World world, Entity person)
    {
        if (Led(world, person) is { } led)
        {
            world.Set(led, world.Get<Carrier>(led) with { Leader = 0 });
        }
    }

    /// <summary>The player leads this person, or the errand is for this carrier. Whoever does anything else lets go.</summary>
    internal static bool MayLead(World world, Entity person, Entity carrier) => world.Has<Citizen>(person)
        && (world.Has<Controlled>(person) || (world.TryGet<Errand>(person, out var errand) && errand.By == carrier.Id));

    private static int InArms(World world, Entity person, Good good) =>
        world.Get<Hands>(person).Holds(good) is > 0 and var held ? held : Basket.Of(world, person)[good];

    private static int Handful(Good good) => GoodKinds.Of(good).MostInLoad;
}
