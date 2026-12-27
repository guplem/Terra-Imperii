using Godot;
using Terra.Play.Cities;

namespace Terra.Game.Interface;

/// <summary>The flag of a city as a small drawing: the same cloth as on its houses.</summary>
internal sealed partial class FlagSign : Control
{
    private CityFlag _flag;

    public FlagSign()
        : this(CityFlag.Of(0))
    {
    }

    public FlagSign(CityFlag flag, float size = 22)
    {
        _flag = flag;
        CustomMinimumSize = new(size, size);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public CityFlag Flag
    {
        get => _flag;
        set
        {
            _flag = value;
            QueueRedraw();
        }
    }

    // The drawing uses a square from 0 to 24.
    public override void _Draw()
    {
        var unit = Mathf.Min(Size.X, Size.Y) / 24;
        DrawSetTransform((Size - (Vector2.One * 24 * unit)) / 2, 0, Vector2.One * unit);
        DrawLine(new(3.5f, 1), new(3.5f, 23), Style.BronzeDark, 2.2f, true);
        DrawCloth(this, new(4.5f, 2), new(18, 13), _flag, 1);
    }

    /// <summary>Draws the cloth to the right of its pole.</summary>
    /// <param name="on">It draws now.</param>
    /// <param name="top">The upper corner at the pole.</param>
    /// <param name="size">The length and the height.</param>
    /// <param name="flag">The flag.</param>
    /// <param name="edge">The width of the line around it.</param>
    /// <param name="line">The color of that line, or null for a darker one of the cloth.</param>
    public static void DrawCloth(CanvasItem on, Vector2 top, Vector2 size, CityFlag flag, float edge, Color? line = null)
    {
        var cloth = new Color(flag.Cloth);
        Vector2 At(double row, double column) => top + new Vector2((float)(flag.Length(row) * column), (float)row) * size;
        foreach (var (high, low) in flag.Rows.Zip(flag.Rows.Skip(1)))
        {
            foreach (var (near, far) in flag.Columns.Zip(flag.Columns.Skip(1)))
            {
                on.DrawColoredPolygon([At(high, near), At(high, far), At(low, far), At(low, near)], flag.IsLight((high + low) / 2, (near + far) / 2) ? Style.Marble : cloth);
            }
        }
        on.DrawPolyline([At(0, 0), .. flag.Rows.Select(row => At(row, 1)), At(1, 0), At(0, 0)], line ?? cloth.Darkened(0.25f), edge, true);
    }
}
