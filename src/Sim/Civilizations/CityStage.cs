using Terra.Sim.Buildings;

namespace Terra.Sim.Civilizations;

/// <summary>One step in the growth of a city, such as a village. Each people has its own list of them, in their order.</summary>
/// <param name="name">The key of its name is <c>stage.</c> and this name.</param>
/// <param name="people">The city takes this step when so many people live there. See <see cref="StageRules"/>.</param>
/// <param name="buildings">What comes with this step. A building that is not here yet comes with a later one.</param>
public sealed class CityStage(string name, int people, params IReadOnlyList<BuildingType> buildings)
{
    // They come from `bun run measure-rules --growing=60`, so look at it again after a change of the growth. A home, food, wood and a
    // good mood bring each person, so the number of the people proves all of them.
    // The person chose the 20 of the town.
    internal const int TownPeople = 20;
    internal const int CityPeople = 50;

    public string Name => name;

    public int People => people;

    public IReadOnlyList<BuildingType> Buildings => buildings;

    /// <summary>
    /// The steps of Rome. A people with no list of its own has these. The first one has what mud, straw and wood can make, and
    /// the simplest building of each work that the first year needs, such as the mill for the bread.
    /// </summary>
    public static IReadOnlyList<CityStage> Shared { get; } =
    [
        new(
            "Village",
            0,
            BuildingType.Hut,
            BuildingType.Shelter,
            BuildingType.Yard,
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
            BuildingType.Shrine,
            BuildingType.TrainingClearing,
            BuildingType.Square),
        new(
            "Town",
            TownPeople,
            BuildingType.TimberHouse,
            BuildingType.BrickHouse,
            BuildingType.Kiln,
            BuildingType.Store,
            BuildingType.Granary,
            BuildingType.Armory,
            BuildingType.Well,
            BuildingType.Farm,
            BuildingType.Bakery,
            BuildingType.WoodCamp,
            BuildingType.BlockQuarry,
            BuildingType.Sheepfold,
            BuildingType.Weaver,
            BuildingType.Road,
            BuildingType.Stable,
            BuildingType.School,
            BuildingType.Market,
            BuildingType.TimberTemple,
            BuildingType.TrainingGround),
        new(
            "City",
            CityPeople,
            BuildingType.Temple,
            BuildingType.StoneBridge,
            BuildingType.Warehouse,
            BuildingType.EstateFarm,
            BuildingType.Mine,
            BuildingType.CharcoalMound,
            BuildingType.Smelter,
            BuildingType.Smithy),
    ];
}
