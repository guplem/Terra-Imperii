using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Goods;

namespace Terra.Sim.Buildings;

/// <summary>The rows of <see cref="BuildingKinds"/> for the places that dig in the ground.</summary>
internal static class DigKinds
{
    /// <summary>It gives small stones.</summary>
    public static readonly BuildingKind Quarry =
        new(6, 5, Amounts.Of((Good.Wood, 6)), 50_000, 6_000)
        {
            Role = Role.Stone,
            Stage = 2,
            Jobs = 3,
            Pay = new(2, 7),
            Skill = Skill.Quarrying,
            Tool = ToolUse.Pick,
            Recipes = [new(Deed.Dig, Amounts.Empty, Good.Stone, 1, 40_000)],
            OutputLimit = 12,
            Rock = 4_000,
        };

    /// <summary>A shallow hole in the red ground, with a roof of straw for the wet clay.</summary>
    public static readonly BuildingKind ClayPit =
        new(5, 4, Amounts.Of((Good.Wood, 3), (Good.Straw, 2)), 20_000, 2_500)
        {
            Role = Role.Clay,
            Stage = 1,
            Jobs = 2,
            Pay = new(2, 3),
            Skill = Skill.Quarrying,
            Tool = ToolUse.Spade,
            Recipes = [new(Deed.Dig, Amounts.Empty, Good.Clay, 1, 12_000)],
            OutputLimit = 12,
        };

    /// <summary>Wedges split a block off, so it takes less time than its weight in small stones.</summary>
    public static readonly BuildingKind BlockQuarry =
        new(6, 5, Amounts.Of((Good.Wood, 10), (Good.Stone, 6)), 100_000, 6_000)
        {
            Role = Role.Blocks,
            Stage = 4,
            Jobs = 4,
            Pay = new(1, 5),
            Skill = Skill.Quarrying,
            Tool = ToolUse.Pick,
            Recipes = [new(Deed.Dig, Amounts.Empty, Good.Block, 1, 60_000)],
            DigsFrom = Good.Stone,
            GroundForOne = 3,
            OutputLimit = 12,
            Rock = 4_000,
        };

    /// <summary>Two people with picks. Ore is as hard as stone.</summary>
    public static readonly BuildingKind Mine =
        new(6, 5, Amounts.Of((Good.Wood, 12), (Good.Stone, 4)), 60_000, 6_000)
        {
            Role = Role.Ore,
            Stage = 4,
            Jobs = 2,
            Pay = new(2, 7),
            Skill = Skill.Quarrying,
            Tool = ToolUse.Pick,
            Recipes = [new(Deed.Dig, Amounts.Empty, Good.Ore, 1, 40_000)],
            OutputLimit = 12,
            LandNeeds = Good.Ore,
            Rock = 4_000,
        };
}
