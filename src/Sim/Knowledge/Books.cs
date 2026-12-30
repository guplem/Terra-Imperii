using System.Collections.Concurrent;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;

namespace Terra.Sim.Knowledge;

/// <summary>What the books of all peoples say together.</summary>
public static class Books
{
    // Each city asks who can build what many times, so each answer is made once.
    private static readonly ConcurrentDictionary<(Civilization People, BuildingType Type, Civilization Builders), PieceKind[]> Known = [];

    /// <summary>
    /// How this people learns a piece. A piece from outside its book has the row of the first people that has one, and
    /// then only the trade and the needs count.
    /// </summary>
    public static BookRow Row(Civilization people, Piece piece) => PeopleKinds.Of(people).Row(piece)
        ?? PeopleKinds.Known.Select(other => other.Row(piece)).First(row => row is not null)!;

    /// <summary>
    /// What a piece opens for the people of a city. A piece of the own book opens the own building, whoever
    /// invented the piece. One that came from others opens the building of its inventors. What an earlier piece opened is not here.
    /// </summary>
    public static IReadOnlyList<Design> Opens(Civilization people, PieceKind kind) => [.. kind.Opens.Select(design => Own(people, kind, design)).OfType<Design>()
        .Where(design => !Row(people, kind.Piece).Needs.Any(need => PieceKinds.Of(need) is var first && first.Opens.Any(other => other.Type == design.Type) && Opens(people, first).Contains(design)))];

    // With no inventors, only the own way exists, and it waits only for a piece of the own book.
    private static Design? Own(Civilization people, PieceKind kind, Design design) =>
        design.People != people && PeopleKinds.Of(people).Row(kind.Piece) is null ? (design.People is null ? null : design)
        : PeopleKinds.Of(people).Builds(design.Type) ? new(design.Type) : null;

    /// <summary>The pieces that open a building for the people of a city. One of them is enough.</summary>
    /// <param name="people">The people of the city.</param>
    /// <param name="type">The type.</param>
    /// <param name="builders">Whose way to build it.</param>
    public static IReadOnlyList<PieceKind> Openers(Civilization people, BuildingType type, Civilization builders) =>
        Known.GetOrAdd((people, type, builders), static asked => Find(asked.People, asked.Type, asked.Builders));

    private static PieceKind[] Find(Civilization people, BuildingType type, Civilization builders)
    {
        // The own way is open from the start when the own book has no piece for it. So nothing is closed for ever.
        var wanted = new Design(type, builders == people ? null : builders);
        return [.. PieceKinds.All.Where(kind => Opens(people, kind).Contains(wanted)
            && (builders != people || PeopleKinds.Of(people).Row(kind.Piece) is not null))];
    }

    /// <summary>These pieces and all that this people must learn before them, in the order of the list.</summary>
    internal static IReadOnlyList<Piece> WithNeeds(Civilization people, IEnumerable<Piece> pieces)
    {
        SortedSet<Piece> all = [];
        var open = new Stack<Piece>(pieces);
        while (open.TryPop(out var piece))
        {
            if (all.Add(piece))
            {
                foreach (var need in Row(people, piece).Needs)
                {
                    open.Push(need);
                }
            }
        }
        return [.. all];
    }

    /// <summary>The piece gives something to this people, or it is a step to a piece that does.</summary>
    public static bool Helps(Civilization people, Piece piece)
    {
        var kind = PieceKinds.Of(piece);
        return Opens(people, kind).Count > 0 || Gains.IsFor(Gains.Of(piece, people), people) || PieceKinds.All.Any(next => Row(people, next.Piece) is var row && row.Needs.Contains(piece)
            && (row.TradeDays > 0 || PeopleKinds.Of(people).Row(next.Piece) is not null) && Helps(people, next.Piece));
    }
}
