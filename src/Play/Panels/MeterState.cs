using Terra.Play.Words;

namespace Terra.Play.Panels;

/// <summary>An amount with a limit, as each panel shows it: a bar and "31/80".</summary>
/// <param name="Held">What is there.</param>
/// <param name="Most">The limit.</param>
/// <param name="Least">A small mark below the bar, or 0 for none.</param>
/// <param name="IsShort">Something waits for more of it.</param>
/// <param name="Need">The state of a need of a person. Goods and work have none, and their bar has the color of clay.</param>
/// <param name="Words">Words in place of the two numbers, such as "4.5 days".</param>
/// <param name="Zero">Where the bar begins, for a value that can be below zero.</param>
/// <param name="Coming">What is on the way. It has a paler color behind what is there.</param>
/// <param name="HasParts">Each unit has its own part of the bar, when there are only a few.</param>
public sealed record MeterState(int Held, int Most, int Least = 0, bool IsShort = false, Level? Need = null, string? Words = null, int Zero = 0, int Coming = 0, bool HasParts = false)
{
    /// <summary>From 0 to 1.</summary>
    public float Share => PartOf(Held);

    public string Text => Words ?? $"{Held}/{Most}";

    /// <summary>A need of a person, or another state with no numbers.</summary>
    /// <param name="share">From 0 to 1.</param>
    /// <param name="need">The state, which gives the color.</param>
    public static MeterState Of(float share, Level need) => new((int)Math.Round(share * 1000), 1000, Need: need);

    /// <summary>The place of a number on the bar, from 0 to 1.</summary>
    public float PartOf(int number) => Most <= 0 ? 0 : Math.Clamp(number / (float)Most, 0, 1);
}
