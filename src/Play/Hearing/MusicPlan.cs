namespace Terra.Play.Hearing;

/// <summary>What the player of the music does now.</summary>
public enum MusicStep : byte
{
    None,

    /// <summary>Load <see cref="MusicPlan.Piece"/>. It begins in some seconds.</summary>
    Load,

    /// <summary>Play <see cref="MusicPlan.Piece"/>.</summary>
    Begin,
}

/// <summary>
/// When the next piece begins, and which one. It goes on when another city comes, so the memory of the last pieces stays.
/// </summary>
/// <param name="piecesOf">The pieces of a people.</param>
/// <param name="chance">A number from 0 to 1, where 1 never comes.</param>
public sealed class MusicPlan(Func<string, IReadOnlyList<string>> piecesOf, Func<double> chance)
{
    // Enough for a slow disk. The choice comes so late because it follows the hour of the day.
    private const double SecondsToLoad = 4;
    private const double SecondsToOpen = 1;
    private const double SecondsAfterFade = 2;

    // Each people remembers its last pieces, also while another one plays.
    private readonly Dictionary<string, MusicOrder> _orders = [];
    private readonly MusicRests _rests = new(chance);
    private bool _isMenu;
    private bool _isOpening;
    private bool _isLoaded;
    private bool _isWanted;

    // The seconds of silence that are left, or null while a piece plays.
    private double? _rest;

    public string People { get; private set; } = "";

    /// <summary>The piece that plays, or the next one after <see cref="MusicStep.Load"/>.</summary>
    public string Piece { get; private set; } = "";

    /// <summary>
    /// A city or the start menu appears. The answer is true when the piece that plays must fade away for another people.
    /// Call <see cref="EndFade"/> then.
    /// </summary>
    public bool Enter(string people, bool isMenu, bool isPlaying)
    {
        var isNew = people != People;

        // The theme opens the menu, so a silence of minutes ends there. The city does not take over a theme that waits.
        var opensNow = !isPlaying && isMenu != _isMenu && (isMenu || _isOpening);
        _isMenu = isMenu;
        if (!isNew && !opensNow)
        {
            return false;
        }
        TakeBack();
        (People, _isOpening, _isWanted) = (people, true, false);
        _rest = isPlaying ? null : SecondsToOpen;
        return isPlaying;
    }

    /// <summary>The piece of the people before is gone.</summary>
    public void EndFade() => _rest = SecondsAfterFade;

    /// <summary>
    /// A piece came to its end. The news can come after <see cref="Enter"/>, when it ended while the city loaded. Then the
    /// silence has already begun.
    /// </summary>
    public void EndPiece() => _rest ??= _rests.AfterPiece();

    /// <summary>The player wants to hear the music now, so it waits for nothing. It does nothing while a piece plays.</summary>
    public void EndRest()
    {
        if (_rest is not null)
        {
            (_rest, _isWanted) = (0, true);
        }
    }

    /// <summary>Lets the time go on. Call it in each picture.</summary>
    /// <param name="seconds">The time since the last call.</param>
    /// <param name="hour">The hour of the day in the city.</param>
    /// <param name="isUnderCall">A horn or a fanfare sounds. Two melodies at once are only noise, so a new piece waits.</param>
    public MusicStep Update(double seconds, double hour, bool isUnderCall)
    {
        if (_rest is not { } rest)
        {
            return MusicStep.None;
        }
        _rest = rest -= seconds;
        if (!_isLoaded && rest <= SecondsToLoad)
        {
            if (!_orders.TryGetValue(People, out var order))
            {
                _orders[People] = order = new(piecesOf(People), chance);
            }
            Piece = _isOpening ? order.Open(hour, _isMenu) : order.Next(hour);
            _isLoaded = true;
            return MusicStep.Load;
        }
        if (rest > 0 || (isUnderCall && !_isWanted))
        {
            return MusicStep.None;
        }
        (_rest, _isLoaded, _isOpening, _isWanted) = (null, false, false, false);
        return MusicStep.Begin;
    }

    // A piece that nobody heard did not play.
    private void TakeBack()
    {
        if (_isLoaded)
        {
            _orders[People].TakeBack();
            _isLoaded = false;
        }
    }
}
