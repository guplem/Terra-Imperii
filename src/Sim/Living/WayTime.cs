using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Paths;
using Terra.Sim.Terrain;

namespace Terra.Sim.Living;

/// <summary>How long a person walks. The plan of a day needs it before the first step.</summary>
internal static class WayTime
{
    /// <summary>The ticks of the way for this person with these hands, or null when there is no way.</summary>
    public static long? Ticks(World world, Ways ways, Entity person, Cell from, Cell to) =>
        ways.Distance(world, from, to) is var cost && cost == int.MaxValue
            ? null
            : (long)cost * Land.CellSize / CostMap.Flat / Body.Pace(world.Get<Citizen>(person), world.Get<Hands>(person), world.Now);
}
