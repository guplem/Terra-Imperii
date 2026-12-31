namespace Terra.Play.Tutorial;

/// <summary>What the player learned, in all games of this computer. A save knows nothing of it.</summary>
/// <param name="known">The names from the disk, with a comma between two.</param>
/// <param name="met">The names of the lessons that the player saw or did.</param>
/// <param name="write">Takes both for the disk after each change.</param>
public sealed class LessonMemory(string known = "", string met = "", Action<string, string>? write = null)
{
    // A name of a newer game stays, so an older game does not lose it.
    private readonly List<string> _known = Names(known);
    private readonly List<string> _met = Names(met);

    /// <summary>The lessons for the list of the menu, in the order of the table.</summary>
    public IReadOnlyList<LessonRow> Met => [.. LessonRows.All.Where(row => _met.Contains(row.Name))];

    public bool KnowsAll => LessonRows.All.All(row => Knows(row.Name));

    public bool Knows(string name) => _known.Contains(name);

    /// <summary>The lesson never comes again by itself.</summary>
    public void Know(params IEnumerable<string> names) => Add(_known, names);

    public void Meet(string name) => Add(_met, [name]);

    /// <summary>All lessons can come again. The list of the menu stays.</summary>
    public void Forget()
    {
        _known.Clear();
        Write();
    }

    private void Add(List<string> all, IEnumerable<string> names)
    {
        string[] news = [.. names.Except(all)];
        if (news.Length > 0)
        {
            all.AddRange(news);
            Write();
        }
    }

    private void Write() => write?.Invoke(string.Join(',', _known), string.Join(',', _met));

    private static List<string> Names(string text) => [.. text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct()];
}
