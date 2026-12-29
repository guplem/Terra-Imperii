using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Transport;

namespace Terra.Sim.Civilizations.Peoples;

internal static class Rome
{
    public static readonly PeopleKind Kind = new(
        new()
        {
            // Mud, straw and a few poles.
            { BuildingType.Hut, shared => shared with { Cost = Amounts.Of((Good.Wood, 6), (Good.Straw, 6)) } },
            BuildingType.Shelter,
            BuildingType.FieldChest,
            BuildingType.ChoppingPlace,
            BuildingType.DugWell,
            BuildingType.Shrine,
            BuildingType.Store,
            BuildingType.WoodCamp,
            BuildingType.Quarry,
            BuildingType.Farm,
            BuildingType.Mill,

            // Its thick walls keep the heat, so a log lasts twice as long as in an oven.
            { BuildingType.Bakery, shared => shared with { LogTicks = Calendar.TicksPerDay / 2 } },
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
            BuildingType.ClayPit,
            BuildingType.Potter,
            BuildingType.Oven,
            BuildingType.HuntersCamp,
            BuildingType.StoneBridge,
            BuildingType.TrainingClearing,
            BuildingType.Square,
        },

        // Towns that were neighbors of Rome.
        ["Gabii", "Tibur", "Veii", "Falerii", "Praeneste", "Lavinium", "Ardea", "Caere"],
        RomanBook.Rows,
        CarrierType.HandCart,
        CarrierType.Donkey,
        CarrierType.OxCart)
    {
        // Some loaves lie in the homes, because the shelter is small.
        Start = new(Amounts.Of((Good.Wood, 16), (Good.Straw, 12), (Good.Stone, 6), (Good.Grain, 24), (Good.Bread, 30), (Good.StoneAxe, 1), (Good.WoodFieldTools, 2)))
        {
            InEachHome = Amounts.Of((Good.Bread, 10)),
        },
    };
}
