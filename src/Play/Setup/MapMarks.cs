using Terra.Play.Maps.Drawing;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>A city on the map of a new game.</summary>
/// <param name="Neighbor">Which neighbor it is, or null for the city of the player.</param>
/// <param name="Spot">Where it really begins.</param>
/// <param name="At">The room of its mark and its name.</param>
/// <param name="Name">The word below the mark. With several neighbors, the flags say who they are.</param>
public sealed record MapCity(int? Neighbor, Spot Spot, MarkPlace At, string Name);

/// <summary>The number of a place where a neighbor can live.</summary>
/// <param name="Place">The number, from 1.</param>
/// <param name="Neighbor">The neighbor that the map shows there, or null. A secret neighbor is never here.</param>
/// <param name="X">The middle of its round sign.</param>
/// <param name="Y">The middle of its round sign.</param>
public readonly record struct PlaceNumber(int Place, int? Neighbor, double X, double Y)
{
    /// <summary>The half of the width of the sign.</summary>
    public const double Radius = 12;

    /// <summary>The room of the sign.</summary>
    public Box Box => new(X - Radius, Y - Radius, X + Radius, Y + Radius);
}

/// <summary>
/// All that the map of a new game shows of its cities. A secret neighbor is not here, and nothing here depends on it: each
/// place has its room for a mark, whoever lives there.
/// </summary>
public sealed record MapMarks(IReadOnlyList<MapCity> Cities, IReadOnlyList<PlaceNumber> Numbers)
{
    /// <param name="land">The land of these choices.</param>
    /// <param name="choices">What the player chose.</param>
    /// <param name="side">The side of the map.</param>
    /// <param name="widthOf">The width of a name.</param>
    /// <param name="you">The name of the city of the player.</param>
    /// <param name="neighbor">The name of the only neighbor.</param>
    public static MapMarks Of(LandPreview land, GameChoices choices, double side, Func<string, double> widthOf, string you, string neighbor)
    {
        var seats = land.SeatsOf(choices.Neighbors);
        var hasNumbers = seats.Zip(choices.Neighbors).Any(item => item.Second.Place == item.First);
        var name = choices.Neighbors.Count == 1 ? neighbor : "";
        var width = Math.Max(name.Length == 0 ? 0 : widthOf(name), 2 * PlaceNumber.Radius);

        // The mark of the player also leaves room for the neighbors that are not there, so it never moves when one comes.
        var rooms = MarkPlaces.Of(
            [(land.Mine.East * side, land.Mine.South * side, widthOf(you)), .. land.Neighbors.Select(spot => (spot.East * side, spot.South * side, width))],
            side,
            land.Drawing.Room.For(KnownPaper.Of(choices.Vision, land.Mine)),
            PlaceNumber.Radius);
        List<MapCity> cities = [new(null, land.Mine, rooms[0], you)];
        List<PlaceNumber> numbers = [];
        foreach (var (at, spot) in land.Neighbors.Index())
        {
            var who = seats.ToList().IndexOf(at + 1);
            int? seen = who >= 0 && !choices.Neighbors[who].IsSecret ? who : null;
            var room = rooms[at + 1];
            if (seen is not null)
            {
                cities.Add(new(seen, spot, room, hasNumbers ? "" : name));
            }

            // The mark stands on the true place, and then the number takes the room of the name.
            var isBelow = seen is not null && !room.IsBeside;
            numbers.Add(new(at + 1, seen, isBelow ? (room.Name.Left + room.Name.Right) / 2 : spot.East * side, isBelow ? (room.Name.Top + room.Name.Bottom) / 2 : spot.South * side));
        }
        return new([.. cities.OrderBy(city => city.Neighbor ?? -1)], hasNumbers ? numbers : []);
    }
}
