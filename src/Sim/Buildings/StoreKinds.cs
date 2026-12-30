using Terra.Sim.Goods;

namespace Terra.Sim.Buildings;

/// <summary>
/// The rows of <see cref="BuildingKinds"/> for the special stores. Each one keeps one kind of goods, and much more of it than a
/// general store. It is also cheaper, so a city that builds the right one saves goods and walks.
/// </summary>
internal static class StoreKinds
{
    /// <summary>A barn on high feet, where no mouse comes.</summary>
    public static readonly BuildingKind Granary =
        new(4, 5, Amounts.Of((Good.Wood, 8), (Good.Straw, 4), (Good.Stone, 4)), 80_000, 2_500)
        {
            Role = Role.Store,
            Stage = 2,
            Jobs = 4,
            Pay = new(0, 0) { Bring = 7 },
            ShelfLimit = 200,
            Keeps = [GoodGroup.Food],
        };

    /// <summary>Open ground with a low fence. Logs and stones need no roof, so it costs nearly nothing.</summary>
    public static readonly BuildingKind Yard =
        new(6, 5, Amounts.Of((Good.Wood, 4)), 20_000, 2_500)
        {
            Role = Role.Store,
            Stage = 1,
            Jobs = 4,
            Pay = new(0, 0) { Bring = 7 },
            ShelfLimit = 150,
            Keeps = [GoodGroup.Building],
        };

    /// <summary>A strong house with racks along its walls.</summary>
    public static readonly BuildingKind Armory =
        new(4, 4, Amounts.Of((Good.Wood, 10), (Good.Stone, 4)), 70_000, 2_500)
        {
            Role = Role.Store,
            Stage = 2,
            Jobs = 2,
            Pay = new(0, 0) { Bring = 7 },
            ShelfLimit = 40,
            Keeps = [GoodGroup.Tools, GoodGroup.Arms],
        };
}
