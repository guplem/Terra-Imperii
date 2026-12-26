namespace Terra.Play.Build;

/// <summary>
/// The rules add work in small jumps, ten times in a second. The people on the screen must not go fast and slow with
/// each jump, so this share follows the one of the rules at an even speed.
/// </summary>
/// <param name="start">The share at the start, from 0 to 1.</param>
public sealed class SteadyShare(float start)
{
    // Two soft steps behind each other: one of them alone still shows each jump of the rules.
    private const float Softness = 0.25f; // seconds
    private const float Near = 0.0005f;

    private float _between = start;

    public float Value { get; private set; } = start;

    /// <summary>Goes nearer to the share of the rules, and ends exactly there.</summary>
    /// <param name="share">The share of the rules, from 0 to 1.</param>
    /// <param name="seconds">The time since the last picture, at the speed of the game.</param>
    public void Follow(float share, float seconds)
    {
        var step = 1 - MathF.Exp(-seconds / Softness);
        _between += (share - _between) * step;
        Value += (_between - Value) * step;

        // Only the end needs the exact number. A snap on the way would be a jump again.
        if (share is <= 0 or >= 1 && MathF.Abs(Value - share) < Near)
        {
            Jump(share);
        }
    }

    /// <summary>It is there at once.</summary>
    public void Jump(float share) => (_between, Value) = (share, share);
}
