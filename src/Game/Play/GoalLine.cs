using Godot;
using Terra.Game.Land;
using Terra.Game.World;
using Terra.Play.Words;

namespace Terra.Game.Play;

/// <summary>
/// Soft dots on the ground from the selected person to the place where the person goes. The dots stand still, and the ones
/// that the person reaches go away. It is the direction and not the way: only the rules know the way around a house.
/// </summary>
internal sealed partial class GoalLine : Node3D
{
    private const float Step = 1.5f;
    private const float FromFeet = 1.3f;
    private const float Lift = 0.11f;
    private const float FadeSeconds = 0.35f;
    private const int Most = 320;

    private readonly PlayState _play;
    private readonly LandView _land;
    private readonly PeopleView _people;
    private readonly MultiMesh _dots = new()
    {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
        UseColors = true,
        Mesh = new PlaneMesh { Size = Vector2.One },
        InstanceCount = Most,
        VisibleInstanceCount = 0,
    };

    private int _person;
    private Vector2 _goal;
    private float _strength;

    public GoalLine(PlayState play, LandView land, PeopleView people)
    {
        (_play, _land, _people) = (play, land, people);
        var paint = new ShaderMaterial { Shader = GD.Load<Shader>("res://Play/goal.gdshader") };
        var one = new MultiMesh { TransformFormat = _dots.TransformFormat, UseColors = true, Mesh = _dots.Mesh, InstanceCount = 1 };
        AddChild(new WarmUp(new MultiMeshInstance3D { Multimesh = one, MaterialOverride = paint }));
        AddChild(new MultiMeshInstance3D
        {
            Multimesh = _dots,
            MaterialOverride = paint,
            CustomAabb = new Aabb(new(-500, -200, -500), new(2500, 900, 2500)),
        });
    }

    public GoalLine()
        : this(null!, null!, null!)
    {
    }

    public override void _Process(double delta)
    {
        var items = _play.Selection.Items;
        var person = items.Count == 1 ? items[0] : 0;
        var end = person == 0 ? null : PersonNow.End(_play.World, new(person));
        if (end is { } place)
        {
            var goal = new Vector2(place.X / 1000f, place.Z / 1000f);
            if (person != _person || goal != _goal)
            {
                (_person, _goal, _strength) = (person, goal, 0);
            }
        }
        _strength = Mathf.MoveToward(_strength, end is null || person != _person ? 0 : 1, (float)delta / FadeSeconds);
        var count = 0;
        foreach (var figure in _people.Figures)
        {
            if (_strength <= 0 || figure.Id != _person)
            {
                continue;
            }
            var feet = new Vector2(figure.Place.X, figure.Place.Z);
            var length = feet.DistanceTo(_goal) - FromFeet;
            var way = (feet - _goal).Normalized();
            var eye = GetViewport().GetCamera3D().GlobalPosition;

            // A far way gets more room between its dots, so it never ends in the middle.
            var step = Mathf.Max(Step, length / ((Most / 2) - 1));
            for (var far = 0f; far < length && count < Most; far += step)
            {
                var at = _goal + (way * far);
                var ground = new Vector3(at.X, Mathf.Max(_land.WaterAround(at.X, at.Y), _land.FloorAt(at.X, at.Y)) + Lift, at.Y);
                var size = Mathf.Clamp(eye.DistanceTo(ground) * 0.009f, 0.3f, 1.1f);

                // The last dot grows out of nothing, so no dot jumps into the picture.
                var part = Mathf.Min(1, (length - far) / step) * _strength;
                _dots.SetInstanceTransform(count, new(Basis.FromScale(new(size, 1, size)), ground));
                _dots.SetInstanceColor(count++, Marks.Selected with { A = 0.75f * part });
            }
        }
        // The ways between the later orders are a little thinner, and they begin where the order before ends.
        var eyes = GetViewport().GetCamera3D().GlobalPosition;
        Vector2? from = null;
        foreach (var row in _play.Steps)
        {
            if (row is not { Number: > 0, At: { } at })
            {
                continue;
            }
            var to = new Vector2(at.X / 1000f, at.Z / 1000f);
            if (from is { } start && start.DistanceTo(to) is var length && length > 0)
            {
                var step = Mathf.Max(Step, length * _play.Steps.Count / Most);
                for (var far = step; far < length && count < Most; far += step)
                {
                    var on = start.Lerp(to, far / length);
                    var ground = new Vector3(on.X, Mathf.Max(_land.WaterAround(on.X, on.Y), _land.FloorAt(on.X, on.Y)) + Lift, on.Y);
                    var size = Mathf.Clamp(eyes.DistanceTo(ground) * 0.0085f, 0.28f, 1f);
                    _dots.SetInstanceTransform(count, new(Basis.FromScale(new(size, 1, size)), ground));
                    _dots.SetInstanceColor(count++, Marks.Selected with { A = 0.75f });
                }
            }
            from = to;
        }
        _dots.VisibleInstanceCount = count;
    }
}
