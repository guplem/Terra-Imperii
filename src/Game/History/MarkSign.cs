using Godot;
using Terra.Game.Interface;
using Terra.Sim.History;

namespace Terra.Game.History;

/// <summary>The small sign of a large event: a house, an empty bowl or a flake of snow.</summary>
internal sealed partial class MarkSign : Control
{
    private readonly MarkKind _kind;

    public MarkSign()
        : this(MarkKind.Built)
    {
    }

    public MarkSign(MarkKind kind)
    {
        _kind = kind;
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new(16, 16);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    /// <summary>The color of the time of a trouble.</summary>
    public static Color ColorOf(MarkKind kind) => kind switch { MarkKind.Hunger => Style.Bad, MarkKind.HardWinter => Style.Frost, _ => Style.SoftInk };

    public static void DrawOn(CanvasItem on, MarkKind kind, Vector2 at)
    {
        var color = ColorOf(kind);
        switch (kind)
        {
            case MarkKind.Built:
                on.DrawColoredPolygon([at + new Vector2(-5.5f, 0), at + new Vector2(0, -5), at + new Vector2(5.5f, 0)], color);
                on.DrawRect(new Rect2(at + new Vector2(-3.8f, 0.5f), new(7.6f, 5)), color);
                break;
            case MarkKind.Hunger:
                // An empty bowl.
                on.DrawArc(at + new Vector2(0, -2), 5.5f, 0, Mathf.Pi, 14, color, 2, true);
                on.DrawLine(at + new Vector2(-6.5f, -2), at + new Vector2(6.5f, -2), color, 2, true);
                break;
            default:
                // A flake of snow.
                for (var i = 0; i < 3; i++)
                {
                    var way = Vector2.FromAngle(i * Mathf.Pi / 3) * 6;
                    on.DrawLine(at - way, at + way, color, 1.8f, true);
                }
                break;
        }
    }

    public override void _Draw() => DrawOn(this, _kind, Size / 2);
}
