using Terra.Game.People;
using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>People dig a canal with a spade. In the rules it is the work of a site, as for a house.</summary>
internal static class DigWork
{
    /// <summary>The deed that the player sees and hears.</summary>
    public static Deed Seen(SimWorld world, Act act) =>
        act.Deed is Deed.Build or Deed.Demolish && world.TryGet<Building>(new(act.Target), out var building) && building.Role == Role.Canal
            ? Deed.Dig
            : act.Deed;

    /// <summary>
    /// What the body does. A canal is earth, and clay is soft: a spade lifts it, and without a spade the hands do. All other digging breaks rock.
    /// </summary>
    public static Move MotionOf(SimWorld world, Entity person, Act act) =>
        Seen(world, act) is var deed && deed == Deed.Dig && IsSoft(world, act)
            ? Motions.HasNo(world, person.Id, ToolUse.Spade) ? Move.Gather : Move.Shovel
            : Motions.Of(deed, Motions.HasNo(world, person.Id, ToolUse.Axe));

    /// <summary>The pick of a quarry has no place here.</summary>
    public static bool IsSoft(SimWorld world, Act act) => act.Deed != Deed.Dig
        || (world.TryGet<Building>(new(act.Target), out var building) && building.Kind.Tool == ToolUse.Spade);
}
