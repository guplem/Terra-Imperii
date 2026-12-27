namespace Terra.Play.Hearing;

/// <summary>
/// Which piece of one people comes next. The pieces lie in a bag: each one plays once before one comes again. The time of
/// the day has a say, but only a wish: a day is short, and some pieces would never come.
/// </summary>
/// <param name="pieces">At least three pieces.</param>
/// <param name="chance">A number from 0 to 1, where 1 never comes.</param>
public sealed class MusicOrder(IReadOnlyList<string> pieces, Func<double> chance)
{
    private const string Theme = "theme";

    // How much more often a piece comes at its time than one with no time, and how much less at another time.
    private const double AtItsTime = 4;
    private const double AtAnotherTime = 0.25;

    private readonly List<string> _bag = [];
    private string? _last;
    private (string[] Bag, string? Last) _before = ([], null);

    /// <summary>The next piece.</summary>
    /// <param name="hour">The hour of the day in the city, from 0 to 24.</param>
    public string Next(double hour)
    {
        FillEmpty();
        return Take([.. _bag.Where(piece => piece != _last)], hour);
    }

    /// <summary>
    /// The first piece after another music or after silence. The theme opens the start menu. A city never begins with it, or
    /// each load would sound the same.
    /// </summary>
    public string Open(double hour, bool isMenu)
    {
        FillEmpty();
        if (isMenu)
        {
            return _last == Theme ? Next(hour) : Take([Theme], hour);
        }
        if (!_bag.Exists(piece => piece != Theme && piece != _last))
        {
            _bag.Clear();
            _bag.AddRange(pieces);
        }
        return Take([.. _bag.Where(piece => piece != Theme && piece != _last)], hour);
    }

    /// <summary>The last choice did not play, so it can come again soon.</summary>
    public void TakeBack()
    {
        _bag.Clear();
        _bag.AddRange(_before.Bag);
        _last = _before.Last;
    }

    private void FillEmpty()
    {
        if (_bag.Count == 0)
        {
            _bag.AddRange(pieces);
        }
    }

    private string Take(IReadOnlyList<string> offered, double hour)
    {
        var rest = chance() * offered.Sum(piece => Wish(piece, hour));
        var chosen = offered[^1];
        foreach (var piece in offered)
        {
            rest -= Wish(piece, hour);
            if (rest < 0)
            {
                chosen = piece;
                break;
            }
        }
        _before = ([.. _bag], _last);
        _bag.Remove(chosen);
        _last = chosen;
        return chosen;
    }

    private static double Wish(string piece, double hour) => piece switch
    {
        "morning" => hour is >= 5 and < 11 ? AtItsTime : AtAnotherTime,
        "evening" => hour is >= 17 and < 23 ? AtItsTime : AtAnotherTime,
        _ => 1,
    };
}
