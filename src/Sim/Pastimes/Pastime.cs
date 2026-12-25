using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Moods;

namespace Terra.Sim.Pastimes;

/// <summary>One thing that free people do at a kind of building. The screen has a place in the model for each visitor.</summary>
/// <param name="At">The role of the building.</param>
/// <param name="Deed">What the body does there.</param>
/// <param name="Weight">How often a free person chooses it, compared with the others.</param>
public sealed record Pastime(Role At, Deed Deed, int Weight)
{
    /// <summary>The most visitors at one time. The model has the same number of places. 0 means that people meet beside the building.</summary>
    public int Places { get; init; }

    /// <summary>The first places are for people who show something to the others, such as the sellers behind the stalls.</summary>
    public int Hosts { get; init; }

    /// <summary>What a visit adds to the mood, at most.</summary>
    public int Joy { get; init; }

    /// <summary>The reason of the mood after a visit.</summary>
    public MoodCause Cause { get; init; }

    /// <summary>The same reason when the place is far from home.</summary>
    public MoodCause FarCause { get; init; }
}

/// <summary>
/// Where people go when they are free. A people with a place of its own, such as a theater or a bath, gives an own list
/// in its file of <c>Civilizations/Peoples</c>, with the movement and the places in the model.
/// </summary>
public static class PastimeKinds
{
    public static IReadOnlyList<Pastime> Shared { get; } =
    [
        new(Role.Market, Deed.Browse, 4) { Places = 12, Hosts = 4, Joy = 10, Cause = MoodCause.Market, FarCause = MoodCause.MarketFar },
        new(Role.Temple, Deed.Pray, 3) { Places = 9, Joy = 15, Cause = MoodCause.Temple, FarCause = MoodCause.TempleFar },
        new(Role.Water, Deed.Talk, 2),
    ];

    public static IReadOnlyList<Pastime> Of(Civilization civilization) => PeopleKinds.Of(civilization).Pastimes;

    /// <summary>What visitors do inside this building, or null when nobody visits it.</summary>
    public static Pastime? In(Civilization civilization, Role role)
    {
        foreach (var pastime in Of(civilization))
        {
            if (pastime.At == role && pastime.Places > 0)
            {
                return pastime;
            }
        }
        return null;
    }
}
