using Terra.Sim.Actions;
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

            // Each one keeps one kind of goods, and much more of it.
            BuildingType.Granary,
            BuildingType.Yard,
            BuildingType.Armory,

            BuildingType.WoodCamp,

            // A shallow hole for two people. The rock with the crane gives the blocks.
            {
                BuildingType.Quarry, shared => shared with
                {
                    Width = 3,
                    Depth = 3,
                    Cost = Amounts.Of((Good.Wood, 4)),
                    Work = 25_000,
                    MostRise = 3_500,
                    Stage = 1,
                    Jobs = 2,
                    Rock = 1_800,
                }
            },
            BuildingType.BlockQuarry,

            // A house of timber and clay.
            { BuildingType.Farm, shared => shared with { Cost = Amounts.Of((Good.Wood, 10), (Good.Clay, 6)) } },

            // Posts, walls of mud and a roof of straw. Only the stones that grind are of stone.
            { BuildingType.Mill, shared => shared with { Cost = Amounts.Of((Good.Wood, 8), (Good.Straw, 4), (Good.Stone, 4)) } },

            // Its thick walls keep the heat, so a log lasts twice as long as in an oven.
            { BuildingType.Bakery, shared => shared with { LogTicks = Calendar.TicksPerDay / 2 } },

            // The lined well: a ring of brick, and a pulley with a counterweight. So the same hands draw 30% more.
            {
                BuildingType.Well, shared => shared with
                {
                    Cost = Amounts.Of((Good.Wood, 4), (Good.Stone, 8), (Good.Bricks, 4)),
                    Recipes = [new(Deed.DrawWater, Amounts.Empty, Good.Water, 2, 6_150)],
                }
            },
            BuildingType.Road,
            BuildingType.Canal,

            // Two families have room in it, and its roof is of tiles.
            {
                BuildingType.BrickHouse, shared => shared with
                {
                    Cost = Amounts.Of((Good.Wood, 8), (Good.Stone, 4), (Good.Bricks, 16)),
                    Home = new(8, shared.Home!.Comfort),
                }
            },
            { BuildingType.Temple, shared => shared with { Cost = Amounts.Of((Good.Wood, 8), (Good.Block, 24), (Good.Bricks, 12)) } },
            BuildingType.Market,
            { BuildingType.School, shared => shared with { Cost = Amounts.Of((Good.Wood, 12), (Good.Straw, 6)) } },
            BuildingType.TrainingGround,
            { BuildingType.Sheepfold, shared => shared with { Cost = Amounts.Of((Good.Wood, 8), (Good.Straw, 4)) } },
            { BuildingType.Weaver, shared => shared with { Cost = Amounts.Of((Good.Wood, 10), (Good.Straw, 4)) } },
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
            BuildingType.TimberHouse,
            BuildingType.TimberTemple,
            BuildingType.Kiln,
            BuildingType.Warehouse,
            BuildingType.EstateFarm,
            BuildingType.Mine,
            BuildingType.CharcoalMound,
            BuildingType.Smelter,
            BuildingType.Smithy,
        },

        // Towns that were neighbors of Rome.
        ["Gabii", "Tibur", "Veii", "Falerii", "Praeneste", "Lavinium", "Ardea", "Caere"],
        RomanBook.Rows,
        CarrierType.HandCart,
        CarrierType.Donkey,
        CarrierType.OxCart)
    {
        // The least that lives for ever with no order and still grows. The bread lasts until the first
        // harvest, so a new game begins with no warning.
        Start = new(Amounts.Of((Good.Wood, 16), (Good.Straw, 12), (Good.Stone, 6), (Good.Bread, 48), (Good.StoneAxe, 1), (Good.WoodFieldTools, 2)))
        {
            Adults = 4,
            Children = 2,
            Homes = 2,
            Plots = 30,
        },
    };
}
