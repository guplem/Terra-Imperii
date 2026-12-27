using System.Numerics;

namespace Terra.Game.People;

/// <summary>One animation: for each frame, the turn of each bone from its parent and the places of three bones.</summary>
internal sealed class Clip(string name, float seconds, bool loops, float stride, int frames)
{
    public string Name { get; } = name;

    /// <summary>What it shows, such as `Walk`. The versions of one movement have the same kind.</summary>
    public string Kind { get; init; } = name;

    /// <summary>The kind of person that moves in this way, or null for everybody. See <see cref="Manners"/>.</summary>
    public string? Who { get; init; }

    public float Seconds { get; } = seconds;

    public bool Loops { get; } = loops;

    /// <summary>The metres that one turn of a walk covers, for a body of the size of the model. 0 for the others.</summary>
    public float Stride { get; } = stride;

    public int Frames { get; } = frames;

    /// <summary>A movement of combat.</summary>
    public bool Fights { get; init; }

    /// <summary>The degrees that a shield turns in the hand, at the start and at the end.</summary>
    public (float From, float To) Grip { get; init; }

    /// <summary>From this moment, the right hand has an arrow. Above 1: never.</summary>
    public float Arrow { get; init; } = 2;

    /// <summary>From this moment, the right hand has the string of the bow.</summary>
    public float String { get; init; } = 2;

    /// <summary>The moment when a foot lands in a dodge. Above 1: never.</summary>
    public float Lands { get; init; } = 2;

    public Quaternion[] Turns { get; } = new Quaternion[frames * Bones.Count];

    /// <summary>Of <see cref="Bones.Movable"/>.</summary>
    public Vector3[] Places { get; } = new Vector3[frames * Bones.Movable.Length];
}

/// <summary>The bones of the one skeleton. The names and the order are those of the file.</summary>
internal static class Bones
{
    public const int Count = 29;

    /// <summary>The tool and the load are after these, and no skin follows them.</summary>
    public const int Skinned = 27;

    public const int Tool = 27;
    public const int Load = 28;
    public const int Hips = 0;
    public const int Spine = 1;
    public const int Chest = 2;
    public const int Neck = 3;
    public const int Head = 4;
    public const int LeftHand = 8;

    public const int LeftShoulder = 5;

    /// <summary>The left upper arm. The lower arm is the next one.</summary>
    public const int LeftArm = 6;

    public const int RightArm = 17;

    /// <summary>The fingers, their tips and the thumb come after each other.</summary>
    public const int LeftFingers = 9;

    public const int RightFingers = 20;

    public static readonly int[] Movable = [Hips, Tool, Load];
}

/// <summary>The hands that must close around a thing, because the animation does not know about it.</summary>
[Flags]
internal enum Grips
{
    None = 0,
    Right = 1,
    Left = 2,
}

/// <summary>The turns and the places of all the bones, for one person at one moment.</summary>
internal sealed class Pose
{
    public Quaternion[] Turns { get; } = new Quaternion[Bones.Count];

    public Vector3[] Places { get; } = new Vector3[Bones.Movable.Length];

    /// <summary>
    /// Reads a clip at a moment, from 0 to 1. The hands of `closed` hold a thing, with the fingers of the right hand of
    /// `grip`. This is a part of the clip, so a blend from another pose also blends the fingers.
    /// </summary>
    public void Read(Clip clip, float moment, Grips closed, Clip grip)
    {
        Read(clip, moment);
        for (var i = 0; i < 3 && closed != Grips.None; i++)
        {
            var turn = grip.Turns[Bones.RightFingers + i];
            if (closed.HasFlag(Grips.Right))
            {
                Turns[Bones.RightFingers + i] = turn;
            }
            if (closed.HasFlag(Grips.Left))
            {
                // The left hand is the mirror of the right one.
                Turns[Bones.LeftFingers + i] = new Quaternion(turn.X, -turn.Y, -turn.Z, turn.W);
            }
        }
    }

    /// <summary>Reads a clip at a moment, from 0 to 1.</summary>
    public void Read(Clip clip, float moment)
    {
        var spot = Math.Clamp(moment, 0, 1) * (clip.Frames - 1);
        var first = Math.Min((int)spot, clip.Frames - 2);
        var share = spot - first;
        var (a, b) = (first * Bones.Count, (first + 1) * Bones.Count);
        for (var i = 0; i < Bones.Count; i++)
        {
            Turns[i] = Quaternion.Lerp(clip.Turns[a + i], clip.Turns[b + i], share);
        }
        (a, b) = (first * Places.Length, (first + 1) * Places.Length);
        for (var i = 0; i < Places.Length; i++)
        {
            Places[i] = Vector3.Lerp(clip.Places[a + i], clip.Places[b + i], share);
        }
    }

    /// <summary>Takes the left arm of another clip, from the shoulder to the hand. A large shield needs it in each stand and walk.</summary>
    public void TakeLeftArm(Clip clip) => clip.Turns.AsSpan(Bones.LeftShoulder, Bones.LeftHand - Bones.LeftShoulder + 1).CopyTo(Turns.AsSpan(Bones.LeftShoulder));

    /// <summary>Moves this pose toward another one.</summary>
    public void Blend(Pose other, float share)
    {
        for (var i = 0; i < Bones.Count; i++)
        {
            Turns[i] = Quaternion.Lerp(Turns[i], other.Turns[i], share);
        }
        for (var i = 0; i < Places.Length; i++)
        {
            Places[i] = Vector3.Lerp(Places[i], other.Places[i], share);
        }
    }
}
