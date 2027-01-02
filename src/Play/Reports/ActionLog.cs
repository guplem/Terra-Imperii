using System.Globalization;

namespace Terra.Play.Reports;

/// <summary>
/// What happened lately: the actions of the player, and the errors of the game. Errors come from any thread. It forgets the
/// oldest line, and it goes on from one city to the next, so the start menu still knows what happened before.
/// </summary>
/// <param name="seconds">The seconds since the program began.</param>
/// <param name="most">It keeps so many lines.</param>
public sealed class ActionLog(Func<double> seconds, int most = 60)
{
    private readonly Lock _door = new();
    private readonly List<(double At, string Kind, string Text, int Count)> _lines = [];

    /// <summary>The same thing again, with nothing between, is one line with a number.</summary>
    /// <param name="kind">What happened, such as the name of an order or of a button.</param>
    /// <param name="text">More about it, or nothing.</param>
    public void Add(string kind, string text = "")
    {
        lock (_door)
        {
            var count = _lines is [.., var last] && (last.Kind, last.Text) == (kind, text) ? last.Count + 1 : 1;
            if (count > 1)
            {
                _lines.RemoveAt(_lines.Count - 1);
            }
            _lines.Add((seconds(), kind, text, count));
            if (_lines.Count > most)
            {
                _lines.RemoveAt(0);
            }
        }
    }

    /// <summary>From old to new, such as "12:03 PlaceBuilding Hut, 20, 31 (3 times)".</summary>
    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_door)
            {
                return [.. _lines.Select(line => string.Create(CultureInfo.InvariantCulture,
                    $"{(int)line.At / 60:00}:{(int)line.At % 60:00} {line.Kind}{(line.Text.Length > 0 ? $" {line.Text}" : "")}{(line.Count > 1 ? $" ({line.Count} times)" : "")}"))];
            }
        }
    }
}
