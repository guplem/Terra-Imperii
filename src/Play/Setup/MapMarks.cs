using Terra.Play.Maps.Drawing;
using Terra.Sim.Terrain;

namespace Terra.Play.Setup;

/// <summary>The number of a place where a neighbor can live.</summary>
/// <param name="Place">The number, from 1.</param>
/// <param name="Neighbor">The neighbor that the map shows there, or null. A secret neighbor is never here.</param>
/// <param name="Spot">Where the city really begins.</param>
/// <param name="X">The middle of its round sign.</param>
/// <param name="Y">The middle of its round sign.</param>
/// <param name="HasFlagBeside">Its flag stands at the right of the number, because there is no room above it.</param>
public readonly record struct PlaceNumber(int Place, int? Neighbor, Spot Spot, double X, double Y, bool HasFlagBeside)
{
    /// <summary>The half of the width of the number.</summary>
    public const double Radius = 12;

    /// <summary>The ring in the color of the neighbor, around the number.</summary>
    public const double Ring = 3;

    /// <summary>The size of the flag.</summary>
    public const double FlagWide = 18;

    /// <summary>The size of the flag.</summary>
    public const double FlagHigh = 11;

    // Between the ring and the flag.
    private const double Gap = 2;

    /// <summary>The upper left corner of the cloth, from the middle of the number.</summary>
    public (double X, double Y) Flag => HasFlagBeside ? (Radius + Ring, -Radius) : (-7, -Radius - Ring - Gap - FlagHigh);

    /// <summary>The room of the number, its ring and its flag.</summary>
    public Box Box => BoxAt(X, Y, HasFlagBeside);

    internal static Box BoxAt(double x, double y, bool hasFlagBeside)
    {
        const double around = Radius + Ring;
        return new(x - around, y - around - (hasFlagBeside ? 0 : Gap + FlagHigh), x + around + (hasFlagBeside ? FlagWide : 0), y + around);
    }
}

/// <summary>
/// All that the map of a new game shows of its cities. A secret neighbor is not here, and nothing here depends on it. With
/// only secret ones, nothing depends on their places. Each place has the same room, whoever lives there.
/// </summary>
/// <param name="Home">Where the city of the player really begins.</param>
/// <param name="Mine">The room of its mark and its name.</param>
/// <param name="Numbers">The places for the neighbors. There are none until the map shows a neighbor.</param>
public sealed record MapMarks(Spot Home, MarkPlace Mine, IReadOnlyList<PlaceNumber> Numbers)
{
    /// <param name="land">The land of these choices.</param>
    /// <param name="choices">What the player chose.</param>
    /// <param name="side">The side of the map.</param>
    /// <param name="width">The width of the name of the city of the player.</param>
    public static MapMarks Of(LandPreview land, GameChoices choices, double side, double width)
    {
        (double X, double Y) On(Spot spot) => (spot.East * side, spot.South * side);
        var room = land.Drawing.Room.For(KnownPaper.Of(choices.Vision, land.Mine));
        var home = On(land.Mine);
        var seen = land.SeenOf(choices.Neighbors).ToList();

        // A mark that makes room for the places would tell where they are.
        (double X, double Y)[] spots = seen.TrueForAll(seat => seat is null) ? [] : [.. land.Neighbors.Select(On)];
        var mine = MarkPlaces.Of((home.X, home.Y, width), [.. spots.Select(spot => PlaceNumber.BoxAt(spot.X, spot.Y, false))], side, room);
        const double dot = MarkPlaces.Dot + 1;

        // An empty paper hides the ship and the rose, so there nothing may make room for them.
        IEnumerable<Box> signs = choices.Vision.IsMapKnown ? land.Drawing.Signs : [];
        Box[] whole = [.. signs.Concat(land.Drawing.RegionPlace is { } region ? [region] : []).Select(box => new Box(box.Left * side, box.Top * side, box.Right * side, box.Bottom * side))];
        var places = NumberPlaces.Of(spots, [mine.Mark, mine.Name, new(home.X - dot, home.Y - dot, home.X + dot, home.Y + dot), .. whole], side, room);
        return new(land.Mine, mine, [.. places.Select((place, at) => new PlaceNumber(at + 1, seen.IndexOf(at + 1) is var who and >= 0 ? who : null, land.Neighbors[at], place.X, place.Y, place.HasFlagBeside))]);
    }
}
