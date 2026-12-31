using Terra.Sim.History;

namespace Terra.Sim.Knowledge;

/// <summary>
/// How one people learns a piece: one number that the player can see. The work of the people brings it, and so do the lessons of the
/// school. A piece with no row in the book of a people comes to it only from others, by a deal.
/// </summary>
/// <param name="piece">The piece. <see cref="PieceKinds"/> says what it gives.</param>
/// <param name="statistic">What must happen. With <see cref="History.Statistic.LessonsGiven"/> it needs a school.</param>
/// <param name="number">How many times. All that happened since the first day counts.</param>
/// <param name="needs">The pieces that the city must know first.</param>
public sealed class BookRow(Piece piece, Statistic statistic, int number, params Piece[] needs)
{
    public Piece Piece => piece;

    public PieceKind Kind => PieceKinds.Of(piece);

    public Statistic Statistic => statistic;

    public int Number => number;

    public IReadOnlyList<Piece> Needs => needs;
}
