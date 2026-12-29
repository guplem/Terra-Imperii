using Terra.Sim.Citizens;

namespace Terra.Sim.Knowledge;

/// <summary>
/// How one people learns a piece. All ways fill the same bar, so lessons, work and trade help each other. A piece with
/// no row in the book of a people comes to it only from others.
/// </summary>
/// <param name="piece">The piece. <see cref="PieceKinds"/> says what it gives.</param>
/// <param name="lessons">The price in a school. The recipe of the school says what one lesson uses.</param>
/// <param name="needs">The pieces that the city must know first.</param>
public sealed class BookRow(Piece piece, int lessons, params Piece[] needs)
{
    private const int LoadsOfDay = 4;

    public Piece Piece => piece;

    public PieceKind Kind => PieceKinds.Of(piece);

    public int Lessons => lessons;

    public IReadOnlyList<Piece> Needs => needs;

    /// <summary>The work that teaches it, or None.</summary>
    public Skill Skill { get; init; }

    /// <summary>The ticks of this work that the whole city needs. All its workers count together.</summary>
    public int Practice { get; init; }

    /// <summary>The days of trade with a city that knows it, or 0 when nobody speaks about it.</summary>
    public int TradeDays { get; init; }

    /// <summary>The same in loads, because the carriers of a deal come many together. Each load brings its news.</summary>
    public int TradeLoads => TradeDays * LoadsOfDay;
}
