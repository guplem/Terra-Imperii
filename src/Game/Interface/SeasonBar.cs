using Godot;

namespace Terra.Game.Interface;

/// <summary>A thin line that fills: a work or a goal. The days of a season are `SeasonPills`.</summary>
internal sealed partial class SeasonBar : Control
{
    private float _share;

    public SeasonBar()
    {
        CustomMinimumSize = new(120, 5);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public float Share
    {
        get => _share;
        set
        {
            if (Mathf.Abs(value - _share) > 0.002f)
            {
                _share = value;
                QueueRedraw();
            }
        }
    }

    public override void _Draw()
    {
        DrawStyleBox(Style.Box(Style.HollowDark, Style.HollowDark, 2, 0), new Rect2(Vector2.Zero, Size));
        if (_share > 0)
        {
            DrawStyleBox(Style.Box(Style.Terracotta, Style.Terracotta, 2, 0), new Rect2(0, 0, Mathf.Max(3, Size.X * _share), Size.Y));
        }
    }
}
