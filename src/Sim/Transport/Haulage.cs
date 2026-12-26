using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Transport;

/// <summary>Chooses between the hands and a cart for one piece of work.</summary>
public static class Haulage
{
    // All in the cost of a way for a person with free hands: 10 for each cell of flat grass.
    private const int Handling = 100;

    // In percent. Somebody with a full load needs this much more time for the same way.
    private const int FullHands = 167;

    // For 100 ticks beside the cart. An adult goes about one cell in 16 ticks.
    private const int Waiting = 65;

    /// <summary>A cart must save this part of the time, in percent. Else it is only in the way.</summary>
    private const int Worth = 75;

    /// <summary>
    /// The haul with the best cart, or null when the hands are as good. A loaded cart that stands on the road is a place
    /// with goods like a pile, but its goods go on in the same cart.
    /// </summary>
    /// <param name="world">The world.</param>
    /// <param name="ways">The ways of the people.</param>
    /// <param name="person">The person who goes.</param>
    /// <param name="haul">The haul by hand, with the units that one person lifts.</param>
    /// <param name="most">All units that wait there and have room at the goal.</param>
    /// <param name="isFree">Nobody else has a plan with this cart.</param>
    public static Errand? ByCart(World world, Ways ways, Entity person, Errand haul, int most, Func<Entity, bool> isFree)
    {
        var (from, into) = (new Entity(haul.From), new Entity(haul.To));
        if (world.All<Carrier>().Count == 0 || !Body.IsAdult(world.Get<Citizen>(person), world.Now))
        {
            return null;
        }
        var here = Cell.Of(world.Get<Position>(person));
        var end = Reach.Goal(world, into);
        if (world.TryGet<Carrier>(from, out var loaded))
        {
            return isFree(from) && CanUse(world, ways, here, loaded, null, end) ? haul with { From = 0, Amount = most, By = from.Id } : null;
        }
        // A tool has a home, and a cart with one of them is a strange sight.
        if (GoodKinds.IsTool(haul.Good) || most <= haul.Amount)
        {
            return null;
        }
        var start = Reach.Goal(world, from);
        var apart = CostMap.Straight(start, end);
        var trips = (most + haul.Amount - 1) / haul.Amount;
        Errand? best = null;
        var least = ((CostMap.Straight(here, start) * 100) + (apart * ((trips * FullHands) + ((trips - 1) * 100)))) / 100 * Worth / 100;
        foreach (var (cart, carrier) in Ownership.All<Carrier>(world, Ownership.Of(world, person)))
        {
            if (carrier.Load != Good.None || !isFree(cart))
            {
                continue;
            }
            var units = Math.Min(most, carrier.Kind.Capacity(haul.Good));
            var poles = Cell.Of(carrier.Poles);
            var home = world.TryGet<Building>(new(carrier.Home), out var building) ? CostMap.Straight(end, building.Entrance) : 0;
            var loads = (units + haul.Amount - 1) / haul.Amount;
            var time = Handling + (loads * 2 * carrier.Kind.Carry * Waiting / 100) + (Beasts.Ticks(world, cart) * Waiting / 100) + CostMap.Straight(here, poles)
                + (Slow(carrier.Kind, 0) * (CostMap.Straight(poles, start) + home + Around(carrier.Kind)) / 100)
                + (Slow(carrier.Kind, units * 100 / carrier.Kind.Capacity(haul.Good)) * apart / 100);

            // The rest of a very large job needs more trips, so only the part of this one counts.
            if (time * most / units < least && CanUse(world, ways, here, carrier, start, end))
            {
                (best, least) = (haul with { Amount = units, By = cart.Id }, time * most / units);
            }
        }
        return best;
    }

    // The turn out of the yard, the straight way to a door and the straight way back into the yard: 7 times the pole.
    private static int Around(CarrierKind kind) => kind.Stall is null ? 0 : 7 * kind.Pole * CostMap.Flat / Land.CellSize;

    // Percent of the time that a person with free hands needs over the same grass.
    private static int Slow(CarrierKind kind, int share) => 100 * 100 / kind.Pace * (kind.Travel == Travel.Wheels ? CostMap.Rolling : CostMap.Flat) / CostMap.Flat * 100 / (100 - (share * kind.Drag / 100));

    private static bool CanUse(World world, Ways ways, Cell here, Carrier carrier, Cell? start, Cell end)
    {
        var (poles, roads) = (Cell.Of(carrier.Poles), ways.For(carrier.Kind.Travel));
        return carrier.Leader == 0 && ways.CanReach(world, here, poles) && roads.CanReach(world, poles, end)
            && (start is not { } first || roads.CanReach(world, poles, first));
    }
}
