using System.Numerics;

namespace Terra.Play.Build;

/// <summary>
/// The plan of a bridge has the hands and the shoulder of a person of the usual size. A smaller person comes nearer and
/// holds the thing lower, so that it lies in the hands.
/// </summary>
internal static class DeckHold
{
    // The hands of the plan are so far before the body.
    private const float Arm = 0.4f;

    // A thing that lies on the load stays there until somebody lifts it, and the top of a pile that stands is far over the hands.
    private const float Lifted = 0.35f;
    private const float Up = 0.9f;
    private const float Over = 1.5f;
    private const float High = 2;

    /// <summary>The way that the feet go nearer to the thing in both hands.</summary>
    public static Vector2 Nearer(DeckBody body, float size) => body is { Hands: DeckHands.Hold, Face: { } face } ? face * Arm * (1 - size) : default;

    /// <summary>The place of the thing in the hands of this person. An end that is not in the hands stays.</summary>
    public static DeckPose Lower(DeckPose pose, float size) => pose with { Tail = Lower(pose.Tail, size), Front = Lower(pose.Front, size) };

    private static Vector3 Lower(Vector3 end, float size)
    {
        var part = Soft((end.Y - Lifted) / (Up - Lifted)) * (1 - Soft((end.Y - Over) / (High - Over)));
        return end with { Y = end.Y * (1 - ((1 - size) * part)) };
    }

    private static float Soft(float share) => Math.Clamp(share, 0, 1) is var x ? x * x * (3 - (2 * x)) : 0;
}
