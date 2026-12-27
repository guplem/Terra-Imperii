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
/// <param name="Neighbors">Where the other cities would start. Their number is the room of the land.</param>
/// <param name="Facts">What a player wants to know about the land around the first huts.</param>
public sealed record LandPreview(LandDrawing Drawing, Spot Mine, IReadOnlyList<Spot> Neighbors, IReadOnlyList<LandFact> Facts)
{
    /// <summary>
    /// Makes the real land, so the map never promises something else. It takes about a second. The places of
    /// the neighbors do not depend on their people or their number, so one preview is enough for each choice.
    /// </summary>
    /// <param name="choices">Only the land of them counts.</param>
    public static LandPreview Of(GameChoices choices)
    {
        var world = NewGame.Create(choices with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, GameChoices.MostNeighbors)] }, []);
        var land = world.All<Land>()[0].Component;
        return new(new(world), StartOf(land), [.. world.All<City>().Select(item => At(land, item.Component.Middle))], LandFact.Of(world));
    }

    /// <summary>The first huts of the player on the sheet.</summary>
    public static Spot StartOf(Land land) => At(land, land.Start);

    private static Spot At(Land land, Position place) => new(OnSheet((double)place.X / (land.Columns * Land.CellSize)), OnSheet((double)place.Z / (land.Rows * Land.CellSize)));

    private static double OnSheet(double share) => LandDrawing.Rim + (share * (1 - (2 * LandDrawing.Rim)));
}
