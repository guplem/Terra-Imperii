namespace Terra.Play.Hearing;

/// <summary>The silence between the pieces. In a long one, the player hears only the city, the birds and the water.</summary>
/// <param name="chance">A number from 0 to 1, where 1 never comes.</param>
public sealed class MusicRests(Func<double> chance)
{
    private bool _isLongNext;

    /// <summary>The seconds after a piece that ended: a short rest, then a long one, and so on.</summary>
    public double AfterPiece()
    {
        var isLong = _isLongNext;
        _isLongNext = !isLong;
        return isLong ? 120 + (60 * chance()) : 10 + (10 * chance());
    }
}
