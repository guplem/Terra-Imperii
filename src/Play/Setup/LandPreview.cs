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
/// <param name="Neighbors">The places for the other cities, in the order of their numbers. Never show one with no choice of the player.</param>
/// <param name="Facts">What a player wants to know about the land around the first huts.</param>
public sealed record LandPreview(LandDrawing Drawing, Spot Mine, IReadOnlyList<Spot> Neighbors, IReadOnlyList<LandFact> Facts)
{
    private Position _home = null!;
    private Position[] _places = [];

    /// <summary>The number of the place of each neighbor, as the game will have it. A land with too few places leaves out the last ones.</summary>
    public IReadOnlyList<int> SeatsOf(NeighborList neighbors) => NeighborSeats.Of(neighbors, _home, _places);

    /// <summary>The same, but only what the page may show: nothing for a secret neighbor and for one with no room.</summary>
    public IReadOnlyList<int?> SeenOf(NeighborList neighbors) => [.. SeatsOf(neighbors).Zip(neighbors, (seat, neighbor) => neighbor.IsSecret ? (int?)null : seat)];

    /// <summary>How long a person walks from the first huts of the player to a place, in minutes at normal speed.</summary>
    public int MinutesTo(int number) => _places[number - 1] is var place
        ? Math.Max(1, new LandSize((int)(Math.Sqrt(Math.Pow(place.X - _home.X, 2) + Math.Pow(place.Z - _home.Z, 2)) / 1_000)).MinutesToCross) : 0;

    /// <summary>The number of the place with this middle, or 0.</summary>
    public int NumberOf(Position middle) => Array.IndexOf(_places, middle) + 1;

    /// <summary>
    /// Makes the real land, so the map never promises something else. It takes about a second. The places of
    /// the neighbors do not depend on their people or their number, so one preview is enough for each choice.
    /// </summary>
    /// <param name="choices">Only the land of them counts.</param>
    public static LandPreview Of(GameChoices choices)
    {
        var world = NewGame.Create(choices with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, GameChoices.MostNeighbors)] }, []);
        var land = world.All<Land>()[0].Component;
        Position[] places = [.. world.All<City>().Select(item => item.Component.Middle)];
        return new(new(world), StartOf(land), [.. places.Select(place => At(land, place))], LandFact.Of(world)) { _home = land.Start, _places = places };
    }

    /// <summary>The first huts of the player on the sheet.</summary>
    public static Spot StartOf(Land land) => At(land, land.Start);

    private static Spot At(Land land, Position place) => new(OnSheet((double)place.X / (land.Columns * Land.CellSize)), OnSheet((double)place.Z / (land.Rows * Land.CellSize)));

    private static double OnSheet(double share) => LandDrawing.Rim + (share * (1 - (2 * LandDrawing.Rim)));
}
