using System.Numerics;
using Terra.Play.Gaze;

namespace Terra.Game.People;

/// <summary>Where the head looks in an animation, on average: the head itself, the bend of the back, and the way to the work in the hands.</summary>
/// <param name="Head">The side and the height of the head, in radians.</param>
/// <param name="Bend">The height to which the chest looks. Below 0, the person bends down.</param>
/// <param name="ToWork">How far the head must turn to see the work, or zero for a movement with no work.</param>
internal readonly record struct ClipLook(Vector2 Head, float Bend, Vector2 ToWork);

/// <summary>
/// Measures each animation once. The numbers are the same during the whole movement, so the head keeps the swing of the
/// animation and does not follow each stroke of a tool.
/// </summary>
internal sealed class ClipLooks(Rig rig)
{
    /// <summary>From the joint of the head to the eyes, in the model.</summary>
    public static readonly Vector3 Eyes = new(0, 0.125f, 0.09f);

    private const int Moments = 12;

    // The head of the animation already bends to the work. This only corrects it.
    private const float MostToWork = 0.45f;
    private readonly Dictionary<Clip, ClipLook> _known = [];

    public ClipLook Of(Clip clip, bool isWork)
    {
        if (!_known.TryGetValue(clip, out var look))
        {
            _known[clip] = look = Measure(clip, isWork);
        }
        return look;
    }

    private ClipLook Measure(Clip clip, bool isWork)
    {
        var (pose, joints) = (new Pose(), new Joint[Bones.Count]);
        var floats = new float[Rig.FloatsForBones];
        var (head, bend, eyes, hands) = (Vector2.Zero, 0f, Vector3.Zero, Vector3.Zero);
        for (var i = 0; i < Moments; i++)
        {
            pose.Read(clip, i / (float)Moments);
            rig.Solve(pose, joints, floats);
            head += NeckTurn.LookOf(joints[Bones.Head].Turn) / Moments;
            bend += NeckTurn.LookOf(joints[Bones.Chest].Turn).Y / Moments;
            eyes += (joints[Bones.Head].Place + Vector3.Transform(Eyes, joints[Bones.Head].Turn)) / Moments;
            hands += (joints[Bones.LeftFingers].Place + joints[Bones.RightFingers].Place) / 2 / Moments;
        }
        if (!isWork)
        {
            return new(head, bend, Vector2.Zero);
        }
        var way = NeckTurn.To(hands - eyes, head, bend);
        return new(head, bend, way.Length() > MostToWork ? way * (MostToWork / way.Length()) : way);
    }
}
