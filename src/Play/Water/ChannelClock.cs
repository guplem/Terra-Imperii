namespace Terra.Play.Water;

/// <summary>
/// How a new cell of a canal sinks and how its water rises, on the clock of <see cref="ChannelTimes"/>. The shaders do the
/// same in `canal_clock.gdshaderinc`, so change both.
/// </summary>
public static class ChannelClock
{
    /// <summary>A new cell needs this time to sink.</summary>
    public const double DigSeconds = 1.6;

    /// <summary>The water needs this time to rise from the bed.</summary>
    public const double FillSeconds = 2.4;

    /// <summary>The water begins this far below its last height, in metres.</summary>
    public const double Rise = 0.34;

    // The cells of one filling follow each other faster than this. The water goes softly over the border of two of them. The
    // border of an old cell and a new one is a wall, because the old one must not change.
    private const double Together = 0.5;

    /// <summary>How much of the hole is there, from 0 to 1.</summary>
    public static double DugAt(double now, double since) => ChannelShape.Soft(0, DigSeconds, now - since);

    /// <summary>How much of the water is there, from 0 to 1.</summary>
    public static double FilledAt(double now, double since) => ChannelShape.Soft(0, FillSeconds, now - since);

    /// <summary>The moments of a cell at its border with another one.</summary>
    internal static ChannelTimes Border(ChannelTimes own, ChannelTimes other) => new(Soften(own.Dug, other.Dug), Soften(own.Wet, other.Wet));

    private static double Soften(double own, double other) => Math.Abs(own - other) <= Together ? (own + other) / 2 : own;
}
