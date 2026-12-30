using Terra.Sim.Buildings;

namespace Terra.Sim.Knowledge;

/// <summary>What a piece is, for every people. How a people learns it is in its book, as a <see cref="BookRow"/>.</summary>
/// <param name="piece">The name.</param>
/// <param name="realm">Its family.</param>
public sealed class PieceKind(Piece piece, Realm realm)
{
    public Piece Piece => piece;

    public Realm Realm => realm;

    /// <summary>
    /// The buildings that it opens, and the people who invented each one. A people with the piece in its own book builds
    /// it in its own way, and a city that learned it from others builds it as the inventors do. Without inventors, only the
    /// own way exists. Several pieces can open one building. See <see cref="Books.Opens"/>.
    /// </summary>
    public IReadOnlyList<Design> Opens { get; init; } = [];

    /// <summary>The number that it makes better, or None. A piece can also do both.</summary>
    public Gain Gain { get; init; }

    /// <summary>The row of the building that it opens already has the gain. So it helps only the people who build nothing with it.</summary>
    public bool IsGainInBuilding { get; init; }

    /// <summary>What it adds to that number, in percent of the first value.</summary>
    public int Percent { get; init; }
}
