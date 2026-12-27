namespace Terra.Sim.Core;

/// <summary>How the ticks make days and years. At normal speed, a day takes 15 minutes.</summary>
/// <remarks>
/// A rule that means a part of a day says so, such as <c>TicksPerDay / 4</c>, and never a number of ticks. What a body needs, what a
/// fire burns and what a tool lasts are parts of a day. A walk, a blow and a piece of work have their own time.
/// </remarks>
public static class Calendar
{
    public const int TicksPerDay = 9_000;

    /// <summary>One day for each season.</summary>
    public const int DaysPerYear = 4;

    public const int TicksPerYear = TicksPerDay * DaysPerYear;

    /// <summary>
    /// One year in the life of a body: 40 minutes. It does not follow the seasons, so a longer year gives nobody a longer childhood
    /// and lets no family wait longer for a child.
    /// </summary>
    public const int TicksPerAge = 24_000;
}
