using Terra.Sim.Actions;
using Terra.Sim.Buildings;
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
        if (order.Kind == DutyKind.Defend)
        {
            // The player can say "Hold" to somebody in a house or in the water. The body can be out of there when the order arrives.
            return Answer(ways.CanMeet(world, here, order.Route[0]));
        }
        if (Duties.HasPlace(order.Kind))
        {
            // A patrol leaves out the points that nobody can reach.
            return Answer(order.Route.Any(cell => cell == here || ways.CanReach(world, here, cell)));
        }
        var target = new Entity(order.Target);
        return Answer(world.Has<Building>(target) ? ways.CanComeTo(world, here, Reach.Goal(world, target))
            : world.TryGet<Position>(target, out var there) && ways.CanMeet(world, here, Cell.Of(there)));
    }

    private static Refusal Answer(bool hasWay) => hasWay ? Refusal.None : Refusal.NoWay;
}
