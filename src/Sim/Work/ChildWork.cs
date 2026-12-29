using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;

namespace Terra.Sim.Work;

/// <summary>How the children help. They bring small things for the own home, and most of the time they play.</summary>
internal static class ChildWork
{
    /// <summary>A child walks slowly, so it goes only so far from home, in millimetres.</summary>
    public const int Range = 80_000;
    private const int HelperAge = 8;

    /// <summary>A child of this age helps now and then. The others play.</summary>
    public static bool Helps(World world, Citizen citizen) => Body.IsAdult(citizen, world.Now)
        || (Body.Age(citizen, world.Now) >= HelperAge && world.Random.Next(3) == 0);
}
