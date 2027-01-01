using Godot;

namespace Terra.Game.Interface;

/// <summary>One pill for each day of the season. A day that is over is full, the day of now fills, and a later day is empty.</summary>
internal sealed partial class SeasonPills : Control
{
    private const float High = 6;
    private const float Gap = 4;

    private IReadOnlyList<float> _days = [];

    public SeasonPills()
    {
        CustomMinimumSize = new(120, High);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>The part of each day that is over, from 0 to 1.</summary>
    public IReadOnlyList<float> Days
    {
        get => _days;
        set
        {
            if (value.Count != _days.Count || value.Zip(_days).Any(day => Mathf.Abs(day.First - day.Second) > 0.005f))
            {
                _days = value;
                QueueRedraw();
            }
        }
    }

    public override void _Draw()
    {
        const int round = (int)High / 2;
        var wide = (Size.X - (Gap * (_days.Count - 1))) / _days.Count;
        for (var day = 0; day < _days.Count; day++)
        {
            var left = day * (wide + Gap);
            DrawStyleBox(Style.Box(Style.HollowDark, Style.HollowDark, round, 0), new Rect2(left, 0, wide, High));
            if (_days[day] > 0)
            {
                DrawStyleBox(Style.Box(Style.Terracotta, Style.Terracotta, round, 0), new Rect2(left, 0, Mathf.Max(High, wide * _days[day]), High));
            }
        }
    }
}
