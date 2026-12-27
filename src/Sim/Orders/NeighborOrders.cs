using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Notices;
using Terra.Sim.Sight;

namespace Terra.Sim.Orders;

/// <summary>The orders of a city about presents and trades with another one. The deals have their own rules in <c>Sim.Deals</c>.</summary>
internal static class NeighborOrders
{
    public static Refusal Gift(World world, SendGift gift, int city)
    {
        if (gift.City == city || !Ownership.Cities(world).Contains(gift.City))
        {
            return Refusal.Gone;
        }
        if (!Sights.Knows(world, city, gift.City))
        {
            return Refusal.NotMet;
        }
        var goods = new Load(gift.Good, gift.Amount);
        if (JourneySteps.InStores(world, city, gift.Good) < gift.Amount)
        {
            return Refusal.NothingThere;
        }
        return Envoys.Send(world, city, new(gift.City, Purpose.BringGift, 0, Stage.Load, world.Now, goods, Load.None))
            ? Refusal.None
            : Refusal.NobodyCanGo;
    }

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
        if (!world.TryGet<Agreement>(entity, out var agreement) || (agreement.Carrier != city && agreement.Partner != city))
        {
            return Refusal.Gone;
        }
        // A payment is not a trade: the city gave its word.
        if (agreement.Owed > 0)
        {
            return Refusal.WrongPlace;
        }
        world.Destroy(entity);
        if (agreement.Carrier != city)
        {
            Relations.Remember(world, agreement.Carrier, city, RelationPart.Trust, RelationCause.EndedAgreement, -2);
        }
        return Refusal.None;
    }
}
