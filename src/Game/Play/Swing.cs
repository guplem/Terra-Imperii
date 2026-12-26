using Godot;
using Terra.Game.People;
using Terra.Play.Hearing;
using Terra.Sim.Actions;

namespace Terra.Game.Play;

/// <summary>One hit of a tool.</summary>
/// <param name="Person">The number of the person.</param>
/// <param name="Motion">The work.</param>
/// <param name="Edge">Where the edge of the tool meets the wood or the stone.</param>
/// <param name="Direction">The side of the front of the person.</param>
internal readonly record struct Blow(int Person, Move Motion, Vector3 Edge, float Direction);

/// <summary>The rhythm of a work, for the arm and for the sound. In each animation, the hit is at the end of the stroke.</summary>
internal static class Swing
{
    /// <summary>The seconds of one stroke, or 0 for a motion with no hit.</summary>
    public static float Seconds(Move motion) => motion switch
    {
        Move.Chop => 1.5f,
        Move.DigStone => 1.68f,
        Move.Shovel => 2.4f,
        Move.Hammer => 0.84f,
        _ => 0,
    };

    /// <summary>The seconds of one turn of a motion that has a sound, with a hit or not. The others go at their own time.</summary>
    public static float Cycle(Move motion) => motion switch
    {
        Move.Harvest => 2.4f,
        Move.Sow => 2.2f,
        Move.Gather => 2.8f,
        Move.Knead => 1.5f,
        Move.DrawWater => 1.9f,
        _ => Seconds(motion),
    };

    /// <summary>
    /// How far the motion of a short action is, in seconds of the motion, or null when the motion goes at its own time. A
    /// practiced farmer needs less time for a plot than one throw takes. So the motion goes faster and ends its turns with
    /// the action. If not, the hand would never open, and nobody would hear the seeds.
    /// </summary>
    public static float? InAction(Move motion, Doing? doing, double tick, float offset) =>
        motion is Move.Sow or Move.Harvest or Move.Gather && doing is { Until: > 0 }
            ? (float)WholeTurns.At(tick - doing.Since, doing.Until - doing.Since, Cycle(motion) * Terra.Sim.Core.World.TicksPerSecond, offset) * Cycle(motion)
            : null;

    /// <summary>How far down the eyes look to see the hands at this work, in radians.</summary>
    public static float Tilt(Move motion) => motion switch
    {
        Move.Harvest or Move.Gather or Move.DigStone or Move.Shovel => 0.72f,
        Move.Hoe or Move.Sow or Move.Hammer or Move.Knead => 0.45f,
        _ => 0.3f,
    };
}
