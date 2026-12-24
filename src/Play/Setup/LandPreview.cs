using Terra.Play.Maps.Drawing;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>A place on the map of a land, from 0 to 1 from the west and from the north of the sheet.</summary>
public readonly record struct Spot(double East, double South);

/// <summary>The land of a game before it begins: its drawing, and where each city starts.</summary>
/// <param name="Drawing">It draws the land in each style, and says what a mark may cover.</param>
/// <param name="Mine">The first huts of the player.</param>
/// <param name="Neighbor">Where another city would start, or null for a land with no room for it.</param>
/// <param name="Facts">What a player wants to know about the land around the first huts.</param>
public sealed record LandPreview(LandDrawing Drawing, Spot Mine, Spot? Neighbor, IReadOnlyList<LandFact> Facts)
{
    /// <summary>
    /// Makes the real land, so the map never promises something else. It takes about a second. The place of the
    /// neighbor does not depend on its people, so one preview is enough for each of them.
    /// </summary>
    /// <param name="choices">Only the land of them counts.</param>
    public static LandPreview Of(GameChoices choices)
    {
        var world = NewGame.Create(choices with { Neighbor = Civilization.Rome }, []);
        var land = world.All<Land>()[0].Component;
        Spot At(Position place) => new(OnSheet((double)place.X / (land.Columns * Land.CellSize)), OnSheet((double)place.Z / (land.Rows * Land.CellSize)));
        return new(new(world), At(land.Start), world.All<City>() is [var (_, city), ..] ? At(city.Middle) : null, LandFact.Of(world));
    }

    private static double OnSheet(double share) => LandDrawing.Rim + (share * (1 - (2 * LandDrawing.Rim)));
}
