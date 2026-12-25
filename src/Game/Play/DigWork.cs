using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>People dig a canal with a pick. In the rules it is the work of a site, as for a house.</summary>
internal static class DigWork
{
    /// <summary>The deed that the player sees and hears.</summary>
    public static Deed Seen(SimWorld world, Act act) =>
        act.Deed is Deed.Build or Deed.Demolish && world.TryGet<Building>(new(act.Target), out var building) && building.Role == Role.Canal
            ? Deed.Dig
            : act.Deed;
}
