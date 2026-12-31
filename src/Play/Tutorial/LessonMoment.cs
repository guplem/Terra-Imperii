using Terra.Play.Cities;
using Terra.Play.Fights;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Living;

namespace Terra.Play.Tutorial;

/// <summary>What the lessons know of this moment.</summary>
/// <param name="World">What the player sees of the world.</param>
/// <param name="Whole">The whole world, for the questions about neighbors.</param>
/// <param name="Selected">The numbers of the selected things.</param>
public sealed record LessonMoment(World World, World Whole, IReadOnlyList<int> Selected)
{
    /// <summary>The player moved the camera.</summary>
    public bool HasMoved { get; init; }

    /// <summary>The player stopped the time.</summary>
    public bool IsPaused { get; init; }

    public bool IsChestOpen { get; init; }

    /// <summary>The window of a deal is open.</summary>
    public bool IsDealOpen { get; init; }

    /// <summary>The player is inside a person.</summary>
    public bool IsLeading { get; init; }

    /// <summary>The player walked with this person.</summary>
    public bool HasWalked { get; init; }

    /// <summary>No page and no menu lies where the lesson stands.</summary>
    public bool HasRoom { get; init; } = true;

    /// <summary>A test says it here. In the game, nobody does, and the world says it.</summary>
    internal bool? Enemies { get; init; }

    /// <summary>Soldiers of another city come, or somebody of ours sees an open enemy.</summary>
    internal bool HasEnemies => Enemies ?? AreEnemiesNear(World);

    /// <summary>The health of somebody falls from hunger or cold.</summary>
    public bool HasNeed => World.Ours<Needs>().Any(item => item.Component.Food == 0 || item.Component.Warmth == 0);

    private static bool AreEnemiesNear(World world) => world.All<Raid>().Any(item => item.Component is { Victim: Ownership.FirstCity, Stage: RaidStage.March })
        || (Foes.AreThere(world) && world.All<Citizen>().Any(item => Foes.IsFoe(world, item.Entity.Id)));

    /// <summary>The ready buildings of the city.</summary>
    internal IEnumerable<Entity> Places => World.Ours<Building>().Select(item => item.Entity).Where(entity => Storage.IsReady(World, entity));
}
