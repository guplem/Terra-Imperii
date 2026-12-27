using Terra.Play.Maps.Drawing;

namespace Terra.Play.Setup;

/// <summary>
/// Finds a place for the number of each home of a neighbor. A number stands on the true place, or as near as it can without
/// covering a sign, the player or another number. Each one has its room for a flag, whoever lives there.
/// </summary>
internal static class NumberPlaces
{
    private const int Turns = 24;
    private const double Step = 2;
    private const int Steps = 30;

    // What a place costs, beside its way. A covered thing costs more than any way.
    private const double Covered = 1_000;
    private const double OnSign = 300;
    private const double OnSea = 20;
    private const double Beside = 6;

    /// <summary>The middle of each number, in the order of the spots.</summary>
    /// <param name="spots">The true places.</param>
    /// <param name="others">What no number may cover.</param>
    /// <param name="side">The side of the map.</param>
    /// <param name="room">Where the signs are.</param>
    public static IReadOnlyList<(double X, double Y, bool HasFlagBeside)> Of(IReadOnlyList<(double X, double Y)> spots, IReadOnlyList<Box> others, double side, MapRoom room)
    {
        List<(double X, double Y, bool HasFlagBeside)> places = [];
        List<Box> taken = [.. others];
        foreach (var spot in spots)
        {
            double Cost((double X, double Y, bool HasFlagBeside) place)
            {
                var box = PlaceNumber.BoxAt(place.X, place.Y, place.HasFlagBeside);
                return (taken.Count(box.Meets) * Covered) + (box.IsInside(LandDrawing.Rim * side, (1 - LandDrawing.Rim) * side) ? 0 : Covered)
                    + (room.Signs(box, side) is var hidden and > 0 ? OnSign * (1 + hidden) : 0) + (OnSea * room.In(box.Left / side, box.Top / side, box.Right / side, box.Bottom / side).Sea)
                    + (place.HasFlagBeside ? Beside : 0) + Math.Sqrt(Math.Pow(place.X - spot.X, 2) + Math.Pow(place.Y - spot.Y, 2));
            }
            var best = Around(spot).MinBy(Cost);
            places.Add(best);
            taken.Add(PlaceNumber.BoxAt(best.X, best.Y, best.HasFlagBeside));
        }
        return places;
    }

    private static IEnumerable<(double X, double Y, bool HasFlagBeside)> Around((double X, double Y) spot) => Enumerable.Range(0, Steps * Turns)
        .Select(i => (Away: ((i / Turns) + 1) * Step, Turn: Math.SinCos(i % Turns * Math.Tau / Turns)))
        .Select(way => (spot.X + (way.Turn.Cos * way.Away), spot.Y + (way.Turn.Sin * way.Away))).Prepend(spot)
        .SelectMany(place => ((double, double, bool)[])[(place.Item1, place.Item2, false), (place.Item1, place.Item2, true)]);
}
