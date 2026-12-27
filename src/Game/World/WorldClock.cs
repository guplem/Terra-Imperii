using System.Globalization;
using Godot;
using Terra.Game.Shell;
using Terra.Play.Time;
using Calendar = Terra.Sim.Core.Calendar;

namespace Terra.Game.World;

/// <summary>
/// What the light needs to know. `Day` goes from 0 (midnight) to 1. `Year` goes from 0 (the first day of spring) to 1,
/// and each season is a quarter of it. `Elapsed` is the number of days since the start, and the clouds follow it.
/// </summary>
public readonly record struct WorldTime(float Day, float Year, double Elapsed)
{
    public float Hour => Day * 24;
}

/// <summary>
/// Gives the time to the light. The rules own the real time, in ticks. For pictures, `--time=19.5` stops the clock at an
/// hour, `--season=0.6` stops the year, and `--day-length=20` makes a day of 20 seconds that starts at `--time`.
/// </summary>
/// <param name="ticks">The tick that the screen shows now, with its part. Without it, the clock runs alone.</param>
public sealed class WorldClock(Func<double>? ticks)
{
    /// <summary>The seconds of a day at normal speed.</summary>
    public const double NormalDay = (double)Calendar.TicksPerDay / Terra.Sim.Core.World.TicksPerSecond;
    private const double FirstDay = 9.0 / 24;

    private static readonly double? Hour = Number("time");
    private static readonly double? Season = Number("season");
    private static readonly double? DayLength = Number("day-length");

    private double _passed;

    /// <summary>The time that the benchmark shows, or null. It goes through a day and a year in one minute.</summary>
    public static WorldTime? Shown { get; set; }

    /// <summary>Moves the clock of the pictures. The clock of the rules needs no help.</summary>
    public void Advance(double seconds) => _passed += seconds;

    public WorldTime Now()
    {
        if (Shown is { } shown)
        {
            return shown;
        }
        if (ticks is not null && Hour is null && DayLength is null)
        {
            var now = ticks();
            var part = now % Calendar.TicksPerYear / Calendar.TicksPerYear;
            return new((float)(DayHour.At(now) / 24), (float)(Season ?? part), now / Calendar.TicksPerDay);
        }
        var moves = Hour is null || DayLength is not null;
        var days = (Hour / 24 ?? FirstDay) + (moves ? _passed / (DayLength ?? NormalDay) : 0);
        var year = Season ?? Mathf.PosMod(days / Calendar.DaysPerYear, 1);
        return new((float)Mathf.PosMod(days, 1), (float)year, days);
    }

    private static double? Number(string name) =>
        Arguments.Value(name) is { } text ? double.Parse(text, CultureInfo.InvariantCulture) : null;
}
