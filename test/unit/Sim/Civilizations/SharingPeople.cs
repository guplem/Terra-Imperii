using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.History;
using Terra.Sim.Knowledge;

namespace Terra.Sim.Tests.Civilizations;

// A people that only the tests know. It shares the bricks of Rome and the walled garden of Egypt, and has a house of its own.
internal static class SharingPeople
{
    public static readonly Civilization Civilization = (Civilization)202;

    public static PeopleKind Kind { get; } = new(
        new()
        {
            BuildingType.Hut,
            BuildingType.Store,
            BuildingType.WoodCamp,
            BuildingType.Quarry,
            BuildingType.Farm,
            BuildingType.Well,
            BuildingType.Road,
            { BuildingType.BrickHouse, shared => shared with { Width = 6 } },
            BuildingType.School,
        },
        ["Shared Hill"],
        [new(Piece.Bricks, Statistic.StonesDug, 90), new(Piece.WalledGarden, Statistic.BuildingsFinished, 7), new(Piece.SeedRows, Statistic.SacksHarvested, 50)]);

    static SharingPeople() => PeopleKinds.Add(Civilization, Kind);
}
