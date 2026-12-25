using Terra.Sim.Core;
using Terra.Sim.Swimming;

namespace Terra.Play.Work;

/// <summary>Who swims in the picture. The rules decide it, because the picture can be at another place.</summary>
public static class Swimmer
{
    /// <summary>The body in the picture lies in the water.</summary>
    /// <param name="world">The world.</param>
    /// <param name="person">The person.</param>
    /// <param name="led">The place of a body that the player leads, or null. It is some ticks before the rules.</param>
    /// <param name="isOnDeck">
    /// The picture has the body on a bridge that people build or take down. In the rules, a builder stands on the bank, and
    /// this bridge has no floor yet.
    /// </param>
    public static bool Is(World world, Entity person, Position? led, bool isOnDeck) =>
        !isOnDeck && SwimRules.IsInDeepWater(world, led ?? world.Get<Position>(person));
}
