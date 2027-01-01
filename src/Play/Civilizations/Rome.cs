using Terra.Play.Maps.Drawing;
using Terra.Play.Pets;
using Terra.Sim.Buildings;

namespace Terra.Play.Civilizations;

internal static class Rome
{
    public static readonly CivilizationKind Kind = new(
        new Dictionary<BuildingType, string>
        {
            [BuildingType.Hut] = "humble/hut",
            [BuildingType.Shelter] = "humble/shelter",
            [BuildingType.FieldChest] = "humble/field",
            [BuildingType.ChoppingPlace] = "humble/chopping-place",
            [BuildingType.DugWell] = "humble/well",
            [BuildingType.Shrine] = "humble/shrine",
            [BuildingType.Store] = "timber/store",
            [BuildingType.WoodCamp] = "wood-camp",
            [BuildingType.Quarry] = "humble/stone-pit",
            [BuildingType.BlockQuarry] = "quarry",
            [BuildingType.Farm] = "timber/farm-house",
            [BuildingType.Mill] = "timber/mill",
            [BuildingType.Bakery] = "bakery",
            [BuildingType.Well] = "well",
            [BuildingType.BrickHouse] = "brick-house",
            [BuildingType.Temple] = "temple",
            [BuildingType.Market] = "market-stalls",
            [BuildingType.Footbridge] = "footbridge",
            [BuildingType.School] = "timber/school",
            [BuildingType.TrainingGround] = "training-ground",
            [BuildingType.Sheepfold] = "timber/sheepfold",
            [BuildingType.Weaver] = "timber/weaver",
            [BuildingType.GatherersCamp] = "gatherers-camp",
            [BuildingType.ToolBench] = "tool-bench",
            [BuildingType.Stable] = "stable",
            [BuildingType.ClayPit] = "humble/clay-pit",
            [BuildingType.Potter] = "humble/potter",
            [BuildingType.Oven] = "humble/oven",
            [BuildingType.HuntersCamp] = "humble/hunters-camp",
            [BuildingType.StoneBridge] = "stone-bridge",
            [BuildingType.TrainingClearing] = "humble/training-clearing",
            [BuildingType.Square] = "humble/square",

            // Walls of brick and roofs of tiles.
            [BuildingType.Kiln] = "kiln",
            [BuildingType.Warehouse] = "warehouse",
            [BuildingType.EstateFarm] = "estate-farm",

            // STAND-INS until the models of #356 are ready: docs/plans/iron.md lists them.
            [BuildingType.Mine] = "quarry",
            [BuildingType.CharcoalMound] = "humble/oven",
            [BuildingType.Smelter] = "kiln",
            [BuildingType.Smithy] = "bakery",

            // Posts of timber, walls of mud and roofs of straw. The models of brick and stone wait for later stages.
            [BuildingType.TimberHouse] = "timber/house",
            [BuildingType.TimberTemple] = "timber/temple",

            // The special stores.
            [BuildingType.Yard] = "humble/yard",
            [BuildingType.Granary] = "timber/granary",
            [BuildingType.Armory] = "timber/armory",
        },
        new(
            NameRule.RomanFamily,
            ["Livia", "Julia", "Claudia", "Aurelia", "Octavia", "Marcia", "Cornelia", "Flavia", "Antonia", "Valeria", "Lucia", "Tullia", "Sabina", "Drusilla", "Fabia", "Servilia"],
            ["Marcus", "Lucius", "Gaius", "Titus", "Quintus", "Publius", "Aulus", "Decimus", "Servius", "Tiberius", "Gnaeus", "Manius", "Sextus", "Appius", "Cassius", "Varro"])
        {
            Families = ["Fabricia", "Sergia", "Horatia", "Cloelia", "Curtia", "Aemilia", "Tarquitia", "Naevia", "Caelia", "Vibia", "Otacilia"],
        },
        "roman")
    {
        // Correct Latin: the name of an old family, or what a ruler hopes for. The curtain, the saves and the charts show it.
        Cities = new(
            ["Imperium"],
            [
                "Aelium", "Aemilium", "Antonium", "Aurelium", "Caecilium", "Calpurnium", "Cassium", "Claudium", "Cornelium", "Domitium",
                "Fabium", "Flavium", "Furium", "Horatium", "Iulium", "Iunium", "Licinium", "Livium", "Marcium", "Octavium",
                "Pompeium", "Sempronium", "Septimium", "Sergium", "Servilium", "Sulpicium", "Terentium", "Tullium", "Ulpium", "Valerium",
                "Augustum", "Aureum", "Beatum", "Clarum", "Fecundum", "Felix", "Firmum", "Florens", "Fortunatum", "Iustum",
                "Laetum", "Modestum", "Novum", "Pacatum", "Placidum", "Potens", "Rusticum", "Salutare", "Serenum", "Silvestre",
                "Tranquillum",
            ]),
        Boards = [BuildingType.Store, BuildingType.Warehouse, BuildingType.Granary],
        Clothes = Clothes.Roman,

        // Marble, bronze and terracotta.
        Palette = new()
        {
            Ground = "f4eddf",
            GroundShade = "e2d6c0",
            Border = "a9773a",
            BorderLight = "e0b468",
            BorderDark = "6b4520",
            Band = "b4512f",
            BandLight = "c86440",
            BandDark = "8a3a20",
            Ink = "3b271a",
            SoftInk = "6e5642",
            Button = "eadfc9",
            ButtonLight = "fff6e2",
            ButtonActive = "efc987",
            ButtonDown = "d9b98a",
            Field = "fffaf0",
            Hollow = "d8c9aa",
            HollowDark = "cbb994",
            Niche = "d9c7a3",
        },
        Grave = "grave",
        Frame = Frame.Meander,
        Map = MapStyle.Atlas,

        // The cornu, a large round horn of bronze.
        Horn = "horn",

        // docs/civilizations/README.md says which names have a source and which ones are uncertain.
        Pets = new(33, [(PetKind.WatchDog, 3), (PetKind.HouseDog, 2)])
        {
            Names = new Dictionary<PetKind, IReadOnlyList<string>>
            {
                [PetKind.WatchDog] = ["Ferox", "Celer", "Lupa", "Cerva", "Tigris", "Lacon", "Spoude"],
                [PetKind.HouseDog] = ["Issa", "Margarita", "Myia", "Aura", "Roma"],
            },
        },
    };
}
