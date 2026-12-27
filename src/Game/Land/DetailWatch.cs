using System.Runtime.InteropServices;
using Godot;
using Terra.Game.Shell;
using Terra.Play.Details;
using Terra.Play.Loading;
using Vector4 = System.Numerics.Vector4;

namespace Terra.Game.Land;

/// <summary>
/// Looks at all groups of copies in each picture, after the camera moved. One node for all of them is much cheaper
/// than one call of Godot for each group.
/// </summary>
/// <param name="light">The direction from the ground to the sun or the moon, and the distance from the camera that has shadows.</param>
/// <param name="ground">No shadow goes on below it.</param>
internal sealed partial class DetailWatch(Func<(Vector3 To, float Reach)> light, LowGround ground) : Node
{
    private static readonly StringName Clock = "change_clock";
    private static readonly StringName NearLook = "near_look";

    // Each group, and how far the eye must go in all until somebody must look at it again. Most of the 10,000 groups are far
    // away and show nothing, and this list alone is quick to read.
    private readonly List<(DetailCopies Copies, double Wake)> _all = [];
    private Vector3 _eye;
    private double _way;
    private float _now;
    private float _reach;

    public DetailWatch()
        : this(() => (Vector3.Up, 0), null!)
    {
    }

    // After the camera moved and the sun has its place.
    public override void _Ready() => ProcessPriority = 100;

    public void Add(DetailCopies copies) => _all.Add((copies, 0));

    public void Remove(DetailCopies copies) => _all.RemoveAt(_all.FindIndex(one => one.Copies == copies));

    /// <summary>The first look at all groups. It makes the copies that the camera sees, so it takes long.</summary>
    public IEnumerable<WorkStep> Begin()
    {
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            yield break;
        }
        foreach (var (copies, _) in _all.ToArray())
        {
            // The camera can move between two steps.
            var eye = camera.GlobalPosition;
            copies.Follow(new(eye.X, eye.Y, eye.Z), _now, Picture.Details.PlantReach, SpaceOf(camera));
            yield return LoadingBar.City;
        }
    }

    public override void _Process(double delta)
    {
        _now += (float)delta;
        RenderingServer.GlobalShaderParameterSet(Clock, _now);
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var (eye, reach) = (camera.GlobalPosition, Picture.Details.PlantReach);
        var isOther = reach != _reach;
        if (isOther)
        {
            _reach = reach;
            RenderingServer.GlobalShaderParameterSet(NearLook, NearLeaves.LookAt(reach));
        }
        (_way, _eye) = (_way + _eye.DistanceTo(eye), eye);
        var space = SpaceOf(camera);
        foreach (ref var one in CollectionsMarshal.AsSpan(_all))
        {
            if (_way >= one.Wake || isOther)
            {
                one.Wake = _way + one.Copies.Follow(new(eye.X, eye.Y, eye.Z), _now, reach, space);
            }
        }
    }

    private ViewSpace SpaceOf(Camera3D camera)
    {
        var (toLight, dark) = light();
        var (ahead, eye) = (-camera.GlobalBasis.Z, camera.GlobalPosition);
        var low = ground.Near(eye.X, eye.Z, dark * Corner(camera));
        return new(
            [.. camera.GetFrustum().Select(plane => Side(plane.Normal, plane.D))],
            [Side(ahead, ahead.Dot(eye) + dark), Side(Vector3.Down, -low)],
            new(toLight.X, toLight.Y, toLight.Z));
    }

    // A corner of the picture is this much farther away than its middle.
    private static float Corner(Camera3D camera)
    {
        var size = camera.GetViewport().GetVisibleRect().Size;
        var up = Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2);
        return new Vector3(1, up, up * size.X / Mathf.Max(size.Y, 1)).Length();
    }

    private static Vector4 Side(Vector3 way, float distance) => new(way.X, way.Y, way.Z, distance);
}
