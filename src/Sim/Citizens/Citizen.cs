using Terra.Sim.Core;

namespace Terra.Sim.Citizens;

public enum Sex : byte
{
    Female,
    Male,
}

/// <summary>A person. The entity also has a <see cref="Position"/>, <see cref="Hands"/> and <see cref="Skills"/>.</summary>
/// <param name="Sex">The sex.</param>
/// <param name="Born">The tick of the birth. It is below 0 for a person older than the game.</param>
/// <param name="Strength">From 0 to 100, for an adult in the best years. 50 is normal.</param>
/// <param name="Speed">From 0 to 100. 50 is normal.</param>
/// <param name="Fitness">From 0 to 100. 50 is normal.</param>
public sealed record Citizen(Sex Sex, long Born, int Strength, int Speed, int Fitness);

/// <summary>What a body can do. Age changes each part of it.</summary>
public static class Body
{
    public const int AdultAge = 14;

    /// <summary>
    /// A child grows this many times faster than an adult. Else a player waits nine hours for each new adult.
    /// </summary>
    private const int ChildPace = 3;

    /// <summary>The ticks from the birth to the first day as an adult: about three hours at normal speed.</summary>
    public const int Adulthood = AdultAge * Calendar.TicksPerAge / ChildPace;

    /// <summary>The age in years of the body. They are not the years of the calendar: see <see cref="Calendar.TicksPerAge"/>.</summary>
    public static int Age(Citizen citizen, long now)
    {
        var lived = now - citizen.Born;
        return lived < Adulthood
            ? (int)(lived * ChildPace / Calendar.TicksPerAge)
            : AdultAge + (int)((lived - Adulthood) / Calendar.TicksPerAge);
    }

    /// <summary>The tick of the birth of a person who has a birthday now.</summary>
    public static long BornFor(int age, long now) =>
        now - (Math.Min(age, AdultAge) * (long)Calendar.TicksPerAge / ChildPace) - (Math.Max(0, age - AdultAge) * (long)Calendar.TicksPerAge);

    /// <summary>The ticks of one year of the body at this age.</summary>
    public static int YearAt(int age) => age < AdultAge ? Calendar.TicksPerAge / ChildPace : Calendar.TicksPerAge;

    public static bool IsAdult(Citizen citizen, long now) => Age(citizen, now) >= AdultAge;

    /// <summary>The heaviest load, in kilograms.</summary>
    public static int MostWeight(Citizen citizen, long now) =>
        (15 + (citizen.Strength * 3 / 5)) * Vigor(citizen, now) / 100;

    /// <summary>The steps of a normal adult with empty hands in a tick, in millimetres.</summary>
    internal const int UsualPace = 230;

    /// <summary>The steps of a tick on flat ground, in millimetres. A full load takes 40% away. The basket has its own weight.</summary>
    public static int Pace(Citizen citizen, Hands hands, long now, int basket = 0)
    {
        var free = (140 + (citizen.Speed * 9 / 5)) * (100 + Vigor(citizen, now)) / 200;
        var share = Math.Min(100, (hands.Weight + basket) * 100 / Math.Max(1, MostWeight(citizen, now)));
        return free * (100 - (share * 2 / 5)) / 100;
    }

    /// <summary>The work of a tick. A normal adult with no practice does 100.</summary>
    public static int Work(Citizen citizen, Skills skills, Skill skill, long now)
    {
        var body = (50 + (citizen.Strength / 2) + (citizen.Fitness / 2)) * Vigor(citizen, now) / 100;
        return body * (1000 + skills.Level(skill)) / 1000;
    }

    // In percent: it rises in childhood, stays, and falls slowly after 45.
    internal static int Vigor(Citizen citizen, long now) => Age(citizen, now) switch
    {
        < AdultAge and var age => 15 + (5 * age),
        <= 45 => 100,
        var age => Math.Max(50, 100 - ((age - 45) * 2)),
    };
}
