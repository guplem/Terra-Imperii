using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

namespace Terra.Sim.Knowledge;

/// <summary>The table of all pieces, in the order of their names. It says what each one opens or improves.</summary>
public static class PieceKinds
{
    public static IReadOnlyList<PieceKind> All { get; } =
    [
        new(Piece.SeedRows, Realm.Earth) { Gain = Gain.Sowing, Percent = 25 },
        new(Piece.Sickle, Realm.Earth) { Gain = Gain.FieldToolLife, Percent = 50 },
        new(Piece.Plough, Realm.Earth) { Gain = Gain.Sowing, Percent = 25 },
        new(Piece.ThreshingFloor, Realm.Earth) { Gain = Gain.Barn, Percent = 50 },
        new(Piece.Calendar, Realm.Earth) { Gain = Gain.Harvest, Percent = 20 },

        // Wooden wedges split a rock in a straight line. All digging is faster with them, and only with them people cut blocks.
        new(Piece.Wedges, Realm.Stone) { Opens = [new(BuildingType.BlockQuarry, Civilization.Rome)], Gain = Gain.Digging, Percent = 20 },
        new(Piece.Mortar, Realm.Stone) { Gain = Gain.Building, Percent = 20 },
        new(Piece.Bricks, Realm.Stone)
        {
            Opens =
            [
                new(BuildingType.Kiln, Civilization.Rome), new(BuildingType.BrickHouse, Civilization.Rome),
                BuildingType.Warehouse, BuildingType.EstateFarm,
            ],
        },

        // A people that learns the temple from Rome needs its blocks too, so this piece brings the quarry for them.
        new(Piece.Arch, Realm.Stone) { Opens = [new(BuildingType.Temple, Civilization.Rome), new(BuildingType.StoneBridge, Civilization.Rome), new(BuildingType.BlockQuarry, Civilization.Rome)] },
        new(Piece.Crane, Realm.Stone) { Gain = Gain.Building, Percent = 30 },

        new(Piece.AxeHeads, Realm.Hands) { Gain = Gain.ToolLife, Percent = 50 },
        new(Piece.FrameSaw, Realm.Hands) { Gain = Gain.Building, Percent = 10 },
        new(Piece.DomeOven, Realm.Hands) { Gain = Gain.Bread, Percent = 20 },
        new(Piece.Millstones, Realm.Hands) { Gain = Gain.Grinding, Percent = 25 },
        new(Piece.WaterWheel, Realm.Hands) { Gain = Gain.Grinding, Percent = 40 },

        // Rome builds it over the lined well, which has the gain in its row. It names no inventors, so other peoples hang it over their own well.
        new(Piece.WellPulley, Realm.Hands) { Opens = [BuildingType.Well], Gain = Gain.Water, Percent = 30, IsGainInBuilding = true },

        new(Piece.Writing, Realm.People) { Gain = Gain.Lessons, Percent = 25 },
        new(Piece.Weights, Realm.People) { Opens = [BuildingType.Market] },
        new(Piece.Accounts, Realm.People) { Gain = Gain.Shelves, Percent = 25 },
        new(Piece.Herbs, Realm.People) { Gain = Gain.LongLife, Percent = 8 },

        new(Piece.Shaduf, Realm.Earth) { Gain = Gain.Water, Percent = 30 },
        new(Piece.WalledGarden, Realm.Earth) { Opens = [new(BuildingType.BrickHouse, Civilization.Egypt)] },
        new(Piece.GreatStoneTemples, Realm.Stone) { Opens = [new(BuildingType.Temple, Civilization.Egypt)] },
        new(Piece.PapyrusSheets, Realm.People) { Gain = Gain.Lessons, Percent = 25 },

        // The store and the farm name no inventors: each people without this piece builds its own from the start.
        new(Piece.Carpentry, Realm.Hands)
        {
            Opens = [new(BuildingType.TimberHouse, Civilization.Rome), BuildingType.Store, BuildingType.Granary, BuildingType.Armory, BuildingType.Farm, new(BuildingType.TimberTemple, Civilization.Rome)],
        },

        // It names no inventors, because only a people with these buildings has a use for it.
        new(Piece.Smelting, Realm.Hands) { Opens = [BuildingType.Mine, BuildingType.CharcoalMound, BuildingType.Smelter, BuildingType.Smithy] },
    ];

    public static PieceKind Of(Piece piece) => All[(int)piece - 1];
}
