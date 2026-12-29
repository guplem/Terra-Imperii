using Terra.Sim.Buildings;
using Terra.Sim.Knowledge;
using Terra.Sim.Transport;

namespace Terra.Sim.Civilizations.Peoples;

/// <summary>The New Kingdom. <c>docs/civilizations/egypt.md</c> has the facts and their sources.</summary>
internal static class Egypt
{
    public static readonly PeopleKind Kind = new(
        new()
        {
            { BuildingType.Hut, shared => shared with { Width = 4, Depth = 4 } },
            { BuildingType.Store, shared => shared with { Width = 7, Depth = 6 } },
            BuildingType.WoodCamp,
            BuildingType.Quarry,
            BuildingType.Farm,
            BuildingType.Mill,
            { BuildingType.Bakery, shared => shared with { Width = 6, Depth = 5 } },

            // The shaduf and its garden belong to the well.
            { BuildingType.Well, shared => shared with { Width = 4, Depth = 3 } },
            BuildingType.Road,
            BuildingType.Canal,

            // A villa with its walled garden.
            { BuildingType.BrickHouse, shared => shared with { Width = 7, Depth = 9 } },
            { BuildingType.Temple, shared => shared with { Width = 5, Depth = 8 } },
            BuildingType.Market,
            BuildingType.School,
            BuildingType.TrainingGround,
            BuildingType.Sheepfold,
            BuildingType.Weaver,
            BuildingType.Footbridge,
            BuildingType.ToolBench,
            BuildingType.Stable,
            BuildingType.TrainingClearing,
            BuildingType.Square,
        },

        // The handbook knows donkeys and no cart for goods, so donkeys carry the heavy goods.
        // The Egyptian names, such as Waset for Thebes.
        ["Waset", "Iunu", "Khemenu", "Nekheb", "Iunet", "Nekhen", "Tjenu"],
        EgyptianBook.Rows,
        CarrierType.Donkey)
    {
        // Mud brick is the first material here, so the village already has what Rome builds later. The city grows with its gods.
        Stages =
        [
            new(
                "Village",
                0,
                BuildingType.Hut,
                BuildingType.Store,
                BuildingType.Well,
                BuildingType.Farm,
                BuildingType.Mill,
                BuildingType.Bakery,
                BuildingType.WoodCamp,
                BuildingType.Quarry,
                BuildingType.ToolBench,
                BuildingType.Canal,
                BuildingType.Footbridge,
                BuildingType.TrainingClearing,
                BuildingType.Square),
            new(
                "Town",
                CityStage.TownPeople,
                BuildingType.BrickHouse,
                BuildingType.Sheepfold,
                BuildingType.Weaver,
                BuildingType.Road,
                BuildingType.Stable,
                BuildingType.School,
                BuildingType.Market,
                BuildingType.TrainingGround),
            new("City", CityStage.CityPeople, BuildingType.Temple),
        ],
    };
}
