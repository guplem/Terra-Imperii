using Godot;
using Terra.Game.Shell;
using Terra.Play.Civilizations;

namespace Terra.Game.Interface;

/// <summary>
/// A short row of the old pattern of the civilization, beside the title of a page, or a whole line below
/// the name of the game. A page has one.
/// </summary>
internal sealed partial class Ornament : Control
{
    private const int Most = 9;
    private const float Unit = 2.6f;

    private readonly bool _isWhole;

    public Ornament()
        : this(false)
    {
    }

    public Ornament(bool isWhole)
    {
        _isWhole = isWhole;
        Style.Quiet(this);
        CustomMinimumSize = new(0, 7 * Unit);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    public override void _Draw()
    {
        switch (CityLook.Kind.Frame)
        {
            case Frame.Meander:
                Meander();
                break;
            default:
                throw new NotSupportedException($"{CityLook.Kind.Frame} has no drawing.");
        }
    }

    // A row of hooks on one line, as on the edge of a Greek or Roman floor.
    private void Meander()
    {
        var count = _isWhole ? Mathf.RoundToInt(Size.X / (7 * Unit)) : Mathf.Min(Most, Mathf.FloorToInt((Size.X - 24) / (7 * Unit)));
        if (count < 3)
        {
            return;
        }

        // A whole line ends exactly at both edges.
        var unit = _isWhole ? Size.X / (7 * count) : Unit;
        var period = 7 * unit;
        var left = Size.X - (count * period) - (_isWhole ? 0 : 1);
        var color = new Color(Style.Bronze, 0.85f);
        Vector2 At(int turn, float x, float y) => new(left + (turn * period) + (x * unit), 1 + (y * unit));
        for (var turn = 0; turn < count; turn++)
        {
            DrawPolyline([At(turn, 0, 6), At(turn, 0, 0), At(turn, 5, 0), At(turn, 5, 4), At(turn, 2, 4), At(turn, 2, 2), At(turn, 3.4f, 2)], color, 1.3f, true);
        }
        DrawLine(At(0, 0, 6), At(count, 0, 6), color, 1.3f, true);
    }
}
