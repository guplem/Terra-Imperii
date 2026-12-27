using System.Numerics;
using Terra.Play.Gaze;

namespace Terra.Game.People;

/// <summary>Where one person looks. <see cref="Crowd"/> says who is near.</summary>
internal sealed partial class Person
{
    // The neck and the head of the animation, with no look. The next blend must begin with them, or the look would count twice.
    private (Quaternion Neck, Quaternion Head) _straight = (Quaternion.Identity, Quaternion.Identity);

    public Attention Attention { get; }

    public NeckTurn Neck { get; } = new();

    /// <summary>The movement leaves the head free. A person who sleeps, fights, eats, lifts or has a load beside the head keeps the head of the animation.</summary>
    public bool IsHeadFree => !_clip.Fights && !(OnShoulder && _to.Load != Load.None)
        && (_to.IsAtWork || _to.Move is Move.Idle or Move.IdleFold or Move.Walk or Move.Pull or Move.HoldPoles or Move.Lead or Move.HoldRope or Move.Talk or Move.Sit);

    /// <summary>The middle between the eyes, in metres, from the last picture.</summary>
    public Vector3 Eyes => Place + new Vector3(0, ((Joints[Bones.Head].Place is { Y: > 0 } head ? head.Y : 1.43f) + ClipLooks.Eyes.Y) * Scale, 0);

    /// <summary>Turns the eyes and the head on, to a place in the world, or to the work, or back to the animation.</summary>
    public void Look(Vector3? place, ClipLooks looks, float seconds)
    {
        if (Level.Now < 0)
        {
            Neck.Rest();
            return;
        }
        var wanted = Vector2.Zero;
        if (IsHeadFree)
        {
            var look = looks.Of(_clip, _to.IsAtWork);
            wanted = place is { } point
                ? NeckTurn.To(Vector3.Transform(point - Eyes, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Turn)), look.Head, look.Bend)
                : look.ToWork;
        }
        if (wanted != Vector2.Zero || Neck.IsTurned)
        {
            Neck.Follow(wanted, seconds);
        }
    }

    private void TurnHead()
    {
        _straight = (Pose.Turns[Bones.Neck], Pose.Turns[Bones.Head]);
        if (Neck.IsTurned)
        {
            var chest = Quaternion.Normalize(Pose.Turns[Bones.Hips] * Pose.Turns[Bones.Spine] * Pose.Turns[Bones.Chest]);
            (Pose.Turns[Bones.Neck], Pose.Turns[Bones.Head]) = Neck.Turned(chest, Quaternion.Normalize(_straight.Neck), Quaternion.Normalize(_straight.Head));
        }
    }
}
