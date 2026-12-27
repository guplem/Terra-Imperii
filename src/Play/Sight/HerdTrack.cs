using Terra.Sim.Core;
using Terra.Sim.Herding;

namespace Terra.Play.Sight;

/// <summary>What the city remembers of a wild herd that nobody sees now. Only the world of the screen has it.</summary>
/// <param name="Count">The animals at the last look.</param>
/// <param name="Spare">Those that hunters would take.</param>
/// <param name="Home">The place where they live.</param>
public sealed record HerdTrack(HerdType Type, int Count, int Spare, Position Home)
{
    public static HerdTrack Of(WildHerd herd) => new(herd.Type, Herds.Count(herd), Herds.Spare(herd), herd.Home);
}
