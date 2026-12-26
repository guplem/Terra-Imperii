using Terra.Sim.Buildings;
using Terra.Sim.Knowledge;
using Terra.Sim.Transport;

namespace Terra.Sim.Civilizations.Peoples;

internal static class Rome
{
    public static readonly PeopleKind Kind = new(
        [
            BuildingType.Hut,
            BuildingType.Store,
            BuildingType.WoodCamp,
            BuildingType.Quarry,
            BuildingType.Farm,
            BuildingType.Mill,
            BuildingType.Bakery,
            BuildingType.Well,
            BuildingType.Road,
            BuildingType.Canal,
            BuildingType.BrickHouse,
            BuildingType.Temple,
            BuildingType.Market,
            BuildingType.School,
            BuildingType.TrainingGround,
            BuildingType.Sheepfold,
            BuildingType.Weaver,
            BuildingType.Footbridge,
            BuildingType.GatherersCamp,
            BuildingType.ToolBench,
            BuildingType.Stable,
        ],

        // Towns that were neighbors of Rome.
        ["Gabii", "Tibur", "Veii", "Falerii", "Praeneste", "Lavinium", "Ardea", "Caere"],
        RomanBook.Rows,
        CarrierType.HandCart,
        CarrierType.Donkey,
        CarrierType.OxCart);
}
