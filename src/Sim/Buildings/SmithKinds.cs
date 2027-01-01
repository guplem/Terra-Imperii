using Terra.Sim.Actions;
using Terra.Sim.Goods;

namespace Terra.Sim.Buildings;

/// <summary>The rows of <see cref="BuildingKinds"/> for the way from the ore to the tool.</summary>
internal static class SmithKinds
{
    /// <summary>It gives work only while logs are left: see <c>WorkFire.TakesLogs</c>.</summary>
    public static readonly BuildingKind CharcoalMound =
        new(4, 4, Amounts.Of((Good.Wood, 4), (Good.Straw, 4)), 30_000, 2_500)
        {
            Role = Role.Charcoal,
            Stage = 4,
            Jobs = 1,
            Pay = new(4, 7),
            Recipes = [new(Deed.Shape, Amounts.Of((Good.Wood, 2)), Good.Charcoal, 3, 40_000)],
            OutputLimit = 12,
            LandNeeds = Good.Ore,
        };

    public static readonly BuildingKind Smelter =
        new(5, 5, Amounts.Of((Good.Wood, 6), (Good.Stone, 8), (Good.Clay, 12)), 90_000, 2_500)
        {
            Role = Role.Smelter,
            Stage = 4,
            Jobs = 1,
            Pay = new(1, 4),
            Recipes = [new(Deed.Shape, Amounts.Of((Good.Ore, 2), (Good.Charcoal, 2)), Good.Metal, 1, 60_000)],
            OutputLimit = 6,
            LandNeeds = Good.Ore,
        };

    public static readonly BuildingKind Smithy =
        new(6, 4, Amounts.Of((Good.Wood, 10), (Good.Stone, 10), (Good.Clay, 6)), 110_000, 2_500)
        {
            Role = Role.Tools,
            Stage = 4,
            Jobs = 1,
            Pay = new(2, 7),
            Recipes = [.. MetalTools.Concat(BuildingKinds.SimpleTools).Select(BuildingKinds.ToolAtBench)],
            OutputLimit = 4,
            LandNeeds = Good.Ore,
        };

    private static IEnumerable<Good> MetalTools => [Good.MetalAxe, Good.MetalPick, Good.MetalSpade, Good.MetalFieldTools];
}
