using Terra.Game.People;
using Terra.Play.Civilizations;
using Terra.Play.Fights;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>What a fighter shows: the shield and the movement. <see cref="Motions"/> has the same for each work.</summary>
internal static class Held
{
    public static LeftHand LeftOf(SimWorld world, Entity person, Hands hands) =>
        !hands.HasShield ? LeftHand.None
        : CivilizationKinds.Filled(Culture.OfThing(world, person)).Clothes == Clothes.Roman ? LeftHand.LargeShield
        : LeftHand.SmallShield;

    /// <summary>The movements of a fight have the same names in both lists. A test compares them.</summary>
    public static Move MotionOf(FightMove move) => move <= FightMove.StepRight
        ? move switch { FightMove.Ready => Move.Ready, FightMove.Run => Move.Run, _ => Move.StepFront + (move - FightMove.StepFront) }
        : Move.CutRight + (move - FightMove.CutRight);
}
