namespace Terra.Sim.Core;

public enum Season : byte
{
    Spring,
    Summer,
    Autumn,
    Winter,
}

/// <summary>The hour and the season of a tick. Each day starts with the sunrise, and a new game starts in spring.</summary>
public static class Clock
{
    /// <summary>The night is the last third of the day.</summary>
    public const int NightStart = Calendar.TicksPerDay * 2 / 3;

    private const int WarmPart = Calendar.TicksPerYear - Calendar.TicksPerSeason;

    public static Season SeasonOf(long now) => (Season)(now % Calendar.TicksPerYear / Calendar.TicksPerSeason);

    public static bool IsWinter(long now) => SeasonOf(now) == Season.Winter;

    /// <summary>The ticks since the season began.</summary>
    public static int TimeOfSeason(long now) => (int)(now % Calendar.TicksPerSeason);

    /// <summary>The day of the season, and the first one is 0.</summary>
    public static int DayOfSeason(long now) => TimeOfSeason(now) / Calendar.TicksPerDay;

    /// <summary>The ticks since the sunrise.</summary>
    public static int TimeOfDay(long now) => (int)(now % Calendar.TicksPerDay);

    public static bool IsNight(long now) => TimeOfDay(now) >= NightStart;

    /// <summary>The sunset of the first evening that is not before this tick and not in winter, because then nobody goes out.</summary>
    public static long NextEvening(long from)
    {
        var at = (from / Calendar.TicksPerDay * Calendar.TicksPerDay) + NightStart;
        while (at < from || IsWinter(at))
        {
            at += Calendar.TicksPerDay;
        }
        return at;
    }

    /// <summary>The ticks from the start of the game with no winter in them. Plants grow only in these.</summary>
    public static long WarmTicks(long now) =>
        (now / Calendar.TicksPerYear * WarmPart) + Math.Min(now % Calendar.TicksPerYear, WarmPart);
}
