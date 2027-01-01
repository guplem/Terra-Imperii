using Terra.Sim.Goods;
using Terra.Sim.Terrain;

namespace Terra.Sim.Deposits;

/// <summary>Where nature puts a material. Heights and distances are millimetres, and slopes are percent.</summary>
internal readonly record struct Habitat(int Lowest, int Highest, int Flattest, int Steepest, int NearestRiver, int FarthestRiver);

/// <summary>One zone that each land gets.</summary>
/// <param name="Corners">Its size, in corners of the land. One is 4 square metres.</param>
/// <param name="Walk">The wished walk from the first settlers, in metres.</param>
/// <param name="Heart">How rich the best place is, from 1 to 100.</param>
/// <param name="Edge">How rich the border is.</param>
internal readonly record struct ZoneSize(int Corners, int Walk, int Heart, int Edge);

/// <summary>
/// One row of the table of materials. A row and a building whose recipe digs the good are enough for the land and for
/// digging. `docs/architecture.md` lists what else needs a line: its sign on the map, the mayor, the talks and some texts.
/// </summary>
internal sealed class MaterialKind
{
    public required Good Good { get; init; }

    /// <summary>How the ground looks there.</summary>
    public required Ground Ground { get; init; }

    /// <summary>The wished places first, then easier ones, so that each land has the material.</summary>
    public required IReadOnlyList<Habitat> Habitats { get; init; }

    /// <summary>The first one is near the start, so that the first minutes stay easy.</summary>
    public required IReadOnlyList<ZoneSize> Zones { get; init; }

    /// <summary>
    /// The rich zones that only a larger land has, from the near one to the far one. They are a reason to live at a second
    /// place. Each size of the land takes three more of them than the one before.
    /// </summary>
    public IReadOnlyList<ZoneSize> FarZones { get; init; } = [];

    /// <summary>
    /// The later zones stay at least half of their wished way from the start, because the first fields want the same ground.
    /// </summary>
    public bool LeavesTheFields { get; init; }

    /// <summary>
    /// No zone is near the start, and the first ones lie farther on a larger land, because its people have more room to walk.
    /// </summary>
    public bool IsFar { get; init; }

    /// <summary>The units under 100 corners of the richest ground.</summary>
    public required int Yield { get; init; }

    /// <summary>The height of its steps in the ground, or 0 for soft ground.</summary>
    public int Ledge { get; init; }

    /// <summary>One large rock for so many corners, or 0 for none.</summary>
    public int CornersForRock { get; init; }
}

internal static class MaterialKinds
{
    /// <summary>A size that a recipe of a real place can give to a famous zone.</summary>
    public static readonly ZoneSize Famous = new(2_600, 0, 100, 35);

    public static readonly MaterialKind Stone = new()
    {
        Good = Good.Stone,
        Ground = Ground.Stone,
        Habitats =
        [
            new(10_000, 30_000, 15, 35, 80_000, int.MaxValue),
            new(6_000, 35_000, 8, 45, 60_000, int.MaxValue),
            new(3_000, 60_000, 3, 60, 40_000, int.MaxValue),
            new(1_000, 100_000, 0, 1_000, 30_000, int.MaxValue),
        ],
        Zones = [new(750, 120, 75, 25), new(2_000, 250, 95, 30), new(2_400, 330, 100, 30), new(2_400, 420, 100, 30)],
        FarZones =
        [
            new(3_200, 550, 100, 40), new(3_600, 700, 100, 40), new(4_000, 850, 100, 40),
            new(4_000, 1_050, 100, 40), new(4_400, 1_250, 100, 40), new(4_800, 1_450, 100, 40),
        ],
        Yield = 400,
        Ledge = 3_000,
        CornersForRock = 150,
    };

    /// <summary>Rivers leave it on flat wet ground, and no steps or rocks are in it.</summary>
    public static readonly MaterialKind Clay = new()
    {
        Good = Good.Clay,
        Ground = Ground.Clay,
        Habitats =
        [
            new(1_500, 14_000, 0, 6, 8_000, 40_000),
            new(1_000, 25_000, 0, 10, 6_000, 60_000),
            new(800, 45_000, 0, 16, 4_000, 120_000),
            new(500, 100_000, 0, 30, 4_000, int.MaxValue),
        ],
        // Smaller than the stone, because the fields also want the flat ground at the river, and a city needs less clay.
        Zones = [new(320, 110, 75, 35), new(500, 250, 100, 35), new(600, 400, 100, 35)],
        FarZones =
        [
            new(800, 600, 100, 40), new(800, 800, 100, 40), new(1_000, 1_000, 100, 40),
            new(1_000, 1_100, 100, 40), new(1_200, 1_300, 100, 40), new(1_200, 1_500, 100, 40),
        ],
        LeavesTheFields = true,
        Yield = 500,
    };

    /// <summary>The red hills. They lie far from the start, so they are the first reason for a road, a cart and a second place to live.</summary>
    public static readonly MaterialKind Ore = new()
    {
        Good = Good.Ore,
        Ground = Ground.Ore,
        Habitats =
        [
            new(12_000, 100_000, 12, 40, 40_000, int.MaxValue),
            new(6_000, 100_000, 6, 50, 30_000, int.MaxValue),
            new(1_000, 100_000, 0, 1_000, 20_000, int.MaxValue),
        ],
        Zones = [new(900, 300, 90, 35), new(900, 420, 100, 35)],
        FarZones =
        [
            new(1_200, 600, 100, 40), new(1_200, 750, 100, 40), new(1_400, 900, 100, 40),
            new(1_400, 1_100, 100, 40), new(1_600, 1_300, 100, 40), new(1_600, 1_500, 100, 40),
        ],
        IsFar = true,
        Yield = 400,
    };

    /// <summary>A new row goes at the end, because the maps of the real places use the number of the row.</summary>
    public static readonly IReadOnlyList<MaterialKind> All = [Stone, Clay, Ore];

    public static MaterialKind Of(Good good) => All.First(kind => kind.Good == good);
}
