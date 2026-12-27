using Terra.Sim.Core;
using Terra.Sim.Terrain;
using Terra.Sim.Terrain.Generation;

namespace Terra.Sim.Cities;

/// <summary>
/// Which neighbor lives on which place of the land. The page of a new game asks it too, so its map never promises something
/// else.
/// </summary>
public static class NeighborSeats
{
    /// <summary>
    /// In cells of the straight line from the player. Chance takes a farther place only when no other is free, because a
    /// neighbor that nobody finds and nobody trades with is no neighbor.
    /// </summary>
    private const int Far = 240;

    /// <summary>
    /// The place of each neighbor, from 1. A land with too few places leaves out the last neighbors. First come the chosen
    /// places, then the ones that the page shows, and then the secret ones. So nothing that a player sees tells a secret.
    /// </summary>
    /// <param name="neighbors">What somebody chose for each one.</param>
    /// <param name="home">The first huts of the player.</param>
    /// <param name="places">All places of the land, in their order.</param>
    public static IReadOnlyList<int> Of(NeighborList neighbors, Position home, IReadOnlyList<Position> places)
    {
        var seats = new int[Math.Min(neighbors.Count, places.Count)];
        foreach (var (at, neighbor) in neighbors.Take(seats.Length).Index())
        {
            if (neighbor.Place > 0 && neighbor.Place <= places.Count && !seats.Contains(neighbor.Place))
            {
                seats[at] = neighbor.Place;
            }
        }
        foreach (var at in Enumerable.Range(0, seats.Length).Where(at => seats[at] == 0).OrderBy(at => neighbors[at].IsSecret))
        {
            seats[at] = Enumerable.Range(1, places.Count).Where(place => !seats.Contains(place)).MinBy(place => Wish(neighbors[at].Luck, home, places[place - 1], place));
        }
        return seats;
    }

    // Each neighbor has its own list of wishes, so it stays where it is when another one comes or goes on another place.
    private static (int Away, ulong Luck) Wish(ulong luck, Position home, Position place, int number) =>
        luck == 0 ? (0, (ulong)number) : (Math.Max(0, Away(home, place) - Far), new FixedNoise(luck).Hash(0, number, 0));

    private static int Away(Position a, Position b)
    {
        var (x, z) = ((long)(a.X - b.X) / Land.CellSize, (long)(a.Z - b.Z) / Land.CellSize);
        return (int)WholeMath.Root((x * x) + (z * z));
    }
}
