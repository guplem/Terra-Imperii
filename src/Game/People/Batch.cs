using System.Numerics;
using Godot;
using Terra.Game.Lamps;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Many copies of one mesh, with new places in each picture.</summary>
internal sealed class Batch
{
    private const int Floats = 16;
    private readonly MultiMesh _many;
    private readonly MultiMeshInstance3D _node;
    private float[] _values = new float[32 * Floats];
    private Vector3 _low;
    private Vector3 _high;
    private int _count;

    public Batch(Node parent, Mesh mesh, Material material, GeometryInstance3D.ShadowCastingSetting shadow = GeometryInstance3D.ShadowCastingSetting.On)
    {
        _many = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh };
        _node = new MultiMeshInstance3D { Multimesh = _many, MaterialOverride = material, CastShadow = shadow, Visible = false, Layers = 1 | RoomLights.Layer };
        parent.AddChild(_node);
    }

    public void Clear() => (_count, _low, _high) = (0, new Vector3(float.MaxValue), new Vector3(float.MinValue));

    /// <summary>`size` is the width, the height and the depth. The last numbers go to the shader.</summary>
    public void Add(Vector3 place, System.Numerics.Quaternion turn, Vector3 size, float first = 0, float second = 0, float third = 0, float fourth = 0)
    {
        if ((_count + 1) * Floats > _values.Length)
        {
            Array.Resize(ref _values, _values.Length * 2);
        }
        var x = Vector3.Transform(Vector3.UnitX, turn) * size.X;
        var y = Vector3.Transform(Vector3.UnitY, turn) * size.Y;
        var z = Vector3.Transform(Vector3.UnitZ, turn) * size.Z;
        ReadOnlySpan<float> one = [x.X, y.X, z.X, place.X, x.Y, y.Y, z.Y, place.Y, x.Z, y.Z, z.Z, place.Z, first, second, third, fourth];
        one.CopyTo(_values.AsSpan(_count * Floats));
        _low = Vector3.Min(_low, place);
        _high = Vector3.Max(_high, place);
        _count++;
    }

    public void Send()
    {
        _node.Visible = _count > 0;
        if (_count == 0)
        {
            return;
        }
        if (_many.InstanceCount != _values.Length / Floats)
        {
            _many.InstanceCount = _values.Length / Floats;
        }
        RenderingServer.MultimeshSetBuffer(_many.GetRid(), _values);
        _many.VisibleInstanceCount = _count;

        // A box around the people only. A box around the map would spoil the shadows.
        var room = new Vector3(2.2f);
        var (low, size) = (_low - room, _high - _low + (room * 2));
        _node.CustomAabb = new Aabb(low.X, low.Y, low.Z, size.X, size.Y, size.Z);
    }
}
