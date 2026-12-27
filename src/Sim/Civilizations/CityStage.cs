using Terra.Sim.Buildings;

namespace Terra.Sim.Civilizations;

/// <summary>One step in the growth of a city, such as a village. Each people has its own list of them, in their order.</summary>
/// <param name="name">The key of its name is <c>stage.</c> and this name.</param>
/// <param name="buildings">What comes with this step. A building that is not here yet comes with a later one.</param>
public sealed class CityStage(string name, params IReadOnlyList<BuildingType> buildings)
{
    public string Name => name;

    public IReadOnlyList<BuildingType> Buildings => buildings;

    /// <summary>
    /// The steps of Rome. A people with no list of its own has these. The first one has what mud, straw and wood can make, and
    /// the simplest building of each work that the first year needs, such as the mill for the bread.
    /// </summary>
    public static IReadOnlyList<CityStage> Shared { get; } =
    [
        new(
            "Village",
            BuildingType.Hut,
            BuildingType.Shelter,
            BuildingType.DugWell,
            BuildingType.FieldChest,
            BuildingType.GatherersCamp,
            BuildingType.HuntersCamp,
            BuildingType.Mill,
            BuildingType.Oven,
            BuildingType.ChoppingPlace,
            BuildingType.Quarry,
            BuildingType.ClayPit,
            BuildingType.ToolBench,
            BuildingType.Potter,
            BuildingType.Canal,
            BuildingType.Footbridge,
            BuildingType.Shrine),
        new(
            "Town",
            BuildingType.BrickHouse,
            BuildingType.Store,
            BuildingType.Well,
            BuildingType.Farm,
            BuildingType.Bakery,
            BuildingType.WoodCamp,
            BuildingType.Sheepfold,
            BuildingType.Weaver,
            BuildingType.Road,
            BuildingType.Stable,
            BuildingType.School,
            BuildingType.Market,
            BuildingType.TrainingGround),
        new(
            "City",
            BuildingType.Temple,
            BuildingType.StoneBridge),
    ];
}
