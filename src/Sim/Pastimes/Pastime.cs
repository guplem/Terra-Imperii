using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Moods;

namespace Terra.Sim.Pastimes;

/// <summary>
/// One thing that free people do at a kind of building. The row of the building says how many can do it there and what it gives:
/// <see cref="BuildingKind.Guests"/>. Without that, people meet beside the building.
/// </summary>
/// <param name="at">The role of the building.</param>
/// <param name="deed">What the body does there.</param>
/// <param name="weight">How often a free person chooses it, compared with the others.</param>
public sealed class Pastime(Role at, Deed deed, int weight)
{
    public Role At => at;

    public Deed Deed => deed;

    public int Weight => weight;

    /// <summary>The reason of the mood after a visit, or null when it gives no joy.</summary>
    public MoodCause? Cause { get; init; }

    /// <summary>The same reason when the place is far from home.</summary>
    public MoodCause? FarCause { get; init; }
}

/// <summary>
/// Where people go when they are free. A people with a place of its own, such as a theater or a bath, gives an own list
/// in its file of <c>Civilizations/Peoples</c>, with the movement and the places in the model.
/// </summary>
public static class PastimeKinds
{
    public static IReadOnlyList<Pastime> Shared { get; } =
    [
        new(Role.Market, Deed.Browse, 4) { Cause = MoodCause.Market, FarCause = MoodCause.MarketFar },
        new(Role.Temple, Deed.Pray, 3) { Cause = MoodCause.Temple, FarCause = MoodCause.TempleFar },
        new(Role.Water, Deed.Talk, 2),
    ];

    public static IReadOnlyList<Pastime> Of(Civilization civilization) => PeopleKinds.Of(civilization).Pastimes;

    /// <summary>What these people do inside this building, or null when nobody visits it.</summary>
    public static Pastime? In(Civilization civilization, BuildingKind kind)
    {
        if (kind.Guests is null)
        {
            return null;
        }
        foreach (var pastime in Of(civilization))
        {
            if (pastime.At == kind.Role)
            {
                return pastime;
            }
        }
        return null;
    }
}
