using Godot;
using Terra.Game.Interface;

namespace Terra.Game.Curtains;

/// <summary>
/// A side of the curtain: a fine meander between two lines, as on the hem of a toga, and the shadow that the cloth throws on
/// the city beside it.
/// </summary>
internal sealed partial class CurtainEdge : Control
{
    /// <summary>The room of the hem.</summary>
    public const float Wide = 56;

    /// <summary>The shadow reaches this far beside the cloth.</summary>
    public const float Shadow = 90;

    // The inner line stays outside of the screen when the cloth covers it.
    private const float Line = Wide - 4;
    private const float Unit = 4;
    private const float Turn = 7 * Unit;

    private readonly bool _isRight;

    public CurtainEdge()
        : this(true)
    {
    }

    /// <param name="isRight">The right side goes first when the curtain comes in. The left one goes last when it leaves.</param>
    public CurtainEdge(bool isRight)
    {
        _isRight = isRight;
        Style.Quiet(this);
    }

    public override void _Draw()
    {
        // The outer side of the hem is at zero, and the cloth goes to the other side of it.
        var way = _isRight ? -1 : 1;
        float X(float inside) => (_isRight ? Size.X : 0) + (way * inside);
        var (dark, clear) = (new Color(Style.Shadow, 0.5f), new Color(Style.Shadow, 0));
        DrawPolygon([new(X(0), 0), new(X(-Shadow), 0), new(X(-Shadow), Size.Y), new(X(0), Size.Y)], [dark, clear, clear, dark]);
        var bronze = Style.BronzeLight;
        DrawRect(new Rect2(Mathf.Min(X(0), X(5)), 0, 5, Size.Y), Style.Bronze);
        DrawLine(new(X(5), 0), new(X(5), Size.Y), new Color(bronze, 0.9f), 1.5f, true);
        DrawLine(new(X(Line), 0), new(X(Line), Size.Y), new Color(bronze, 0.8f), 1.5f, true);

        // Whole turns only, so the pattern begins and ends in the same way.
        var count = Mathf.Max(1, Mathf.RoundToInt(Size.Y / Turn));
        var unit = Size.Y / (7 * count);
        const float foot = 16;
        Vector2 At(int turn, float along, float up) => new(X(foot + ((6 - up) * Unit)), ((turn * 7) + along) * unit);
        for (var turn = 0; turn < count; turn++)
        {
            DrawPolyline([At(turn, 0, 6), At(turn, 0, 0), At(turn, 5, 0), At(turn, 5, 4), At(turn, 2, 4), At(turn, 2, 2), At(turn, 3.4f, 2)], bronze, 2, true);
        }
        DrawLine(At(0, 0, 6), At(count, 0, 6), bronze, 2, true);
    }
}
