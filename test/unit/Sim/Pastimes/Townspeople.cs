using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Moods;
using Terra.Sim.Pastimes;

namespace Terra.Sim.Tests.Pastimes;

internal static class Townspeople
{
    /// <summary>The person was there a moment ago, near home. The temple was a small one.</summary>
    public static void Remembers(this SmallTown town, Entity person, MoodCause cause, int metres = 20) =>
        Joys.Remember(town.World, person, new(cause, town.World.Now, metres, cause == MoodCause.Market ? 10 : 15));

    public static Deed? Does(this SmallTown town, Entity person) => town.World.TryGet<Doing>(person, out var doing) ? doing.Act.Deed : null;
}
