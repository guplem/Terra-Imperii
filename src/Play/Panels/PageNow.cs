using Terra.Play.Words;

namespace Terra.Play.Panels;

/// <summary>The line below the title of a page.</summary>
/// <param name="Words">At most five words, or nothing.</param>
/// <param name="Level">Low waits for the player, and bad is a danger.</param>
/// <param name="More">The whole sentence, for the tip and behind the arrow.</param>
/// <param name="Helper">The person or the place that can help, or 0.</param>
public sealed record PageNow(string Words, Level Level = Level.Good, string More = "", int Helper = 0);
