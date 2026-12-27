using System.Numerics;
using Terra.Game.People;
using Terra.Play.Details;
using Terra.Play.Life;

namespace Terra.Game.Animals;

/// <summary>
/// What the drawing knows of an animal. `Shown` is from 0 to 1, for one that comes or goes softly. `Look` turns the head to the left, in radians. The ears turn by themselves. `Bare` is the part of the wool that is gone. `OnFloor` is for a pet in a house, on a wall or in the air: its feet go to the height of its place and not to the land.
/// </summary>
internal readonly record struct AnimalView(Vector3 Place, float Heading, float Size, float Shown, Act Act, float Moment, float Look, float LeftEar, float RightEar, float Bare = 0, bool OnFloor = false);

/// <summary>The pose of one animal at this moment.</summary>
internal sealed class AnimalBody
{
    private const float MostTilt = 0.6f; // radians

    // How the turn of the head goes over the bones of the neck.
    private static readonly (string Bone, float Share)[] Look = [("Neck", 0.25f), ("NeckTop", 0.35f), ("Head", 0.4f)];

    private readonly int _count;
    private readonly Joint[] _joints;
    private readonly Quaternion[] _turns;

    // The movement alone, without the look and the ears. The next blend begins here, or it would add them two times.
    private readonly Quaternion[] _plain;
    private readonly Quaternion[] _before;
    private readonly (int Bone, float Share)[] _look;
    private readonly (int Left, int Right) _ears;
    private readonly Leg[] _legs;
    private Vector3 _hips;
    private Vector3 _hipsBefore;
    private Act? _act;
    private float _blend = 1;

    public AnimalBody(AnimalModel model)
    {
        Model = model;
        _count = model.Parents.Length;
        (_joints, _turns, _plain, _before) = (new Joint[_count], new Quaternion[_count], new Quaternion[_count], new Quaternion[_count]);
        _look = [.. Look.Select(part => (model.Bone(part.Bone), part.Share))];
        _ears = (model.Bone("EarL"), model.Bone("EarR"));
        _legs = [.. AnimalModel.Legs.Select(leg => new Leg(Bone(leg, "Upper"), Bone(leg, "Lower"), Bone(leg, "Cannon"), Bone(leg, "Toe")))];
    }

    public AnimalModel Model { get; }

    public AnimalView View { get; set; }

    /// <summary>Where the body stands: on a slope, between its feet.</summary>
    public Vector3 Place { get; private set; }

    public LevelChange Level { get; } = new();

    /// <summary>The height in pixels.</summary>
    public float Pixels { get; set; }

    /// <summary>Finds the bones and writes their rows. `ground` is the height of the land at a place.</summary>
    public void Shape(float step, Func<float, float, float> ground, Span<float> rows)
    {
        Read(step);
        _plain.CopyTo(_turns, 0);
        Turn(_look, View.Look);
        Turn([(_ears.Left, 1)], View.LeftEar);
        Turn([(_ears.Right, 1)], View.RightEar);
        Stand(ground);
        for (var i = 0; i < _count; i++)
        {
            Rig.Write(_joints[i], Model.Rests[i], rows[(i * 12)..]);
        }
    }

    /// <summary>
    /// How this bone moved from the rest pose, in the space of the animal: for a thing that is tied to it. It is of the last
    /// picture, and before the first one the animal is at rest.
    /// </summary>
    public (Vector3 Shift, Quaternion Turn) Moved(int bone)
    {
        var joint = _joints[bone];
        return _act is null ? (Vector3.Zero, Quaternion.Identity)
            : (joint.Place - Vector3.Transform(Model.Rests[bone], joint.Turn) + new Vector3(0, (Place.Y - View.Place.Y) / View.Size, 0), joint.Turn);
    }

    private int Bone(string leg, string part) => Model.Bone($"{leg[0]}{part}{leg[1]}");

    private void Read(float step)
    {
        if (_act != View.Act)
        {
            _blend = _act is null ? 1 : 0;
            _plain.CopyTo(_before, 0);
            _hipsBefore = _hips;
            _act = View.Act;
        }
        var clip = Model.Clip(View.Act);
        var spot = Math.Clamp(View.Moment, 0, 1) * (clip.Frames - 1);
        var first = Math.Min((int)spot, clip.Frames - 2);
        var share = spot - first;
        _blend = Math.Min(1, _blend + (step / Seconds(View.Act)));
        var soft = _blend * _blend * (3 - (2 * _blend));
        for (var i = 0; i < _count; i++)
        {
            var turn = Quaternion.Lerp(clip.Turns[(first * _count) + i], clip.Turns[((first + 1) * _count) + i], share);
            _plain[i] = soft < 1 ? Quaternion.Slerp(_before[i], turn, soft) : turn;
        }
        _hips = Vector3.Lerp(_hipsBefore, Vector3.Lerp(clip.Hips[first], clip.Hips[first + 1], share), soft);
    }

    // The seconds from the pose before to this movement.
    private static float Seconds(Act act) => act switch
    {
        Act.Gallop => 0.18f,
        Act.Leap => 0.14f,
        Act.Walk or Act.Stand or Act.Listen => 0.40f,
        _ => 0.25f,
    };

    private void Turn(ReadOnlySpan<(int Bone, float Share)> parts, float angle)
    {
        foreach (var (bone, share) in parts)
        {
            _turns[bone] = Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle * share) * _turns[bone];
        }
    }

    // The body leans with the land, and each foot goes to the height of the ground below it.
    private void Stand(Func<float, float, float> ground)
    {
        var heading = Quaternion.CreateFromAxisAngle(Vector3.UnitY, View.Heading);
        float Under(Vector3 foot)
        {
            var at = View.Place + Vector3.Transform(foot * View.Size, heading);
            return View.OnFloor ? View.Place.Y : ground(at.X, at.Z);
        }
        var feet = Model.Feet;
        var (front, back) = ((Under(feet[0]) + Under(feet[1])) / 2, (Under(feet[2]) + Under(feet[3])) / 2);
        var tilt = Math.Clamp(MathF.Atan2(front - back, (feet[0].Z - feet[2].Z) * View.Size), -MostTilt, MostTilt);
        Place = View.Place with { Y = (front + back) / 2 };

        Solve(Quaternion.Identity);
        Span<Vector3> goals = stackalloc Vector3[_legs.Length];
        for (var i = 0; i < _legs.Length; i++)
        {
            var toe = _joints[_legs[i].Toe].Place;
            goals[i] = toe with { Y = toe.Y + ((Under(toe) - Place.Y) / View.Size) };
        }
        var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -tilt);
        Solve(lean);
        for (var i = 0; i < _legs.Length; i++)
        {
            _legs[i].Reach(_joints, goals[i]);
        }
    }

    private void Solve(Quaternion lean)
    {
        // The hips are the first bone, and a parent comes before its children.
        _joints[0] = new(Vector3.Transform(_hips, lean), Quaternion.Normalize(lean * _turns[0]));
        for (var i = 1; i < _count; i++)
        {
            var parent = Model.Parents[i];
            var above = _joints[parent];
            _joints[i] = new(above.Place + Vector3.Transform(Model.Rests[i] - Model.Rests[parent], above.Turn), Quaternion.Normalize(above.Turn * _turns[i]));
        }
    }
}
