using Terra.Sim.Citizens;
using Terra.Sim.Core;

namespace Terra.Sim.Knowledge;

/// <summary>
/// This city got the pieces that a new version asks for. It stands beside <see cref="CityKnowledge"/>. A city from an older game
/// has no such thing, and it knows how to build what already stands.
/// </summary>
public sealed record BuildingsKnown(Piece Newest);

/// <summary>What one city knows and learns. It is a component of its own entity. The first tick gives it to each city.</summary>
/// <param name="City">The number of the city.</param>
/// <param name="Pieces">The pieces that the city knows or began to learn.</param>
/// <param name="Study">What the player wants in the school, or None.</param>
public sealed record CityKnowledge(int City, Learnings Pieces, Piece Study = Piece.None)
{
    /// <summary>The state of a piece, or null when nobody ever heard of it.</summary>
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

    public bool Knows(Piece piece) => Find(piece) is { IsKnown: true };

    internal CityKnowledge With(Learning learning) =>
        this with { Pieces = new([.. Pieces.Items.Where(item => item.Piece != learning.Piece).Append(learning).OrderBy(item => item.Piece)]) };
}

/// <summary>How far a city is with one piece.</summary>
/// <param name="Piece">The piece.</param>
/// <param name="Progress">From 0 to <see cref="Full"/>. Each way adds to it.</param>
/// <param name="By">The way that finished it.</param>
/// <param name="At">The tick when the city knew it.</param>
/// <param name="Finder">Who brought it, or null.</param>
/// <param name="Holders">The people who know it.</param>
/// <param name="LostAt">The tick when the last of them was gone, or -1.</param>
public sealed record Learning(Piece Piece, int Progress, Way By, long At, Finder? Finder, Holders Holders, long LostAt = -1)
{
    /// <summary>A small step, such as one tick of work, still counts.</summary>
    public const int Full = 1_000_000;

    public bool IsKnown => Progress >= Full;

    /// <summary>How many lessons or trades are still missing, when the whole piece takes this many.</summary>
    public static int StepsLeft(int progress, int steps) => (Full - progress + Discovery.Share(steps) - 1) / Discovery.Share(steps);
}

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

/// <summary>The numbers of people, with a text of its own for the state hash.</summary>
public sealed class Holders(IEnumerable<int> people)
{
    private readonly int[] _people = [.. people];

    public static Holders None { get; } = new([]);

    public IReadOnlyList<int> People => _people;

    public override string ToString() => string.Join(',', People);
}
