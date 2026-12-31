using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Tests.Civilizations;

// A people that only the tests know. They grind and cook in one place, the market, and so they have no mill and no
// bakery. They also have no temple, no brick house, no school, no
// training ground and no wool. The game never sees their number.
internal static class MaizePeople
{
    public static readonly Civilization Civilization = (Civilization)200;

    public static readonly BuildingType[] Lacks =
        [BuildingType.Mill, BuildingType.Bakery, BuildingType.BrickHouse, BuildingType.Temple, BuildingType.School, BuildingType.TrainingGround,
            BuildingType.Sheepfold, BuildingType.Weaver];

    /// <summary>They bake nothing and eat the grain, and they pay for a farm with bread. All their buildings are on the first page.</summary>
    public static readonly Civilization GrainEaters = (Civilization)201;

    static MaizePeople()
    {
        PeopleKinds.Add(Civilization, Kind);
        PeopleKinds.Add(GrainEaters, new(
            new()
            {
                BuildingType.Hut,
                BuildingType.Store,
                BuildingType.WoodCamp,
                BuildingType.Quarry,
                { BuildingType.Farm, shared => shared with { Cost = shared.Cost.With(Good.Bread, 30) } },
                BuildingType.Well,
                BuildingType.Road,
            },
            ["Grain Field"],
            [new(Piece.SeedRows, Statistic.SacksHarvested, 50)]));
    }

    public static PeopleKind Kind { get; } = new(
        new()
        {
            { BuildingType.Hut, shared => shared with { Cost = Amounts.Of((Good.Wood, 6)) } },
            BuildingType.Store,
            BuildingType.WoodCamp,
            BuildingType.Quarry,
            BuildingType.Farm,
            BuildingType.Well,
            BuildingType.Road,
            {
                BuildingType.Market, shared => shared with
                {
                    Jobs = 1,
                    Skill = Skill.Baking,
                    Recipes = [new(Deed.Bake, Amounts.Of((Good.Grain, 1), (Good.Water, 1)), Good.Bread, 5, 40_000)],
                    OutputLimit = 30,
                }
            },
        },
        ["Maize Hill", "Green Valley"],
        [new(Piece.SeedRows, Statistic.SacksHarvested, 50), new(Piece.Weights, Statistic.LoavesBaked, 40)]);

    /// <summary>The city of the player, or another one, becomes a city of this people.</summary>
    public static void Settle(SmallTown town) => Culture.Settle(town.World, Civilization);
}
