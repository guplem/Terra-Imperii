using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Work;

namespace Terra.Sim.Homes;

/// <summary>
/// The rest of a tree that a family cut for its own home. It is a component of the pile. For some time only this family
/// takes these logs, so that nobody else runs for them while the first load is on the way.
/// </summary>
/// <param name="Home">The number of the home.</param>
/// <param name="Why">Why the family cut the tree.</param>
/// <param name="Since">The tick when the tree lay on the ground.</param>
public sealed record OwnLogs(int Home, OwnReason Why, long Since)
{
    /// <summary>After this time, they are for everybody, as each other pile.</summary>
    internal const int Lasts = Calendar.TicksPerDay / 2;

    internal static bool IsKept(World world, Entity pile) =>
        world.TryGet<OwnLogs>(pile, out var own) && world.Now - own.Since < Lasts && world.Has<Household>(new(own.Home)) && world.Has<Pile>(pile);
}
