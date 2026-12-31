namespace Terra.Sim.Saves;

/// <summary>The calendar of the saves until format 53: a day of 9,000 ticks, and one day in each season.</summary>
internal static class LongerSeasons
{
    private const int Day = 9_000;

    internal const int OldYear = 4 * Day;
}
