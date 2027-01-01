namespace Terra.Play.Opening;

/// <summary>
/// The time of the opening. The game loads meanwhile, so a picture can take long while the sound goes on. The picture then
/// goes a little faster until it is with the sound again. It never jumps.
/// </summary>
/// <param name="seconds">How long the opening is.</param>
public sealed class StudioRun(double seconds)
{
    public const double LongestStep = 1 / 24.0;

    // A sound that is so far behind does not play at all, for example with no loudspeaker.
    private const double Lost = 0.25;
    private const double Slowest = 0.2;

    private const double FadeOfSkip = 0.3;

    private double _end = seconds;
    private double _fade = StudioMotion.Fade;

    public double Time { get; private set; }

    public bool IsOver => Time >= _end;

    /// <summary>The seconds until its end.</summary>
    public double Left => Math.Max(0, _end - Time);

    /// <summary>How clear the logo is, from 0 to 1.</summary>
    public double Strength => 1 - StudioMotion.Soft(StudioMotion.Part(Time, _end - _fade, _fade));

    /// <param name="delta">The seconds since the last picture.</param>
    /// <param name="heard">The place in the melody that the player hears now, or null with no sound.</param>
    public void Pass(double delta, double? heard)
    {
        var step = Math.Min(delta, LongestStep);
        var gap = heard - (Time + step) is { } far && far > -Lost ? far : 0;
        Time += step + Math.Clamp(gap, -step * Slowest, step);
    }

    /// <summary>The player has seen enough.</summary>
    public void Skip()
    {
        if (_end - Time > FadeOfSkip)
        {
            (_end, _fade) = (Time + FadeOfSkip, FadeOfSkip);
        }
    }
}
