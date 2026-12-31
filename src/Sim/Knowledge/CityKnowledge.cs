using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>
/// This city got the pieces that a new version asks for. It stands beside <see cref="CityKnowledge"/>. A city from an older game
/// has no such thing, and it knows how to build what already stands.
/// </summary>
public sealed record BuildingsKnown(Piece Newest);

/// <summary>What one imperium knows and practices. It belongs to the whole imperium, and not to its people or to one town. Each imperium has one city
/// today, so its number says whose knowledge it is. It is a component of its own entity, and the first tick gives it to each city.</summary>
/// <param name="City">The number of the city.</param>
/// <param name="Pieces">The pieces that the city knows. What brings the others is in <see cref="Statistics"/>, and in the next two.</param>
/// <param name="School">What the lessons counted for. It is never a part of the statistics, because it did not happen.</param>
/// <param name="Begun">What an old game had of each piece.</param>
/// <param name="Study">What the player wants the school to practice, or null when the school chooses.</param>
public sealed record CityKnowledge(int City, Learnings Pieces, Counts School, Begun Begun, Statistic? Study = null)
{
    /// <summary>The story of a piece that the city knows, or null.</summary>
    public Learning? Find(Piece piece)
    {
        // Many ask this, and a walk with `foreach` would take memory each time.
        var items = Pieces.Items;
        for (var i = 0; i < items.Count; i++)
        {
            if (items[i].Piece == piece)
            {
                return items[i];
            }
        }
        return null;
    }

    public bool Knows(Piece piece) => Find(piece) is not null;

    internal CityKnowledge With(Learning learning) =>
        this with { Pieces = new([.. Pieces.Items.Where(item => item.Piece != learning.Piece).Append(learning).OrderBy(item => item.Piece)]) };
}

/// <summary>A piece that a city knows, and how it came.</summary>
/// <param name="Piece">The piece.</param>
/// <param name="By">The way that finished it.</param>
/// <param name="At">The tick when the city knew it, or -1 when nobody can say it.</param>
/// <param name="Finder">Who brought it, or null.</param>
public sealed record Learning(Piece Piece, Way By, long At, Finder? Finder);

/// <summary>
/// The person who brought a piece. It keeps what the name needs, because the city tells the story longer than the person
/// lives.
/// </summary>
/// <param name="Person">The number of the person.</param>
/// <param name="Sex">The sex.</param>
/// <param name="Father">The number of the father, or 0.</param>
public sealed record Finder(int Person, Sex Sex, int Father);

/// <summary>A list with a text of its own, so that the state hash sees it.</summary>
public sealed class Learnings(IEnumerable<Learning> items)
{
    // An array, because a save can keep it.
    private readonly Learning[] _items = [.. items];

    public static Learnings None { get; } = new([]);

    public IReadOnlyList<Learning> Items => _items;

    public override string ToString() => string.Join(' ', Items);
}

/// <summary>What an old game had of one piece.</summary>
/// <param name="Piece">The piece.</param>
/// <param name="Share">From 0 to <see cref="Begun.Whole"/>.</param>
public sealed record BegunPiece(Piece Piece, int Share);

/// <summary>What an old game had of each piece. A new game has nothing here.</summary>
public sealed class Begun(IEnumerable<BegunPiece> items)
{
    /// <summary>A share of this size is the whole piece.</summary>
    public const int Whole = 1_000;

    private readonly BegunPiece[] _items = [.. items];

    public static Begun None { get; } = new([]);

    public int Of(Piece piece)
    {
        foreach (var item in _items)
        {
            if (item.Piece == piece)
            {
                return item.Share;
            }
        }
        return 0;
    }

    public override string ToString() => string.Join(' ', _items.Select(item => $"{item}"));
}

/// <summary>Some pieces for one message. It has a text of its own for the state hash.</summary>
public sealed class PieceList(IEnumerable<Piece> items) : IEquatable<PieceList>
{
    private readonly Piece[] _items = [.. items];

    public static PieceList None { get; } = new([]);

    public IReadOnlyList<Piece> Items => _items;

    public bool Equals(PieceList? other) => other is not null && _items.AsSpan().SequenceEqual(other._items);

    public override bool Equals(object? obj) => Equals(obj as PieceList);

    public override int GetHashCode() => _items.Aggregate(17, (all, piece) => (all * 31) + (int)piece);

    public override string ToString() => string.Join(' ', _items);
}
