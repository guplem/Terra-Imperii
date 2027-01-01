using Terra.Sim.Civilizations;

namespace Terra.Sim.Buildings;

/// <summary>
/// Where the door of each building is along its front, in millimetres from the middle. A positive number is to the east of
/// a front that looks to the south. A test compares it with the models, and it says the number of a new one.
/// </summary>
internal static class Doors
{
    private static readonly Dictionary<(BuildingType, Civilization), int> Asides = new()
    {
        [(BuildingType.Hut, Civilization.Rome)] = 200,
        [(BuildingType.Store, Civilization.Rome)] = -330,
        [(BuildingType.WoodCamp, Civilization.Rome)] = 450,
        [(BuildingType.Quarry, Civilization.Rome)] = 0,
        [(BuildingType.BlockQuarry, Civilization.Rome)] = 320,
        [(BuildingType.Farm, Civilization.Rome)] = -190,
        [(BuildingType.Mill, Civilization.Rome)] = -1_770,
        [(BuildingType.Bakery, Civilization.Rome)] = -1_590,
        [(BuildingType.Well, Civilization.Rome)] = 570,
        [(BuildingType.BrickHouse, Civilization.Rome)] = -2_080,
        [(BuildingType.TimberHouse, Civilization.Rome)] = -1_860,
        [(BuildingType.Sheepfold, Civilization.Rome)] = -50,
        [(BuildingType.Weaver, Civilization.Rome)] = -2_250,
        [(BuildingType.ClayPit, Civilization.Rome)] = 200,
        [(BuildingType.Potter, Civilization.Rome)] = 200,
        [(BuildingType.Shelter, Civilization.Rome)] = 1_000,
        [(BuildingType.ChoppingPlace, Civilization.Rome)] = -200,
        [(BuildingType.HuntersCamp, Civilization.Rome)] = 200,
        [(BuildingType.Kiln, Civilization.Rome)] = -200,
        [(BuildingType.Warehouse, Civilization.Rome)] = -230,
        [(BuildingType.EstateFarm, Civilization.Rome)] = 140,

        // They follow the stand-in models of #356: docs/plans/iron.md.
        [(BuildingType.Mine, Civilization.Rome)] = 200,
        [(BuildingType.Smelter, Civilization.Rome)] = -300,
        [(BuildingType.CharcoalMound, Civilization.Rome)] = -400,
        [(BuildingType.Smithy, Civilization.Rome)] = 100,

        [(BuildingType.Hut, Civilization.Egypt)] = 290,
        [(BuildingType.WoodCamp, Civilization.Egypt)] = 450,
        [(BuildingType.Quarry, Civilization.Egypt)] = 320,
        [(BuildingType.Farm, Civilization.Egypt)] = -190,
        [(BuildingType.Mill, Civilization.Egypt)] = -1_580,
        [(BuildingType.Bakery, Civilization.Egypt)] = -1_330,
        [(BuildingType.Well, Civilization.Egypt)] = 270,
        [(BuildingType.BrickHouse, Civilization.Egypt)] = 430,
        [(BuildingType.Temple, Civilization.Egypt)] = -140,
        [(BuildingType.Sheepfold, Civilization.Egypt)] = 90,
        [(BuildingType.Weaver, Civilization.Egypt)] = -2_250,
    };

    // For each byte of a type and of a people, because each person at a wall asks in each tick.
    private static readonly int[] Table = [.. Enumerable.Range(0, 1 << 16).Select(i => Asides.GetValueOrDefault(((BuildingType)(i >> 8), (Civilization)(i & 255))))];

    /// <summary>A building that is not in the list has its door in the middle.</summary>
    public static int AsideOf(BuildingType type, Civilization builders) => Table[((byte)type << 8) | (byte)builders];
}
