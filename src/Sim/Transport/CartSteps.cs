using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Transport;

/// <summary>Turns an errand with a cart into small actions: take the poles, load, pull, unload, and bring the cart home.</summary>
internal static class CartSteps
{
    // The straight way to a door, in percent of the pole.
    private const int StraightIn = 280;

    /// <summary>The next action, or null when the errand is done or no longer possible. Then the cart stays where it is.</summary>
    public static Act? Next(World world, Ways ways, Entity person, Errand errand)
    {
        var cart = new Entity(errand.By);
        if (!world.TryGet<Carrier>(cart, out var carrier) || (carrier.Leader != 0 && carrier.Leader != person.Id))
        {
            return null;
        }
        if (carrier.Leader == 0)
        {
            if (Carriers.Led(world, person) != null)
            {
                Carriers.Release(world, person);
            }
            return ErrandSteps.PutAway(world, ways, person, errand, world.Get<Hands>(person)) ?? ToPoles(world, ways, person, cart, carrier);
        }
        var roads = ways.For(carrier.Kind.Travel);
        if (errand.Kind == ErrandKind.Park)
        {
            return Park(world, ways, person, cart, carrier);
        }
        if (errand.From != 0)
        {
            var from = new Entity(errand.From);
            var rest = Math.Min(errand.Amount - carrier.Holds(errand.Good), carrier.Room(errand.Good));
            if (rest > 0 && Storage.Held(world, from, errand.Good) > 0)
            {
                return GoTo(world, roads, person, from, carrier.Kind) ?? Act.Take(from, errand.Good, rest);
            }
            // From now on, the goods are only on the cart.
            errand = errand with { From = 0, Amount = carrier.Holds(errand.Good) };
            world.Set(person, errand);
        }
        if (carrier.Holds(errand.Good) > 0)
        {
            var into = new Entity(errand.To);
            return GoTo(world, roads, person, into, carrier.Kind) ?? Act.Put(into, errand.Good, carrier.Amount);
        }
        if (carrier.Amount > 0)
        {
            return null;
        }
        world.Set(person, new Errand(ErrandKind.Park, carrier.Home, By: cart.Id));
        return Park(world, ways, person, cart, carrier);
    }

    // A long cart comes straight to a door. From the side, it would go through the corner of the house and what stands there.
    private static Act? GoTo(World world, Ways roads, Entity person, Entity target, CarrierKind kind)
    {
        var walk = ErrandSteps.GoTo(world, roads, person, target);
        if (walk is null || kind.Yoke == 0 || !world.TryGet<Building>(target, out var building) || building.Kind.Open)
        {
            return walk;
        }
        var at = world.Get<Position>(person);
        var (door, now) = (building.Walls.Into(building.Entrance.Center), building.Walls.Into(at));
        if (now.Ahead >= door.Ahead && Math.Abs(now.Aside - door.Aside) <= Land.CellSize)
        {
            return walk;
        }
        for (var far = kind.Pole * StraightIn / 100; far >= kind.Pole; far -= Land.CellSize)
        {
            var before = building.Walls.Out(door.Aside, door.Ahead + far);

            // Before a door near the edge, the land can end too soon.
            if (Placement.TheLand(world).Has(Cell.Of(before)) && roads.CanReach(world, Cell.Of(at), Cell.Of(before)) && IsOpen(world, roads, before, building.Entrance.Center))
            {
                return Act.WalkTo(before);
            }
        }
        return walk;
    }

    private static bool IsOpen(World world, Ways roads, Position from, Position to)
    {
        for (var part = 0; part < 8; part++)
        {
            var at = new Position(from.X + ((to.X - from.X) * part / 8), from.Z + ((to.Z - from.Z) * part / 8));
            if (roads.Cost(world, Cell.Of(at)) == 0)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>The way home of an empty cart, or null when it is there.</summary>
    private static Act? Park(World world, Ways ways, Entity person, Entity cart, Carrier carrier)
    {
        if (Yard.Of(world, carrier) is { } yard && ways.For(carrier.Kind.Travel) is var roads && yard.IsFree(world, roads))
        {
            var at = world.Get<Position>(person);
            var next = yard.Next(world, roads, at, world.Get<Position>(cart));
            return yard.IsAt(at) || !roads.CanReach(world, Cell.Of(at), Cell.Of(next)) ? null : Act.WalkTo(next);
        }
        if (Rests.IsHome(world, cart, carrier)
            || Rests.Find(world, ways, world.Get<Building>(new(carrier.Home)), carrier.Kind.Travel, cart) is not { } place
            || !ways.For(carrier.Kind.Travel).CanReach(world, Cell.Of(world.Get<Position>(person)), place))
        {
            return null;
        }
        return Act.WalkTo(place.Center);
    }

    private static Act ToPoles(World world, Ways ways, Entity person, Entity cart, Carrier carrier)
    {
        var at = world.Get<Position>(person);
        // Beside a slanted wall, nobody walks to the exact place.
        var isThere = at == carrier.Poles
            || (Cell.Of(at) == Cell.Of(carrier.Poles) && !ways.Walls(world, Cell.Of(at)).IsEmpty && Reach.Near(at, carrier.Poles, Reach.Arm));
        return isThere ? Act.TakePoles(cart)
            : ways.CanReach(world, Cell.Of(at), Cell.Of(carrier.Poles)) ? Act.WalkTo(carrier.Poles)
            : new Act(Deed.Walk);
    }
}
