using System.Numerics;
using Terra.Play.Work;

namespace Terra.Game.People;

/// <summary>A place and a turn, in the space of the body.</summary>
internal readonly record struct Joint(Vector3 Place, Quaternion Turn);

/// <summary>Finds where the bones are, and writes them as the rows that the shader reads.</summary>
internal sealed class Rig
{
    /// <summary>Three texels for each bone that moves skin: a matrix of 3 rows and 4 columns.</summary>
    public const int FloatsForBones = Bones.Skinned * 12;

    private readonly int[] _parents;
    private readonly Vector3[] _rests;
    private readonly Vector3[] _offsets;

    public Rig(int[] parents, Vector3[] rests)
    {
        (_parents, _rests) = (parents, rests);
        _offsets = [.. rests.Select((rest, i) => parents[i] < 0 ? rest : rest - rests[parents[i]])];
    }

    /// <summary>`joints` gets each bone, and `floats` the matrices of the skin.</summary>
    public void Solve(Pose pose, Span<Joint> joints, Span<float> floats)
    {
        joints[0] = new Joint(pose.Places[0], pose.Turns[0]);
        for (var i = 1; i < Bones.Count; i++)
        {
            var parent = joints[_parents[i]];
            var offset = i switch
            {
                Bones.Tool => pose.Places[1],
                Bones.Load => pose.Places[2],
                _ => _offsets[i],
            };
            joints[i] = new Joint(parent.Place + Vector3.Transform(offset, parent.Turn), parent.Turn * pose.Turns[i]);
        }
        for (var i = 0; i < Bones.Skinned; i++)
        {
            Write(joints[i], _rests[i], floats[(i * 12)..]);
        }
    }

    /// <summary>Writes the three rows of one bone. `rest` is its place in the rest pose.</summary>
    public static void Write(Joint joint, Vector3 rest, Span<float> floats)
    {
        var (place, turn) = joint;
        var move = place - Vector3.Transform(rest, turn);
        var x = Vector3.Transform(Vector3.UnitX, turn);
        var y = Vector3.Transform(Vector3.UnitY, turn);
        var z = Vector3.Transform(Vector3.UnitZ, turn);
        ReadOnlySpan<float> rows = [x.X, y.X, z.X, move.X, x.Y, y.Y, z.Y, move.Y, x.Z, y.Z, z.Z, move.Z];
        rows.CopyTo(floats);
    }

    /// <summary>Writes an upper arm that comes from another shoulder to the same elbow, or to one that is moved by `shift`.</summary>
    public void Reach(int arm, Vector3 shoulder, ReadOnlySpan<Joint> joints, Span<float> floats, Vector3 shift)
    {
        var move = OwnArm.Upper(_rests[arm], _rests[arm + 1], Quaternion.Normalize(joints[arm + 1].Turn), shoulder, joints[arm + 1].Place + shift);
        ReadOnlySpan<float> rows = [move.M11, move.M21, move.M31, move.M41, move.M12, move.M22, move.M32, move.M42, move.M13, move.M23, move.M33, move.M43];
        rows.CopyTo(floats[(arm * 12)..]);
    }
}
