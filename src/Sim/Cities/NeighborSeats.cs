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
    /// In cells of the straight line from the player. Chance takes a farther place only when fewer than two others are free. In
    /// the fog, a neighbor up to here sends 3 to 9 messengers in 3 years, and one far behind it often none: see
    /// `bun run rivals places`.
    /// </summary>
    private const int Far = 230;

    // With only one, each player who counts the places knows the secret.
    private const int FewestToChoose = 2;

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
            var free = Enumerable.Range(1, places.Count).Where(place => !seats.Contains(place));
            seats[at] = neighbors[at].Luck is not 0 and var luck
                ? free.OrderBy(place => Away(home, places[place - 1])).Where((place, order) => order < FewestToChoose || Away(home, places[place - 1]) <= Far).MinBy(place => Wish(luck, place))
                : free.First();
        }
        return seats;
    }

    /// <summary>What chance takes for one neighbor. It is never 0. The luck of a secret says nothing about the luck of a known place.</summary>
    /// <param name="luck">The luck of the game.</param>
    /// <param name="card">Which neighbor it is, also after another one went away.</param>
    /// <param name="isSecret">The page does not show the place.</param>
    public static ulong LuckOf(ulong luck, int card, bool isSecret) => new FixedNoise(luck).Hash(1, card, isSecret ? 1 : 0) | 1;

    // Each neighbor has its own list of wishes, so it seldom moves when another one comes or goes on another place.
    private static ulong Wish(ulong luck, int number) => new FixedNoise(luck).Hash(0, number, 0);

    private static int Away(Position a, Position b)
    {
        var (x, z) = ((long)(a.X - b.X) / Land.CellSize, (long)(a.Z - b.Z) / Land.CellSize);
        return (int)WholeMath.Root((x * x) + (z * z));
    }
}
