using System.Numerics;

namespace Terra.Play.Gaze;

/// <summary>
/// Turns the eyes and the head softly to a side, on top of the animation. The eyes go first, and the head follows. All
/// numbers are radians: a side of more than 0 is to the left hand, and a height of more than 0 is up. The front is +Z.
/// </summary>
public sealed class NeckTurn
{
    /// <summary>The farthest that a head turns from the front of the body. A neck can do 80 degrees, but it looks calm only before that.</summary>
    public const float MostSide = 0.96f;

    /// <summary>The farthest that a head goes up or down from the back.</summary>
    public const float MostHeight = 0.62f;

    /// <summary>The farthest that the eyes turn in the head.</summary>
    public const float MostEyes = 0.42f;

    // A spring with no swing: it starts softly, and it comes to its place in about half a second.
    private const float HeadSpeed = 9;
    private const float EyeSpeed = 26;
    private const float LongestStep = 0.02f;

    // The part of the way that the head takes. The eyes do the rest, as in life.
    private const float HeadShare = 0.85f;
    private const float NeckShare = 0.45f;

    private Vector2 _head;
    private Vector2 _headWay;
    private Vector2 _eyes;
    private Vector2 _eyeWay;

    /// <summary>How far the head turns from the pose of the animation: the side and the height.</summary>
    public Vector2 Head => _head;

    /// <summary>How far the eyes turn in the head.</summary>
    public Vector2 Eyes => _eyes;

    /// <summary>The head or the eyes are not where the animation has them.</summary>
    public bool IsTurned => _head.LengthSquared() + _eyes.LengthSquared() > 1e-7f;

    /// <summary>`wanted` is how far the look must go from the one of the animation. Zero is the animation itself.</summary>
    public void Follow(Vector2 wanted, float seconds)
    {
        // A slow picture has a long step, and a spring needs short ones.
        for (var left = MathF.Min(seconds, 0.25f); left > 0; left -= LongestStep)
        {
            var step = MathF.Min(left, LongestStep);
            Pull(ref _head, ref _headWay, wanted * HeadShare, HeadSpeed, step);
            Pull(ref _eyes, ref _eyeWay, Within(wanted - _head), EyeSpeed, step);
        }
    }

    /// <summary>The person was out of the picture, so nobody sees the change.</summary>
    public void Rest() => (_head, _headWay, _eyes, _eyeWay) = (default, default, default, default);

    /// <summary>
    /// The way from the look of the animation to a point, as far as a neck can turn. `look` is the side and the height of
    /// the head in the animation, and `bend` is the height of the chest: a person who bends down cannot look far up.
    /// </summary>
    public static Vector2 To(Vector3 point, Vector2 look, float bend)
    {
        var side = Math.Clamp(MathF.Atan2(point.X, point.Z), -MostSide, MostSide);
        var height = Math.Clamp(MathF.Atan2(point.Y, new Vector2(point.X, point.Z).Length()), bend - MostHeight, bend + MostHeight);
        return new Vector2(side, height) - look;
    }

    /// <summary>The side and the height of the front of a part of the body.</summary>
    public static Vector2 LookOf(Quaternion turn)
    {
        var front = Vector3.Transform(Vector3.UnitZ, turn);
        return new(MathF.Atan2(front.X, front.Z), MathF.Asin(Math.Clamp(front.Y, -1, 1)));
    }

    /// <summary>
    /// The turns of the neck and the head with the look, each one from its parent. The neck takes a part, so no fold shows
    /// at the throat. A lean of the head to a shoulder stays.
    /// </summary>
    public (Quaternion Neck, Quaternion Head) Turned(Quaternion chest, Quaternion neck, Quaternion head)
    {
        var (straightNeck, straightHead) = (chest * neck, chest * neck * head);
        var from = LookOf(straightHead).X;
        var extra = Quaternion.CreateFromAxisAngle(Vector3.UnitY, from + _head.X)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -_head.Y)
            * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -from);
        var newNeck = Quaternion.Slerp(Quaternion.Identity, extra, NeckShare) * straightNeck;
        return (Quaternion.Conjugate(chest) * newNeck, Quaternion.Conjugate(newNeck) * extra * straightHead);
    }

    private static Vector2 Within(Vector2 way) => way.Length() > MostEyes ? way * (MostEyes / way.Length()) : way;

    private static void Pull(ref Vector2 place, ref Vector2 way, Vector2 goal, float speed, float step)
    {
        // The exact answer of the spring, so it is the same at each number of pictures in a second.
        var far = place - goal;
        var push = (way + (far * speed)) * step;
        var part = MathF.Exp(-speed * step);
        place = goal + ((far + push) * part);
        way = (way - (push * speed)) * part;
    }
}
