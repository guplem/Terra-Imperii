using System.Numerics;

namespace Terra.Play.Fights;

/// <summary>A movement of a fight. The names are those of the movements of the screen.</summary>
public enum FightMove : byte
{
    Ready,
    Run,
    StepFront,
    StepBack,
    StepLeft,
    StepRight,
    CutRight,
    CutLeft,
    CutDown,
    Thrust,
    Blocked,
    RaiseShield,
    HoldShield,
    LowerShield,
    ShieldHit,
    DodgeFront,
    DodgeBack,
    DodgeLeft,
    DodgeRight,
    LightWound,
    HeavyWound,
}

/// <summary>What a fighter does at one moment of the picture.</summary>
/// <param name="Move">The movement.</param>
/// <param name="Progress">How far it is, from 0 to 1, or null for a movement that repeats.</param>
/// <param name="Face">The side to look at, or null to look where the body goes. X is east and Y is south.</param>
/// <param name="Lean">The metres that the body goes to the front, so that the weapon meets the other person.</param>
/// <param name="Slip">The metres that a spear slides back through the hands, for the same reason.</param>
public readonly record struct FightPose(FightMove Move, float? Progress = null, Vector2? Face = null, float Lean = 0, float Slip = 0);
