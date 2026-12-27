using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.History;

namespace Terra.Sim.Transport;

/// <summary>The animals of a carrier. The entity has a <see cref="Carrier"/> too.</summary>
/// <param name="Away">From the yoke to where they are now, in millimetres on the way to their stall. At work it is 0.</param>
/// <param name="FedUntil">The tick when the last meal is used up.</param>
public sealed record Beast(int Away, long FedUntil);

/// <summary>Where the animals stand and what they eat. Nobody has to think of it: carriers bring the straw.</summary>
public static class Beasts
{
    /// <summary>In millimetres of a tick, for the walk between the yoke and the stall.</summary>
    internal const int Step = 90;

    // They become slow only after a long day with no meal, so work until the evening is no fault.
    private const int Patience = Calendar.TicksPerDay / 2;
    private const int WhenHungry = 70;

    /// <summary>A hungry animal is slow. It never dies of it, because it finds a little grass on each way.</summary>
    public static bool IsHungry(World world, Entity carrier) =>
        world.TryGet<Beast>(carrier, out var beast) && world.Now > beast.FedUntil + Patience;

    /// <summary>They are below their roof.</summary>
    public static bool IsInStall(World world, Entity entity) =>
        world.TryGet<Beast>(entity, out var beast) && beast.Away > 0 && Yard.Of(world, world.Get<Carrier>(entity)) is { } yard && beast.Away == yard.Length;

    /// <summary>They are home and wait, but something stands on the ground before their stable.</summary>
    public static bool IsShutOut(World world, Entity entity) =>
        world.TryGet<Beast>(entity, out var beast) && beast.Away == 0 && world.TryGet<Carrier>(entity, out var carrier) && carrier is { Leader: 0, Load: Good.None }
        && Yard.Of(world, carrier) is { } yard && !yard.IsAt(carrier.Poles) && Rests.IsHome(world, entity, carrier);

    /// <summary>The middle of the animals, and the point to which they look when they stand.</summary>
    public static (Position At, Position Look) Place(World world, Entity entity)
    {
        var (carrier, wheels) = (world.Get<Carrier>(entity), world.Get<Position>(entity));
        var yoke = Hitch.At(wheels, carrier.Poles, carrier.Kind, carrier.Kind.Yoke, 0);
        var front = Hitch.At(wheels, carrier.Poles, carrier.Kind, carrier.Kind.Yoke + 1_000, 0);
        return world.TryGet<Beast>(entity, out var beast) && beast.Away > 0 && world.TryGet<Building>(new(carrier.Home), out var home) && Yard.Of(home, carrier.Kind) is { } yard
            ? (Hitch.Toward(yoke, yard.Bed, Math.Min(beast.Away, yard.Length)), beast.Away >= yard.Length ? yard.Rack : front) : (yoke, front);
    }

    internal static int Pace(World world, Entity carrier) => IsHungry(world, carrier) ? WhenHungry : 100;

    /// <summary>The ticks until the animals are below the yoke or on the rope.</summary>
    internal static int Ticks(World world, Entity carrier) =>
        world.TryGet<Beast>(carrier, out var beast) ? (10 * world.Get<Carrier>(carrier).Kind.Animals) + ((beast.Away + Step - 1) / Step) : 0;

    /// <summary>They eat once in a day, in the stall. With no straw they go to the grass beside it, but not in winter.</summary>
    internal static void Eat(World world, Entity entity, Carrier carrier, Beast beast)
    {
        var home = new Entity(carrier.Home);
        var meal = carrier.Kind.Animals;
        if (world.Now < beast.FedUntil || !world.TryGet<Stock>(home, out var stock))
        {
            return;
        }
        if (stock.Held[carrier.Kind.Eats] >= meal)
        {
            Storage.Change(world, home, carrier.Kind.Eats, -meal);
            GoodsLog.Use(world, Ownership.Of(world, entity), carrier.Kind.Eats, meal);
        }
        else if (Clock.IsWinter(world.Now))
        {
            return;
        }
        world.Set(entity, beast with { FedUntil = world.Now + Calendar.TicksPerDay });
    }
}
