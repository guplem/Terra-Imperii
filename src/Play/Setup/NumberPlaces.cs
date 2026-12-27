using Terra.Play.Maps.Drawing;

namespace Terra.Play.Setup;

/// <summary>
/// Finds a place for the number of each home of a neighbor. A number stands on the true place, or as near as it can without
/// covering the player, a sign, another number or the true place of another one. Each one has its room for a flag, whoever lives there.
/// </summary>
internal static class NumberPlaces
{
    private const int Turns = 24;
    private const double Step = 2;

    // A longer line would be harder to read than a number that touches the edge of a sign.
    private const int Steps = 22;

    // What a place costs, beside its way. A covered thing costs more than any way.
    private const double Covered = 1_000;

    // The next true place must be its own.
    private const double Astray = 1_000;

    private const double OnSign = 300;
    private const double OnSea = 20;
    private const double Beside = 6;

    // The half of the room of a true place.
    private const double Dot = MarkPlaces.Dot + 1;

    /// <summary>The middle of each number, in the order of the spots.</summary>
    /// <param name="spots">The true places.</param>
    /// <param name="others">What no number may cover.</param>
    /// <param name="side">The side of the map.</param>
    /// <param name="room">Where the signs are.</param>
    public static IReadOnlyList<(double X, double Y, bool HasFlagBeside)> Of(IReadOnlyList<(double X, double Y)> spots, IReadOnlyList<Box> others, double side, MapRoom room)
    {
        var places = new (double X, double Y, bool HasFlagBeside)[spots.Count];
        List<Box> taken = [.. others];
        for (var at = 0; at < places.Length; at++)
        {
            places[at] = Best(at);
            taken.Add(PlaceNumber.BoxAt(places[at].X, places[at].Y, places[at].HasFlagBeside));
        }
        return places;

        (double X, double Y, bool HasFlagBeside) Best(int at)
        {
            // A number on the true place of another one would say something false.
            var spot = spots[at];
            (double X, double Y)[] rest = [.. spots.Where((_, other) => other != at)];
            Box[] full = [.. taken, .. rest.Select(other => new Box(other.X - Dot, other.Y - Dot, other.X + Dot, other.Y + Dot))];
            double Cost((double X, double Y, bool HasFlagBeside) place, double away)
            {
                var box = PlaceNumber.BoxAt(place.X, place.Y, place.HasFlagBeside);
                return (full.Count(box.Meets) * Covered) + (rest.Any(other => Away(place.X, place.Y, other) < away) ? Astray : 0) + (box.IsInside(LandDrawing.Rim * side, (1 - LandDrawing.Rim) * side) ? 0 : Covered)
                    + (room.OnMaterial(box, side) is var hidden and > 0 ? OnSign * (1 + hidden) : 0) + (OnSea * room.In(box.Left / side, box.Top / side, box.Right / side, box.Bottom / side).Sea)
                    + (place.HasFlagBeside ? Beside : 0) + away;
            }

            // Each ring costs at least its way, so the search ends when no ring can be better.
            var (best, least) = (default((double X, double Y, bool HasFlagBeside)), double.MaxValue);
            foreach (var (place, away) in Around(spot).TakeWhile(each => each.Away < least))
            {
                var cost = Cost(place, away);
                (best, least) = cost < least ? (place, cost) : (best, least);
            }
            return best;
        }
    }

    private static double Away(double x, double y, (double X, double Y) spot) => Math.Sqrt(Math.Pow(x - spot.X, 2) + Math.Pow(y - spot.Y, 2));

    // The true place itself, and then rings around it.
    private static IEnumerable<((double X, double Y, bool HasFlagBeside) Place, double Away)> Around((double X, double Y) spot) => Enumerable.Range(0, Steps * Turns)
        .Select(i => (Away: ((i / Turns) + 1) * Step, Turn: Math.SinCos(i % Turns * Math.Tau / Turns)))
        .Select(way => (X: spot.X + (way.Turn.Cos * way.Away), Y: spot.Y + (way.Turn.Sin * way.Away), way.Away)).Prepend((spot.X, spot.Y, 0))
        .SelectMany(place => ((bool[])[false, true]).Select(isBeside => ((place.X, place.Y, isBeside), place.Away)));
}
