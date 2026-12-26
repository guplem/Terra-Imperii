using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Combat;

/// <summary>
/// Says if a soldier can do an order on foot. A swim is only a short cut: on a bank with no way on foot, the soldier has no
/// food, no water and no bed, and would go home and come back for ever. The click asks the same question, so it promises
/// nothing that the rules refuse.
/// </summary>
public static class DutyWay
{
    public static Refusal Check(World world, Ways ways, StartDuty order)
    {
        if (!world.TryGet<Position>(new(order.Person), out var at))
        {
            return Refusal.Gone;
        }
        var here = Cell.Of(at);
        if (Duties.HasPlace(order.Kind))
        {
            // Everybody can hold the own place, also in a room or while the body is still in the water. A patrol leaves out the
            // points that nobody can reach.
            return order.Route.Any(cell => cell == here || ways.CanReach(world, here, cell)) ? Refusal.None : Refusal.NoWay;
        }

        // Who is in a house or swims comes out again. So the way back counts too.
        var target = new Entity(order.Target);
        return ways.CanComeTo(world, here, Reach.Goal(world, target)) || (world.TryGet<Position>(target, out var there) && ways.CanReach(world, Cell.Of(there), here))
            ? Refusal.None
            : Refusal.NoWay;
    }
}
