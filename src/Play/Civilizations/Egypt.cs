using Terra.Play.Maps.Drawing;
using Terra.Play.Pets;
using Terra.Sim.Buildings;

namespace Terra.Play.Civilizations;

/// <summary>The New Kingdom. <c>docs/civilizations/egypt.md</c> has the facts and their sources.</summary>
internal static class Egypt
{
    public static readonly CivilizationKind Kind = new(
        new Dictionary<BuildingType, string>
        {
            [BuildingType.Hut] = "egypt/house",
            [BuildingType.Store] = "egypt/granary",
            [BuildingType.Bakery] = "egypt/bakery",
            [BuildingType.Well] = "egypt/well",
            // Logs over a river look the same everywhere.
            [BuildingType.Footbridge] = "footbridge",
            [BuildingType.BrickHouse] = "egypt/villa",
            [BuildingType.Temple] = "egypt/temple",
            [BuildingType.Market] = "egypt/market",
        },
        new(
            NameRule.Father,
            ["Merit", "Iyinofreti", "Sahti", "Webkhet", "Nodjemka", "Wadjetronpet", "Mertseger", "Hemtneter", "Mutaat", "Mehytkhati", "Tanehsy", "Nefertari", "Tuy", "Mahy", "Mekhaib", "Werel", "Taweret", "Tjel", "Wia", "Nubemshaset"],
            ["Kha", "Sennedjem", "Khabekhenet", "Ramose", "Neferhotep", "Nebnefer", "Pashed", "Qaha", "Huy", "Baki", "Harnefer", "Amenemope", "Nakhtamun", "Qen", "Nebre", "Khonsu", "Piay", "Nakhtmin", "Irynefer", "Neferabu"]),
        "egyptian")
    {
        // Walls with plaster. The ones of timber are for a land with woods. The quarry is the cut rock of the large one of Rome.
        Borrowed = new Dictionary<BuildingType, string>
        {
            [BuildingType.Quarry] = "quarry",
            [BuildingType.Farm] = "farm-house",
            [BuildingType.Mill] = "mill",
            [BuildingType.School] = "school",
            [BuildingType.Sheepfold] = "sheepfold",
            [BuildingType.Weaver] = "weaver",
        },
        Grave = "egypt/grave",
        Clothes = Clothes.Egyptian,
        Map = MapStyle.Papyrus,

        // docs/civilizations/egypt.md says which names have a source and which ones are uncertain.
        Pets = new(50, [(PetKind.Cat, 3), (PetKind.SlenderDog, 1)])
        {
            Names = new Dictionary<PetKind, IReadOnlyList<string>>
            {
                [PetKind.Cat] = ["Nedjem", "Tamiu", "Miu", "Nefer", "Nub"],
                [PetKind.SlenderDog] = ["Behkai", "Abaqer", "Pehtes", "Tekru", "Abuwtiyuw"],
            },
        },
        SpecialGoods = ["Papyrus", "Linen"],
        SpecialKnowledge = ["Shaduf", "FinestLinen", "GreatStoneTemples", "PapyrusSheets"],
    };
}
