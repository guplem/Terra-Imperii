using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Orders;

/// <summary>The order of a city about the view that it shares with another one. The deals have their own rules in <c>Sim.Deals</c>.</summary>
internal static class NeighborOrders
{
    public static Refusal End(World world, Entity entity, int city)
    {
        if (world.TryGet<SharedView>(entity, out var view) && view.IsOf(city))
        {
            world.Destroy(entity);
            if (view.From != city)
            {
                Relations.Remember(world, view.From, city, RelationPart.Trust, RelationCause.EndedAgreement, -2);
            }
            return Refusal.None;
        }
        return Refusal.Gone;
    }
}
