using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;

namespace Terra.Sim.Combat;

/// <summary>The training ground. Its people practice with weapons of wood, so nobody gets hurt.</summary>
public static class Drills
{
    /// <summary>The people who can practice at the same time.</summary>
    public const int Places = 8;

    /// <summary>One drill. After it, the person looks for what is more important.</summary>
    internal const int Ticks = 200;

    /// <summary>A person with this level works for the city again. It needs about two days of practice.</summary>
    private const int Trained = 650;

    public static bool HasPlace(World world, Entity ground, Entity person) =>
        world.TryGet<Building>(ground, out var building) && building.Role == Role.Training && Storage.IsReady(world, ground)
        && Body.IsAdult(world.Get<Citizen>(person), world.Now)
        && world.All<Doing>().Count(item => item.Entity != person && item.Component.Act.Deed == Deed.Train && item.Component.Act.Target == ground.Id) < Places;

    /// <summary>The automatic plan still sends this person to a drill.</summary>
    internal static bool Wants(World world, Entity person) => Fighting.Level(world, person) < Trained;
}
