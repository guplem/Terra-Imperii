using Godot;
using Terra.Play.Build;

namespace Terra.Game.Buildings;

/// <summary>
/// What is below the feet and the loads on a bridge of stone that is not ready: the bank, the rubble without its road, or
/// the straight logs of the builders. The numbers are metres over the ready floor. They change softly, so nobody jumps.
/// </summary>
/// <param name="length">The length of the bridge.</param>
/// <param name="floor">The height of the ready floor, and of the ground before it.</param>
/// <param name="ground">The height of the ground.</param>
internal sealed class DeckGround(float length, Func<float, float> floor, Func<float, float> ground)
{
    private const float Step = 0.5f;
    private const float Before = 8; // Metres on the bank.
    private const float Speed = 1; // Metres in a second.
    private const float Edge = 0.4f;

    private readonly float[] _over = new float[(int)((length + (2 * Before)) / Step) + 1];

    private (float From, float To)? _logs;
    private (float From, float Low, float Slope) _line = (float.NaN, 0, 0);

    /// <summary>Looks at what lies there now.</summary>
    /// <param name="crew">The people and their things.</param>
    /// <param name="seconds">The time since the last picture, or 0 at the start.</param>
    public void Follow(DeckCrew crew, float seconds)
    {
        var stage = ArchPlan.StageOf(crew.PoseOf);
        _logs = stage is { } logs ? (logs.From, logs.To) : null;
        var ready = crew.Plan.FloorTo(crew.IsPlaced, _ => null);
        for (var i = 0; i < _over.Length; i++)
        {
            var along = (i * Step) - Before;
            var goal = _logs is { } on && along >= on.From && along <= on.To ? Line(on.From, along) - floor(along)
                : along < 0 || along > length ? 0
                : along <= ready ? -crew.Plan.Missing(along, crew.IsPlaced)
                : Mathf.Min(ground(along) - floor(along), 0);
            _over[i] = seconds > 0 ? Mathf.MoveToward(_over[i], goal, seconds * Speed) : goal;
        }
    }

    /// <summary>Where a load would lie. The logs of the builders are not in it, because their work counts them.</summary>
    public float Over(float along)
    {
        var at = Mathf.Clamp((along + Before) / Step, 0, _over.Length - 1.001f);
        return Mathf.Lerp(_over[(int)at], _over[(int)at + 1], at - (int)at);
    }

    /// <summary>Where the feet are.</summary>
    public float Feet(float lateral, float along)
    {
        var step = _logs is { } logs && Mathf.Abs(lateral) < 1.3f ? Mathf.Clamp(Mathf.Min(along - logs.From, logs.To - along) / Edge, 0, 1) : 0;
        return Over(along) + (step * ArchPlan.StageHigh);
    }

    /// <summary>The height of the straight logs, over the highest place of the bent floor below them.</summary>
    /// <param name="from">Their near end.</param>
    /// <param name="along">The place on them.</param>
    public float Line(float from, float along)
    {
        if (_line.From != from)
        {
            const int looks = 10;
            var (tail, front) = (floor(from), floor(from + ArchPlan.StageLength));
            var slope = (front - tail) / ArchPlan.StageLength;
            var low = Enumerable.Range(0, looks + 1).Max(i => floor(from + (i * ArchPlan.StageLength / looks)) - (slope * i * ArchPlan.StageLength / looks));
            _line = (from, low, slope);
        }
        return _line.Low + (_line.Slope * (along - from));
    }
}
