using Terra.Sim.Buildings;
using Terra.Sim.Goods;

namespace Terra.Play.Words;

/// <summary>One goal: a number of ready buildings, or the wood for the winter.</summary>
/// <param name="Name">The key of the texts is <c>goal.</c> and this name.</param>
/// <param name="Count">How many ready buildings of these roles.</param>
/// <param name="Roles">Any of them counts. It is empty for the goal of the wood.</param>
public sealed record Goal(string Name, int Count, params Role[] Roles)
{
    /// <summary>The roles that its own text names.</summary>
    public IReadOnlyList<Role> Names { get; init; } = Roles;

    /// <summary>The buildings of this city for these roles, the simplest first. Each one counts.</summary>
    public IReadOnlyList<BuildingType> Types { get; init; } = [];

    /// <summary>Only buildings of this stage or a later one count. A shrine is no answer to a wish for a rich life.</summary>
    public int LeastStage { get; init; }

    /// <summary>Its own text names a role that these people lack, so a general one takes its place.</summary>
    public bool IsGeneral { get; init; }

    /// <summary>Only buildings with this good in their price count, such as a house of brick.</summary>
    public Good MadeOf { get; init; }

    /// <summary>The goal is the first piece of this good, and not a building.</summary>
    public Good Makes { get; init; }
}
