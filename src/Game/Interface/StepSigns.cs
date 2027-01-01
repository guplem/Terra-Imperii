using Godot;
using Terra.Game.Play;
using Terra.Play.Words;

namespace Terra.Game.Interface;

/// <summary>The numbers of the orders on the ground, while the person is selected. <see cref="GoalLine"/> draws the way between them.</summary>
internal sealed partial class StepSigns(PlayState play, Func<Vector2, float> height) : Control
{
    private const float Over = 0.6f;

    private readonly List<StepNumber> _signs = [];

    public StepSigns()
        : this(null!, _ => 0)
    {
    }

    public override void _Ready()
    {
        Style.Quiet(this);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        var camera = GetViewport().GetCamera3D();
        var used = 0;
        List<Vector2> taken = [];
        foreach (var row in play.Mode == Mode.Leading ? [] : play.Steps)
        {
            if (row is not { Number: > 0, At: { } place })
            {
                continue;
            }
            var at = new Vector2(place.X / 1000f, place.Z / 1000f);
            var point = new Vector3(at.X, height(at) + Over, at.Y);
            if (camera.IsPositionBehind(point))
            {
                continue;
            }
            if (used == _signs.Count)
            {
                _signs.Add(new StepNumber());
                AddChild(_signs[used]);
            }
            var sign = _signs[used++];
            sign.Set(row.Number, row == play.Steps[0]);
            var on = (camera.UnprojectPosition(point) - (Vector2.One * StepNumber.Side / 2)).Round();

            // Two orders at one place stand beside each other.
            while (taken.Any(other => other.DistanceTo(on) < StepNumber.Side))
            {
                on.X += StepNumber.Side;
            }
            taken.Add(on);
            sign.Position = on;
        }
        for (var i = 0; i < _signs.Count; i++)
        {
            _signs[i].Visible = i < used;
        }
    }
}
