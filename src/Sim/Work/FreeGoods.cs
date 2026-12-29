using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;

namespace Terra.Sim.Work;

/// <summary>Where the goods of one city are that somebody can fetch. It looks once at each good, so ask one of these for a whole look.</summary>
internal sealed class FreeGoods(World world, int city)
{
    private readonly Dictionary<Good, SortedSet<int>> _known = [];

    /// <summary>The good lies free at another place or on the ground, or people at another place make it now.</summary>
    public bool Has(Good good, Entity asks)
    {
        if (!_known.TryGetValue(good, out var places))
        {
            _known[good] = places = [.. Places(good)];
        }
        return places.Count > (places.Contains(asks.Id) ? 1 : 0);
    }

    // The goods that a workshop keeps for its own work are not free.
    private IEnumerable<int> Places(Good good) =>
        Ownership.All<Stock>(world, city).Where(item => item.Component.Held[good] > 0 && world.Has<Building>(item.Entity) && !world.Has<Household>(item.Entity) && Storage.Offers(world, item.Entity, good)).Select(item => item.Entity.Id)
            .Concat(Ownership.All<Pile>(world, city).Where(item => item.Component.Good == good).Select(item => item.Entity.Id))
            .Concat(Ownership.All<Job>(world, city).Select(item => item.Component.Workplace).Distinct()
                .Where(id => world.TryGet<Building>(new(id), out var place) && place.Kind.Makes(good) && (place.Kind.Gathers == good || Storage.CanCraft(world, new(id)))));
}
