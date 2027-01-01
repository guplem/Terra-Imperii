using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Money;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Sim.Living;

/// <summary>How a person gets warm clothes.</summary>
internal sealed partial class NeedPlan
{
    private List<int>? _clothed;

    // Between two pieces of work, a person without warm clothes takes some, in any season.
    private Errand? Dress(Entity person, Hands hands)
    {
        if (Garment.IsWarm(world, person) || !Garment.Wears(world, person))
        {
            return null;
        }
        var isSold = terms.HasSale(person, GoodKinds.Worn[0]);
        if (GoodKinds.Of(hands.Load).IsWorn && (!isSold || Sales.HasBought(world, person)))
        {
            return new(ErrandKind.Dress, 0, 0, hands.Load, 1);
        }
        // Most cities have none for a long time, so the look at all of them comes once in a tick.
        _clothed ??= WithClothes();
        if (!_clothed.Contains(Ownership.Of(world, person)))
        {
            return null;
        }
        foreach (var good in GoodKinds.Worn)
        {
            if (isSold)
            {
                // It is a comfort, so a person with no savings goes without it and lives well.
                if (terms.WornFor(person, good) is { } shop && ledger.Available(shop, good) > 0)
                {
                    return Promise(person, new(ErrandKind.Dress, 0, shop.Id, good, 1));
                }
                continue;
            }
            if (Find(person, good, Cell.Of(world.Get<Position>(person))) is { } source)
            {
                return Promise(person, new(ErrandKind.Dress, 0, source.Id, good, 1));
            }
        }
        return null;
    }

    // The cities where clothes lie. It runs in each tick, so it makes no object for a stock.
    private List<int> WithClothes()
    {
        List<int> cities = [];
        foreach (var (entity, stock) in world.All<Stock>())
        {
            foreach (var good in GoodKinds.Worn)
            {
                if (stock.Held[good] > 0)
                {
                    cities.Add(Ownership.Of(world, entity));
                }
            }
        }
        foreach (var (entity, pile) in world.All<Pile>())
        {
            if (GoodKinds.Of(pile.Good).IsWorn)
            {
                cities.Add(Ownership.Of(world, entity));
            }
        }
        return cities;
    }
}
