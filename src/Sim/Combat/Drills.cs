using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Sim.Combat;

/// <summary>The practice in a training ground or a clearing. Nobody gets hurt, because people strike a post or use weapons of wood.</summary>
public static class Drills
{
    /// <summary>One drill. After it, the person looks for what is more important.</summary>
    internal const int Ticks = 200;

    /// <summary>A person with this level works for the city again. It needs about two days of practice.</summary>
    private const int Trained = 650;

    public static bool HasPlace(World world, Entity ground, Entity person) =>
        world.TryGet<Building>(ground, out var building) && building.Kind.Drill is { } drill && Storage.IsReady(world, ground)
        && Body.IsAdult(world.Get<Citizen>(person), world.Now)
        && (IsArmed(world, person, ground) || Storage.Held(world, ground, drill.With) > 0)
        && world.All<Doing>().Count(item => item.Entity != person && item.Component.Act.Deed == Deed.Train && item.Component.Act.Target == ground.Id) < drill.Places;

    /// <summary>The weapon in the hands is the one of the practice there. Nobody lays it down for it.</summary>
    public static bool IsFor(World world, Good weapon, Entity ground) =>
        weapon != Good.None && world.TryGet<Building>(ground, out var building) && building.Kind.Drill is { } drill && drill.With == weapon;

    /// <summary>The person has in the hands what the practice there needs.</summary>
    public static bool IsArmed(World world, Entity person, Entity ground) =>
        world.Get<Building>(ground).Kind.Drill is { } drill && (drill.With == Good.None || world.Get<Hands>(person).Weapon == drill.With);

    /// <summary>How many of our people have an arm of the practice there in the hands.</summary>
    public static int InUse(World world, Entity ground) => Ownership.All<Hands>(world, Ownership.Of(world, ground)).Count(item => IsFor(world, item.Component.Weapon, ground));

    /// <summary>The next step to the arm of the rack, or null for a person who needs none.</summary>
    internal static Act? Arm(World world, Ways ways, Entity person, Entity ground)
    {
        var with = world.TryGet<Building>(ground, out var building) ? building.Kind.Drill?.With ?? Good.None : Good.None;
        return with == Good.None || world.Get<Hands>(person).Load != Good.None || Storage.Held(world, ground, with) == 0 ? null
            : ErrandSteps.GoTo(world, ways, person, ground) ?? Act.Take(ground, with, 1);
    }

    /// <summary>The automatic plan still sends this person to a drill.</summary>
    internal static bool Wants(World world, Entity person) => Fighting.Level(world, person) < Trained;
}
