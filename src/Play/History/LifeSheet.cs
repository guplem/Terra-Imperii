using Terra.Play.Panels;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Families;
using Terra.Sim.History;

namespace Terra.Play.History;

/// <summary>The five pages about the life of the city.</summary>
public enum LifePage
{
    People,
    Food,
    Work,
    Mood,

    /// <summary>What the imperium did since its first day. It has numbers and no chart.</summary>
    Statistics,
}

/// <summary>How much of the past the charts show.</summary>
public enum LifeTime
{
    Day,
    Year,
    All,
}

/// <summary>A value at a tick.</summary>
public readonly record struct Point(long At, int Value);

/// <summary>
/// One line of a chart. The number decides its color, its dashes and its dots together, so nobody needs to tell red from
/// green.
/// </summary>
/// <param name="Look">From 0 to 3.</param>
public sealed record Line(string Name, int Look, IReadOnlyList<Point> Points);

/// <summary>What happened between two moments: up is what came, and down is what went away.</summary>
/// <param name="Steps">Each value counts from the moment before it. The first one is always 0.</param>
public sealed record Bars(string Name, bool IsUp, int Look, IReadOnlyList<Point> Steps);

/// <summary>A word below the chart, at the place of a tick.</summary>
public sealed record AxisWord(long At, string Text);

/// <summary>A large event on the charts.</summary>
public sealed record EventMark(MarkKind Kind, long At, long Until, string Text);

/// <summary>The value of now and its change, behind the title of a chart.</summary>
/// <param name="Count">The value, or the word of a mood.</param>
/// <param name="Change">Below zero it fell, and with zero it is the same.</param>
/// <param name="Amount">The size of the change.</param>
/// <param name="Level">The color of the value.</param>
public sealed record ChartHead(string Count, int Change, string Amount, Level Level = Level.Good);

/// <summary>One chart with the sentence above it. Who reads only the sentence knows enough.</summary>
/// <param name="Name">The key is <c>life.chart.</c> and this name.</param>
/// <param name="Level">The color of the sentence. Good has none.</param>
/// <param name="Unit">The values are this many times too large: 100 for hundredths of a day.</param>
public sealed record Chart(string Name, string Title, string Sentence, Level Level, IReadOnlyList<Line> Lines, IReadOnlyList<Bars> Bars, int Unit = 1)
{
    /// <summary>What stands behind the title, or null for a chart that has only events.</summary>
    public ChartHead? Head { get; init; }

    /// <summary>Only its first line. The other values of each moment are in the tip, and all lines are behind the arrow.</summary>
    public Chart Simple => Lines.Count == 0 ? this : this with { Lines = [Lines[0]], Bars = [] };

    /// <summary>The mood is no number for the player, so its chart shows faces and its scale stays the same.</summary>
    public bool IsMood => Name == $"{LifePage.Mood}";
}

/// <summary>A line that the player can click: a problem, a workplace, or a reason of the mood.</summary>
/// <param name="Value">A short number before the text, or nothing.</param>
/// <param name="Notice">The click helps as the same notice on the screen does.</param>
/// <param name="Things">The click selects these people or buildings, and goes there.</param>
/// <param name="Work">The kind of work whose choice stands beside the line, or null.</param>
/// <param name="IsDone">A condition that is true. It has nothing to click.</param>
public sealed record LifeRow(string Text, string Value, Level Level, Notice? Notice, IReadOnlyList<int> Things, BuildingType? Work = null, bool IsDone = false)
{
    /// <summary>The few words of the line, when it has some. The text is then in its tip.</summary>
    public string Brief { get; init; } = "";

    /// <summary>What the city has and what it needs, for a workplace or a condition.</summary>
    public MeterState? Meter { get; init; }

    /// <summary>Which condition of the growth.</summary>
    public GrowthPart? Part { get; init; }
}

/// <summary>What the city needs to grow, each condition done or missing.</summary>
/// <param name="Families">The conditions of a new family.</param>
/// <param name="Births">The conditions of a birth.</param>
/// <param name="Outlook">What comes next, in one sentence.</param>
public sealed record GrowthSheet(IReadOnlyList<LifeRow> Families, IReadOnlyList<LifeRow> Births, string Outlook);

/// <summary>Everything on one page.</summary>
/// <param name="Beginning">Why the charts have no older past, or nothing.</param>
/// <param name="RowsTitle">The words above the rows, or nothing.</param>
/// <param name="Growth">Only on the page of the people.</param>
/// <param name="IsWell">There is no problem, a new family can come and a child can be born. Only then the page says so.</param>
public sealed record LifeSheet(
    long From, long To, IReadOnlyList<Chart> Charts, IReadOnlyList<AxisWord> Axis, IReadOnlyList<EventMark> Marks,
    string Beginning, string RowsTitle, IReadOnlyList<LifeRow> Rows, IReadOnlyList<LifeRow> Problems,
    GrowthSheet? Growth, bool IsWell)
{
    /// <summary>The worst problem of the page, or nothing.</summary>
    public PageNow Now { get; init; } = new("");

    /// <summary>Only on the page of the statistics, and then the rest is empty.</summary>
    public StatisticSheet? Statistics { get; init; }
}
